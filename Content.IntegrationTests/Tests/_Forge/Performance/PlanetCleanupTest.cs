#nullable enable
using System.Reflection;
using Content.Server._Mono.Cleanup;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests._Forge.Performance;

/// <summary>A planet's map is its own grid, so what stands on it is not debris drifting in space.</summary>
[TestFixture]
[TestOf(typeof(SpaceCleanupSystem))]
public sealed class PlanetCleanupTest
{
    [TestCase(true)]
    [TestCase(false)]
    public async Task OnlyDebrisInSpaceIsSwept(bool planet)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;

        await server.WaitAssertion(() =>
        {
            var maps = entMan.System<SharedMapSystem>();
            var map = maps.CreateMap(out _);
            if (planet)
            {
                var grid = entMan.EnsureComponent<MapGridComponent>(map);
                maps.SetTile(map, grid, Vector2i.Zero, new Tile(1));
            }

            var item = entMan.SpawnEntity("SheetSteel1", new EntityCoordinates(map, 0.5f, 0.5f));
            var check = typeof(SpaceCleanupSystem).GetMethod("ShouldEntityCleanup",
                BindingFlags.Instance | BindingFlags.NonPublic, [typeof(EntityUid)])!;
            var swept = (bool) check.Invoke(entMan.System<SpaceCleanupSystem>(), [item])!;

            Assert.That(swept, Is.EqualTo(!planet));
            entMan.DeleteEntity(map);
        });

        await pair.CleanReturnAsync();
    }
}
