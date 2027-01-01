#nullable enable
using System.Collections.Generic;
using System.Linq;
using Content.Server._Forge.Shipyard.Hangar;
using Content.Server._Forge.ShipWorkshop;
using Content.Server._NF.Shipyard.Systems;
using Content.Shared._Forge.CCVars;
using Content.Shared._Forge.ShipWorkshop;
using Content.Shared._NF.Shipyard;
using Content.Shared._NF.Shipyard.Prototypes;
using Content.Shared.Materials;
using Robust.Server.Player;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;
using Robust.Shared.Network;
using Robust.Shared.Player;

namespace Content.IntegrationTests.Tests._Forge.Shipyard;

/// <summary>A paid workshop order turns into a whole ship in the account hangar after its time.</summary>
[TestFixture]
[TestOf(typeof(ShipyardSystem))]
public sealed class WorkshopOrderTest
{
    [Test]
    public async Task OrderEndsUpInTheHangar()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var map = await pair.CreateTestMap();
        var user = pair.Player!.UserId;
        var shipyard = entMan.System<ShipyardSystem>();
        var hangar = entMan.System<ShuttleHangarStorageSystem>();
        var designs = entMan.System<ShipDesignStorageSystem>();
        var materials = entMan.System<ShipWorkshopMaterialSystem>();
        EntityUid console = default;

        await server.WaitAssertion(() =>
        {
            server.CfgMan.SetCVar(ForgeCCVars.WorkshopBuildTimeMin, 600f);
            console = Setup(pair, map.Grid);
            var parts = server.ProtoMan.EnumeratePrototypes<ShipPartPrototype>().ToList();
            var floor = parts.First(p => p.Tile == "Plating");
            var wall = parts.First(p => p.Entity?.Id == "WallReinforced" || p.Entity?.Id == "WallSolid");
            var dock = parts.First(p => p.Entity?.Id == "AirlockShuttle");

            var design = new ShipDesign { Name = "Ordered" };
            for (byte x = 0; x < 3; x++)
                design.Cells.Add(new ShipDesignCell(x, 0, floor.ID, 0));
            design.Cells.Add(new ShipDesignCell(0, 0, wall.ID, 0));
            design.Cells.Add(new ShipDesignCell(2, 0, dock.ID, 1));

            // Nothing loaded: refused.
            Send(entMan, console, pair.Player!, new ShipWorkshopBuildDesignMessage(design));
            Assert.That(designs.GetBuild(user), Is.Null);

            FillMaterials(server, materials, user);
            var before = materials.GetBalance(user);
            Send(entMan, console, pair.Player!, new ShipWorkshopBuildDesignMessage(design));
            Assert.That(designs.GetBuild(user)?.Name, Is.EqualTo("Ordered"));
            Assert.That(materials.GetBalance(user)["Steel"], Is.LessThan(before["Steel"]));
            Assert.That(shipyard.TryDeliverWorkshopOrder(user), Is.False, "Delivered before its time.");

            // Cancelled: everything comes back.
            Send(entMan, console, pair.Player!, new ShipWorkshopCancelMessage());
            Assert.That(designs.GetBuild(user), Is.Null);
            Assert.That(materials.GetBalance(user), Is.EquivalentTo(before));

            // Done while the hangar is full: it waits, then goes in.
            Send(entMan, console, pair.Player!, new ShipWorkshopBuildDesignMessage(design));
            Finish(designs, user);
            var other = new HangarVesselEntry { Id = Guid.NewGuid(), Name = "Other" };
            Assert.That(hangar.TryStore(user, other, "grid: other"), Is.True);
            Assert.That(shipyard.TryDeliverWorkshopOrder(user), Is.False);
            Assert.That(designs.GetBuild(user), Is.Not.Null, "An order was lost to a full hangar.");
            Assert.That(hangar.Remove(user, other.Id), Is.True);
            Assert.That(shipyard.TryDeliverWorkshopOrder(user), Is.True);
            Assert.That(designs.GetBuild(user), Is.Null);
            Assert.That(shipyard.TryDeliverWorkshopOrder(user), Is.False, "Delivered twice.");

            var entry = hangar.GetVessels(user).Single();
            Assert.That(entry.Name, Is.EqualTo("Ordered"));
            var ship = Load(shipyard, hangar, user, entry);
            Assert.That(entMan.HasComponent<ForgeSelfBuiltShipComponent>(ship), Is.True);
            Assert.That(CountTiles(entMan, ship), Is.EqualTo(3));
            Assert.That(Anchored(entMan, ship), Is.EquivalentTo(new[] { wall.Entity!.Value.Id, "AirlockShuttle" }));
            hangar.Remove(user, entry.Id);

            // A hull stored half-built before orders had a timer is finished by the workshop.
            Assert.That(designs.TryStoreBuild(user, new StoredBuild
            {
                Name = "Old",
                Tiles = { new StoredBuildTile { Tile = "Plating" } },
            }), Is.True);
            Send(entMan, console, pair.Player!, new ShipWorkshopRefreshMessage());
            Assert.That(designs.GetBuild(user)!.ReadyAt, Is.GreaterThan(DateTime.UtcNow));
            Finish(designs, user);
            Send(entMan, console, pair.Player!, new ShipWorkshopRefreshMessage());
        });

