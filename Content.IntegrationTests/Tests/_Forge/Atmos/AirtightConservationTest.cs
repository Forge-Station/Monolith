#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Content.IntegrationTests.Pair;
using Content.Server.Atmos.Components;
using Content.Server.Atmos.EntitySystems;
using Content.Shared.Atmos;
using Content.Shared.Atmos.Components;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;
using static Content.IntegrationTests.Tests._WF.Planets.PlanetFixture;

namespace Content.IntegrationTests.Tests._Forge.Atmos;

/// <summary>Blocking and unblocking a tile must neither create nor destroy gas, nor change how much heat it holds.</summary>
[TestFixture]
[TestOf(typeof(AirtightSystem))]
public sealed class AirtightConservationTest
{
    private const string Wall = "WallSolid";
    private const int Cycles = 3;

    /// <summary>
    /// Cycles doors in a sealed one tile high chamber. Nitrogen, so nothing reacts, and temperatures away from the
    /// floor's 20 C but below where superconduction starts.
    /// </summary>
    [TestCase("ShuttersNormal", 2, new[] { 1 }, 200f)]
    [TestCase("ShuttersNormal", 2, new[] { 1 }, 400f)]
    [TestCase("ShuttersNormal", 3, new[] { 1 }, 200f)]
    [TestCase("ShuttersNormal", 4, new[] { 1, 2 }, 200f)]
    [TestCase("BlastDoor", 3, new[] { 1 }, 200f)]
    [TestCase("Firelock", 3, new[] { 1 }, 200f)]
    [TestCase("Airlock", 3, new[] { 1 }, 200f)]
    [TestCase(Wall, 3, new[] { 1 }, 200f)]
    [TestCase(Wall, 4, new[] { 1, 2 }, 400f)]
    public async Task CyclingADoorConservesGas(string proto, int length, int[] doorTiles, float temperature)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var atmos = server.System<AtmosphereSystem>();
        var airtight = server.System<AirtightSystem>();
        var entMan = server.EntMan;
        var (grid, chamber) = await BuildChamber(pair, length);
        var doors = new List<EntityUid>();

        await server.WaitPost(() =>
        {
            foreach (var x in doorTiles)
            {
                var door = entMan.SpawnEntity(proto, new EntityCoordinates(grid, x + 0.5f, 0.5f));
                airtight.SetAirblocked((door, entMan.GetComponent<AirtightComponent>(door)), false);
                doors.Add(door);
            }
        });
        await server.WaitRunTicks(pair.SecondsToTicks(2f));

        await server.WaitAssertion(() =>
        {
            foreach (var index in chamber)
            {
                var air = atmos.GetTileMixture(grid, null, index, true);
                Assert.That(air, Is.Not.Null, $"The open tile at {index} has no air.");
                air!.Clear();
                air.SetMoles(Gas.Nitrogen, 100f);
                air.Temperature = temperature;
            }
        });
        await server.WaitRunTicks(pair.SecondsToTicks(1f));

        var (moles, energy) = (0f, 0f);
        await server.WaitPost(() => (moles, energy) = Measure(atmos, grid, chamber));

        for (var i = 0; i < Cycles; i++)
        {
            foreach (var blocked in new[] { true, false })
            {
                await server.WaitPost(() =>
                {
                    foreach (var door in doors)
                    {
                        airtight.SetAirblocked((door, entMan.GetComponent<AirtightComponent>(door)), blocked);
                    }
                });
                await server.WaitRunTicks(pair.SecondsToTicks(1f));

                await server.WaitPost(() =>
                {
                    var (m, e) = Measure(atmos, grid, chamber);
                    TestContext.Out.WriteLine($"{proto} cycle {i} blocked={blocked}: moles {m / moles:P1}, energy {e / energy:P1}");
                });
            }
        }

