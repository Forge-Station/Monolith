#nullable enable
using System.Linq;
using Content.Server._Forge.Company;
using Content.Server._Forge.Persistence;
using Content.Server._NF.Shipyard.Systems;
using Content.Server.Atmos.EntitySystems;
using Content.Shared._Forge.SlotStorage;
using Content.Shared.Atmos;
using Content.Shared.Atmos.Components;
using Content.Shared.Atmos.Piping.Unary.Components;
using Content.Shared.Research.Components;
using Robust.Shared.Containers;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests._Forge.Persistence;

/// <summary>
/// Disks never carry over between rounds, and gas only does so in canisters.
/// </summary>
[TestFixture]
public sealed class RoundPersistenceTest
{
    private static readonly string[] Disks = { "DisciplinesDiskTSF", "ResearchDisk10000", "TechDiskCivBluespaceBags" };

    [Test]
    public async Task HangarShipLosesDisksAndGas()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Dirty = true });
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var atmos = server.System<AtmosphereSystem>();
        var containers = server.System<SharedContainerSystem>();
        var shipyard = server.System<ShipyardSystem>();

        await server.WaitPost(() =>
        {
            entMan.EnsureComponent<GridAtmosphereComponent>(map.Grid);

            // The canister gets a tile of its own: on the server's it is pushed off the grid and not saved.
            var mapSystem = server.System<SharedMapSystem>();
            for (var x = 1; x <= 2; x++)
                mapSystem.SetTile(map.Grid, map.Grid, new Vector2i(x, 0), map.Tile.Tile);
            entMan.SpawnEntity("PlasmaCanister", map.GridCoords.Offset(new System.Numerics.Vector2(2f, 0f)));
            entMan.SpawnEntity("OxygenTankFilled", map.GridCoords);
            foreach (var id in Disks)
                entMan.SpawnEntity(id, map.GridCoords);

            var bag = entMan.SpawnEntity("ClothingBackpack", map.GridCoords);
            Assert.That(containers.Insert(entMan.SpawnEntity(Disks[1], map.GridCoords),
                containers.GetContainer(bag, "storagebase")));

            var rnd = entMan.SpawnEntity("ResearchAndDevelopmentServer", map.GridCoords);
            Assert.That(containers.Insert(entMan.SpawnEntity(Disks[0], map.GridCoords),
                containers.GetContainer(rnd, "disk_slot")));
            Assert.That(entMan.GetComponent<TechnologyDatabaseComponent>(rnd).SupportedDisciplines, Does.Contain("Tsfmc"));
        });
        await pair.RunTicksSync(30);

        await server.WaitAssertion(() =>
        {
            foreach (var air in atmos.GetAllMixtures(map.Grid))
                air.AdjustMoles(Gas.Plasma, 500);

            Assert.That(shipyard.TrySaveShip(map.Grid, out var data));
            Assert.That(shipyard.TryAddSavedShip(data!, out var loaded));
            var ship = loaded!.Value;

            // The save really carries the things that have to go.
            Assert.That(Aboard<DisciplinesDiskComponent>(entMan, ship), Has.Length.EqualTo(2));
            Assert.That(server.System<RoundPersistenceSystem>().HasForbidden(ship));

            server.System<RoundPersistenceSystem>().CleanShip(ship);

            Assert.That(server.System<RoundPersistenceSystem>().HasForbidden(ship), Is.False);
            var rnd = Aboard<TechnologyDatabaseComponent>(entMan, ship)
                .Single(c => entMan.HasComponent<ResearchServerComponent>(c.Owner));
            Assert.That(rnd.Comp.SupportedDisciplines, Does.Not.Contain("Tsfmc"), "The disk's technologies go with it.");
            Assert.That(entMan.GetComponent<ResearchServerComponent>(rnd.Owner).InsertedDisks, Is.Empty);

            Assert.That(Aboard<GasCanisterComponent>(entMan, ship).Single().Comp.Air.GetMoles(Gas.Plasma), Is.GreaterThan(0));
            Assert.That(Aboard<GasTankComponent>(entMan, ship).Select(t => t.Comp.Air.TotalMoles), Is.All.EqualTo(0f));

            var tiles = atmos.GetAllMixtures(ship).ToList();
            Assert.That(tiles, Is.Not.Empty);
            foreach (var air in tiles)
            {
                Assert.That(air.GetMoles(Gas.Plasma), Is.Zero);
                Assert.That(air.GetMoles(Gas.Oxygen), Is.EqualTo(Atmospherics.OxygenMolesStandard).Within(0.01f));
                Assert.That(air.Pressure, Is.EqualTo(Atmospherics.OneAtmosphere).Within(1f));
            }
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task SafesRefuseDisks()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Dirty = true });
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var slots = server.System<SharedSlotStorageSystem>();
        var containers = server.System<SharedContainerSystem>();
        var persistence = server.System<RoundPersistenceSystem>();

        await server.WaitAssertion(() =>
        {
            foreach (var safe in new[] { "CompanyVault", "SafetyDepositBoxSmall", "SafetyDepositBoxLarge" })
            {
                var uid = entMan.SpawnEntity(safe, map.GridCoords);
                var ent = new Entity<SlotStorageComponent>(uid, entMan.GetComponent<SlotStorageComponent>(uid));
                Assert.That(slots.CanAccept(ent, entMan.SpawnEntity("Crowbar", map.GridCoords), out _), $"{safe}: Crowbar");
                foreach (var disk in Disks)
                    Assert.That(slots.CanAccept(ent, entMan.SpawnEntity(disk, map.GridCoords), out _), Is.False, $"{safe}: {disk}");
            }

            // Hidden inside something the vault takes.
            var vault = entMan.SpawnEntity("CompanyVault", map.GridCoords);
            entMan.GetComponent<CompanyVaultComponent>(vault).Writable = true;
            var inside = containers.GetContainer(vault, SlotStorageComponent.ContainerId);
            var carrier = entMan.SpawnEntity("Crowbar", map.GridCoords);
            var pocket = containers.EnsureContainer<Container>(carrier, "test");
            var hidden = entMan.SpawnEntity(Disks[0], map.GridCoords);
            Assert.That(containers.Insert(hidden, pocket));
            Assert.That(containers.Insert(carrier, inside), Is.False);

            // And it can't be slipped in afterwards.
            Assert.That(containers.Remove(hidden, pocket));
            Assert.That(containers.Insert(carrier, inside));
            Assert.That(containers.Insert(hidden, pocket), Is.False);

            // Already stored in an earlier round.
            Assert.That(persistence.CleanItem(entMan.SpawnEntity(Disks[0], map.GridCoords)), Is.False);
            var tank = entMan.SpawnEntity("OxygenTankFilled", map.GridCoords);
            Assert.That(persistence.CleanItem(tank));
            Assert.That(entMan.GetComponent<GasTankComponent>(tank).Air.TotalMoles, Is.Zero);
        });

        await pair.CleanReturnAsync();
    }

    private static Entity<T>[] Aboard<T>(IEntityManager entMan, EntityUid grid) where T : IComponent
    {
        return entMan.AllEntities<T>().Where(e => entMan.GetComponent<TransformComponent>(e.Owner).GridUid == grid).ToArray();
    }
}