        // By itself this time.
        await PoolManager.WaitUntil(server, () => hangar.GetVessels(user).Count == 1, maxTicks: 1200);
        await server.WaitAssertion(() =>
        {
            Assert.That(hangar.GetVessels(user).Single().Name, Is.EqualTo("Old"));
            hangar.Remove(user, hangar.GetVessels(user).Single().Id);
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task ReadyShipsSurviveTheHangar()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var map = await pair.CreateTestMap();
        var user = pair.Player!.UserId;
        var shipyard = entMan.System<ShipyardSystem>();
        var hangar = entMan.System<ShuttleHangarStorageSystem>();
        var designs = entMan.System<ShipDesignStorageSystem>();
        var materials = entMan.System<ShipWorkshopMaterialSystem>();

        await server.WaitAssertion(() =>
        {
            server.CfgMan.SetCVar(ForgeCCVars.WorkshopBlueprintFee, 0f);
            var console = Setup(pair, map.Grid);
            var vessels = server.ProtoMan.EnumeratePrototypes<VesselPrototype>()
                .Where(v => v.Purchasable && !v.SelfBuild && v.Group == ShipyardConsoleUiKey.Shipyard && string.IsNullOrEmpty(v.Access))
                .OrderBy(v => v.Price)
                .ToList();

            foreach (var vessel in new[] { vessels[0], vessels[vessels.Count / 2], vessels[^1] })
            {
                FillMaterials(server, materials, user);
                Send(entMan, console, pair.Player!, new ShipWorkshopBuildBlueprintMessage(vessel.ID));
                var order = designs.GetBuild(user);
                Assert.That(order, Is.Not.Null, $"{vessel.ID} was not ordered.");
                Finish(designs, user);
                Assert.That(shipyard.TryDeliverWorkshopOrder(user), Is.True, $"{vessel.ID} was not built.");

                var entry = hangar.GetVessels(user).Single();
                var ship = Load(shipyard, hangar, user, entry);
                Assert.That(CountTiles(entMan, ship), Is.EqualTo(order!.Tiles.Count), vessel.ID);

                // Spawners and the like turn into something else, so only most of the plan is there by name.
                var standing = Anchored(entMan, ship).GroupBy(id => id).ToDictionary(g => g.Key, g => g.Count());
                var kept = order.Entities.GroupBy(e => e.Proto).Sum(g => Math.Min(g.Count(), standing.GetValueOrDefault(g.Key)));
                TestContext.Out.WriteLine($"{vessel.ID}: {order.Tiles.Count} tiles, {kept}/{order.Entities.Count} entities, {order.BuildSeconds} s");
                Assert.That(kept, Is.GreaterThanOrEqualTo(order.Entities.Count * 0.95), vessel.ID);
                hangar.Remove(user, entry.Id);
                entMan.DeleteEntity(ship);
            }
        });
        await pair.CleanReturnAsync();
    }

    private static EntityUid Setup(Pair.TestPair pair, EntityUid gridUid)
    {
        var entMan = pair.Server.EntMan;
        var maps = entMan.System<SharedMapSystem>();
        var grid = entMan.GetComponent<MapGridComponent>(gridUid);
        for (var x = 0; x < 5; x++)
            maps.SetTile(gridUid, grid, new Vector2i(x, 0), new Tile(1));

        var body = entMan.SpawnEntity("MobHuman", new EntityCoordinates(gridUid, 1.5f, 0.5f));
        pair.Server.ResolveDependency<IPlayerManager>().SetAttachedEntity(pair.Player!, body, out _, true);
        entMan.SpawnEntity("ShipWorkshopStorage", new EntityCoordinates(gridUid, 3.5f, 0.5f));
        return entMan.SpawnEntity("ComputerShipWorkshop", new EntityCoordinates(gridUid, 0.5f, 0.5f));
    }

    private static void Send<T>(IEntityManager entMan, EntityUid console, ICommonSession player, T message)
        where T : BoundUserInterfaceMessage
    {
        message.Actor = player.AttachedEntity!.Value;
        message.UiKey = ShipWorkshopUiKey.Key;
        entMan.EventBus.RaiseLocalEvent(console, message);
    }

    private static void FillMaterials(Robust.UnitTesting.RobustIntegrationTest.ServerIntegrationInstance server,
        ShipWorkshopMaterialSystem materials, NetUserId user)
    {
        materials.Add(user, server.ProtoMan.EnumeratePrototypes<MaterialPrototype>().ToDictionary(m => m.ID, _ => 10_000_000));
    }

    private static void Finish(ShipDesignStorageSystem designs, NetUserId user)
    {
        var order = designs.GetBuild(user)!;
        order.ReadyAt = DateTime.UtcNow.AddSeconds(-1);
        Assert.That(designs.TryStoreBuild(user, order, overwrite: true), Is.True);
    }

    private static EntityUid Load(ShipyardSystem shipyard, ShuttleHangarStorageSystem hangar, NetUserId user, HangarVesselEntry entry)
    {
        Assert.That(hangar.TryReadGrid(user, entry, out var yaml), Is.True);
        Assert.That(shipyard.TryAddSavedShip(yaml!, out var ship), Is.True);
        return ship!.Value;
    }

    private static int CountTiles(IEntityManager entMan, EntityUid ship)
    {
        return entMan.System<SharedMapSystem>().GetAllTiles(ship, entMan.GetComponent<MapGridComponent>(ship)).Count();
    }

    private static List<string> Anchored(IEntityManager entMan, EntityUid ship)
    {
        var found = new List<string>();
        var children = entMan.GetComponent<TransformComponent>(ship).ChildEnumerator;
        while (children.MoveNext(out var child))
        {
            if (entMan.GetComponent<TransformComponent>(child).Anchored &&
                entMan.GetComponent<MetaDataComponent>(child).EntityPrototype is { } proto)
            {
                found.Add(proto.ID);
            }
        }

        return found;
    }
}