        await server.WaitAssertion(() =>
        {
            var (molesAfter, energyAfter) = Measure(atmos, grid, chamber);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(molesAfter, Is.EqualTo(moles).Within(moles * 0.005f), "Moles were not conserved.");
                Assert.That(energyAfter, Is.EqualTo(energy).Within(energy * 0.005f), "Thermal energy was not conserved.");
            }
        });

        await pair.CleanReturnAsync();
    }

    /// <summary>A wall taken down in a room on a planet shares out the gas beside it instead of copying it.</summary>
    [Test]
    public async Task RemovingAWallOnAPlanetConservesGas()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var atmos = server.System<AtmosphereSystem>();

        await EnableFeature(pair);
        var ground = (await BuildStandalone(pair))[0];
        var room = new List<Vector2i> { new(0, 0), new(1, 0), new(2, 0) };
        var wall = EntityUid.Invalid;

        await server.WaitPost(() =>
        {
            var maps = server.System<SharedMapSystem>();
            var grid = entMan.GetComponent<MapGridComponent>(ground);
            var plating = new Tile(server.ResolveDependency<ITileDefinitionManager>()["Plating"].TileId);

            for (var x = -1; x <= 3; x++)
            for (var y = -1; y <= 1; y++)
            {
                var index = new Vector2i(x, y);
                maps.SetTile(ground, grid, index, plating);

                if (!room.Contains(index))
                    entMan.SpawnEntity(Wall, new EntityCoordinates(ground, x + 0.5f, y + 0.5f));
            }

            wall = entMan.SpawnEntity(Wall, new EntityCoordinates(ground, 1.5f, 0.5f));
        });
        await server.WaitRunTicks(pair.SecondsToTicks(2f));

        await server.WaitAssertion(() =>
        {
            Assert.That(atmos.GetTileMixture(ground, null, room[1]), Is.Null, "The walled tile has air.");

            foreach (var index in new[] { room[0], room[2] })
            {
                var air = atmos.GetTileMixture(ground, null, index, true)!;
                air.Clear();
                air.SetMoles(Gas.Nitrogen, 300f);
                air.Temperature = 200f;
            }

            entMan.DeleteEntity(wall);
        });
        await server.WaitRunTicks(pair.SecondsToTicks(1f));

        await server.WaitAssertion(() =>
        {
            var (moles, energy) = Measure(atmos, ground, room);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(moles, Is.EqualTo(600f).Within(3f), "Moles were not conserved.");
                Assert.That(energy, Is.EqualTo(600f * 200f).Within(600f), "Thermal energy was not conserved.");
            }
        });

        await pair.CleanReturnAsync();
    }

    /// <summary>Lays a sealed corridor, one tile high, starting at the grid's origin.</summary>
    private static async Task<(EntityUid Grid, List<Vector2i> Chamber)> BuildChamber(TestPair pair, int length)
    {
        var server = pair.Server;
        var entMan = server.EntMan;
        var map = await pair.CreateTestMap();
        var grid = map.Grid.Owner;
        var chamber = Enumerable.Range(0, length).Select(x => new Vector2i(x, 0)).ToList();

        await server.WaitPost(() =>
        {
            var maps = server.System<SharedMapSystem>();

            for (var x = -1; x <= length; x++)
            for (var y = -1; y <= 1; y++)
            {
                var index = new Vector2i(x, y);
                maps.SetTile(grid, map.Grid.Comp, index, map.Tile.Tile);

                if (!chamber.Contains(index))
                    entMan.SpawnEntity(Wall, new EntityCoordinates(grid, x + 0.5f, y + 0.5f));
            }

            entMan.EnsureComponent<GridAtmosphereComponent>(grid);
        });
        await server.WaitRunTicks(pair.SecondsToTicks(1f));

        return (grid, chamber);
    }

    /// <summary>Total moles, and their thermal energy: one gas only, so moles times temperature stands in for it.</summary>
    private static (float Moles, float Energy) Measure(AtmosphereSystem atmos, EntityUid grid, List<Vector2i> tiles)
    {
        var moles = 0f;
        var energy = 0f;

        foreach (var index in tiles)
        {
            if (atmos.GetTileMixture(grid, null, index) is not { } air)
                continue;

            moles += air.TotalMoles;
            energy += air.TotalMoles * air.Temperature;
        }

        return (moles, energy);
    }
}
