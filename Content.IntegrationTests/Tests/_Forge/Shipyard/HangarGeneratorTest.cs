#nullable enable
using System.Numerics;
using Content.Server._WF.Shipyard;
using Content.Server._NF.Shipyard.Systems;
using Content.Server.Power.Components;
using Content.Server.Power.Generator;
using Content.Shared.Materials;
using Content.Shared.Maps;
using Content.Shared.Power.Generator;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests._Forge.Shipyard;

/// <summary>A generator on a stored ship gives power again after the ship comes back.</summary>
[TestFixture]
[TestOf(typeof(UsedShipReinitSystem))]
public sealed class HangarGeneratorTest
{
    [TestCase("PortableGeneratorPacman", "FuelGradePlasma", true)]
    [TestCase("PortableGeneratorPacman", "FuelGradePlasma", false)]
    [TestCase("PortableGeneratorSuperPacman", "FuelGradeUranium", false)]
    [TestCase("GeneratorCRPinch", "FuelGradePlasma", false)]
    public async Task GeneratorWorksAfterReload(string id, string fuel, bool wasOn)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        EntityUid hull = default;
        string? yaml = null;
        var before = 0f;

        await server.WaitAssertion(() =>
        {
            var maps = entMan.System<SharedMapSystem>();
            maps.CreateMap(out var mapId);
            var grid = maps.CreateGridEntity(mapId);
            var tile = new Tile(server.ResolveDependency<ITileDefinitionManager>()["Plating"].TileId);
            for (var x = 0; x < 3; x++)
                maps.SetTile(grid, new Vector2i(x, 0), tile);

            hull = grid.Owner;
            for (var x = 0; x < 3; x++)
                entMan.SpawnEntity("CableHV", new EntityCoordinates(hull, new Vector2(x + 0.5f, 0.5f)));

            var generator = entMan.SpawnEntity(id, new EntityCoordinates(hull, new Vector2(0.5f, 0.5f)));
            entMan.System<SharedTransformSystem>().AnchorEntity(generator);
            var load = entMan.SpawnEntity("DebugConsumer", new EntityCoordinates(hull, new Vector2(2.5f, 0.5f)));
            entMan.System<SharedTransformSystem>().AnchorEntity(load);
            entMan.GetComponent<PowerConsumerComponent>(load).DrawRate = 5000f;
            Assert.That(entMan.System<SharedMaterialStorageSystem>().TryChangeMaterialAmount(generator, fuel, 1000), Is.True);
            entMan.System<GeneratorSystem>().SetFuelGeneratorOn(generator, true);
        });

        await server.WaitRunTicks(150);

        await server.WaitAssertion(() =>
        {
            before = Report(hull, "before");
            var generator = Generator(hull);
            entMan.System<GeneratorSystem>().SetFuelGeneratorOn(generator, wasOn);
            Assert.That(entMan.System<ShipyardSystem>().TrySaveShip(hull, out yaml), Is.True);
            entMan.DeleteEntity(hull);

            Assert.That(entMan.System<ShipyardSystem>().TryAddSavedShip(yaml!, out var loaded), Is.True);
            hull = loaded!.Value;
            entMan.System<ShipyardSystem>().StripForResale(hull, sameOwner: true);
            entMan.System<UsedShipReinitSystem>().ReinitLoadedShip(hull);
            entMan.System<GeneratorSystem>().SetFuelGeneratorOn(Generator(hull), true);
        });

        await server.WaitRunTicks(150);

        await server.WaitAssertion(() =>
        {
            Assert.That(before, Is.GreaterThan(1000f), "The generator never worked in this test.");
            Assert.That(Report(hull, "after"), Is.GreaterThan(1000f), "The generator is dead after the hangar.");
        });

        await pair.CleanReturnAsync();
        return;

        EntityUid Generator(EntityUid grid)
        {
            var children = entMan.GetComponent<TransformComponent>(grid).ChildEnumerator;
            while (children.MoveNext(out var child))
            {
                if (entMan.HasComponent<FuelGeneratorComponent>(child))
                    return child;
            }

            Assert.Fail("No generator on the grid.");
            return default;
        }

        float Report(EntityUid grid, string when)
        {
            var uid = Generator(grid);
            var supplier = entMan.GetComponent<PowerSupplierComponent>(uid);
            var gen = entMan.GetComponent<FuelGeneratorComponent>(uid);
            TestContext.Out.WriteLine($"{id} {when}: on {gen.On}, enabled {supplier.Enabled}, max {supplier.MaxSupply}, " +
                                      $"now {supplier.CurrentSupply}, net {supplier.Net != null}, voltage {supplier.Voltage}, " +
                                      $"fuel {entMan.System<GeneratorSystem>().GetFuel(uid)}");
            return supplier.CurrentSupply;
        }
    }
}
