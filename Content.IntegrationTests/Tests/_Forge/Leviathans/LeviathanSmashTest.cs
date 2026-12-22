#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Content.Server._Forge.Leviathans;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests._Forge.Leviathans;

[TestFixture]
public sealed class LeviathanSmashTest
{
    /// <summary>
    /// A hull bigger than the per-tick budget goes over several ticks, walls included, and the client keeps up.
    /// </summary>
    [Test]
    public async Task ChewRemovesHullWithinTickBudget()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var maps = server.System<SharedMapSystem>();
        var map = await pair.CreateTestMap();

        const int size = 20;
        EntityUid hull = default;
        var walls = new List<EntityUid>();
        await server.WaitPost(() =>
        {
            var grid = maps.CreateGridEntity(map.MapId);
            hull = grid.Owner;
            entMan.System<SharedTransformSystem>().SetWorldPosition(hull, new Vector2(100, 100));

            var tiles = new List<(Vector2i, Tile)>();
            for (var x = 0; x < size; x++)
            {
                for (var y = 0; y < size; y++)
                    tiles.Add((new Vector2i(x, y), new Tile(1)));
            }

            maps.SetTiles(hull, grid.Comp, tiles);
            for (var x = 0; x < size; x++)
                walls.Add(entMan.SpawnEntity("WallSolid", maps.GridTileToLocal(hull, grid.Comp, new Vector2i(x, 5))));
        });
        await pair.RunTicksSync(5);

        int Count()
        {
            return entMan.TryGetComponent(hull, out MapGridComponent? grid) && !entMan.Deleted(hull)
                ? maps.GetAllTiles(hull, grid).Count()
                : 0;
        }

        await server.WaitAssertion(() =>
        {
            Assert.That(Count(), Is.EqualTo(size * size));
            var centre = new MapCoordinates(new Vector2(110, 110), map.MapId);
            server.System<LeviathanSmashSystem>().Chew(EntityUid.Invalid, centre, 16f);
        });

        var left = size * size;
        var ticks = 0;
        while (left > 0 && ticks < 10)
        {
            await pair.RunTicksSync(1);
            ticks++;
            await server.WaitAssertion(() =>
            {
                var now = Count();
                Assert.That(left - now, Is.LessThanOrEqualTo(LeviathanSmashSystem.MaxTilesPerTick));
                left = now;
            });
        }

        Assert.That(left, Is.Zero, "The whole hull should be gone.");
        Assert.That(ticks, Is.GreaterThan(1), "The hull should not go in a single tick.");

        await pair.RunTicksSync(10);
        await server.WaitAssertion(() => Assert.That(walls.All(entMan.Deleted), "Walls go with their tiles."));
        await pair.CleanReturnAsync();
    }
}
