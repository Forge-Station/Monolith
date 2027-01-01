#nullable enable
using System.Linq;
using Content.Server._Forge.Persistence;
using Content.Server._NF.Shipyard.Systems;
using Content.Server._WF.Shipyard;
using Content.Shared.Chemistry.Components;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.FixedPoint;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests._Forge.Shipyard;

/// <summary>
/// Reagents aboard a stored ship have to come back with it: beakers, puddles, lathe lube and the chem master buffer.
/// </summary>
[TestFixture]
public sealed class HangarSolutionSaveTest
{
    [Test]
    public async Task ReagentsSurviveAHangarTrip()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = false, Dirty = true });
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var shipyard = entMan.System<ShipyardSystem>();
        var solutions = entMan.System<SharedSolutionContainerSystem>();

        await server.WaitPost(() =>
        {
            shipyard.SetupShipyardIfNeeded();
            // The test grid is a single plating tile, so everything has to sit on it or the puddle unanchors and vanishes.
            entMan.SpawnEntity("CryostasisBeaker", map.GridCoords);
            entMan.SpawnEntity("Autolathe", map.GridCoords);
            entMan.SpawnEntity("ChemMaster", map.GridCoords);
        });
        await server.WaitRunTicks(5);

        await server.WaitAssertion(() =>
        {
            // An empty puddle deletes itself, so it is spawned and filled in the same tick as the save.
            entMan.SpawnEntity("Puddle", map.GridCoords);

            var aboard = entMan.EntityQueryEnumerator<MetaDataComponent, TransformComponent>();
            while (aboard.MoveNext(out var uid, out var meta, out var xform))
            {
                if (xform.GridUid != map.Grid)
                    continue;

                switch (meta.EntityPrototype?.ID)
                {
                    case "CryostasisBeaker":
                        Fill(solutions, uid, "beaker", "Water", 60);
                        break;
                    case "Puddle":
                        Fill(solutions, uid, "puddle", "Water", 30);
                        break;
                    case "Autolathe":
                        Fill(solutions, uid, "lube", "SpaceLube", 5);
                        break;
                    case "ChemMaster":
                        Fill(solutions, uid, "buffer", "Water", 40);
                        break;
                }
            }

            Assert.That(shipyard.TrySaveShip(map.Grid, out var data), Is.True, "Save failed.");
            Assert.That(data, Does.Contain("Water"), "The save should carry the reagents.");
            Assert.That(data, Does.Contain("proto: Puddle"), "The save should carry the puddle.");
            Assert.That(shipyard.TryAddSavedShip(data!, out var loaded), Is.True, "Load failed.");

            var ship = loaded!.Value;
            entMan.System<UsedShipReinitSystem>().ReinitLoadedShip(ship);
            entMan.System<RoundPersistenceSystem>().CleanShip(ship);

            AssertSolution(entMan, solutions, ship, "CryostasisBeaker", "beaker", "Water", 60);
            AssertSolution(entMan, solutions, ship, "Puddle", "puddle", "Water", 30);
            AssertSolution(entMan, solutions, ship, "Autolathe", "lube", "SpaceLube", 5);
            AssertSolution(entMan, solutions, ship, "ChemMaster", "buffer", "Water", 40);
        });

        await pair.CleanReturnAsync();
    }

    private static void Fill(
        SharedSolutionContainerSystem solutions,
        EntityUid uid,
        string name,
        string reagent,
        int quantity)
    {
        if (!solutions.TryGetSolution(uid, name, out var soln, out var current))
        {
            Assert.Fail($"{uid} has no {name} solution.");
            return;
        }

        // ChemMaster's buffer has maxVol 0, which means unlimited; TryAddSolution treats that as no free space.
        Assert.That(solutions.ForceAddSolution(soln.Value, new Solution(reagent, quantity)), Is.True,
            $"Could not fill {uid} {name}: volume {current.Volume}/{current.MaxVolume}.");
    }

    private static void AssertSolution(
        IEntityManager entMan,
        SharedSolutionContainerSystem solutions,
        EntityUid grid,
        string proto,
        string name,
        string reagent,
        int quantity)
    {
        var found = 0;
        var query = entMan.AllEntityQueryEnumerator<MetaDataComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var meta, out var xform))
        {
            if (xform.GridUid != grid || meta.EntityPrototype?.ID != proto)
                continue;

            found++;
            Assert.That(solutions.TryGetSolution(uid, name, out _, out var solution), Is.True,
                $"{proto} lost its {name} solution.");
            Assert.That(solution!.Volume, Is.EqualTo(FixedPoint2.New(quantity)),
                $"{proto} volume is {solution.Volume}, contents={string.Join(", ", solution.Contents.Select(c => c.ToString()))}");
            Assert.That(solution.GetTotalPrototypeQuantity(reagent), Is.EqualTo(FixedPoint2.New(quantity)),
                $"{proto} reagents: {string.Join(", ", solution.Contents.Select(c => c.ToString()))}");
            Assert.That(solution.Contents, Is.Not.Empty, $"{proto} kept volume {solution.Volume} with no reagents.");
        }

        Assert.That(found, Is.EqualTo(1), $"Expected one {proto} aboard the loaded ship.");
    }
}
