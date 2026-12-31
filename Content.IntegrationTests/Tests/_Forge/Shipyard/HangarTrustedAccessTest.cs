#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Content.IntegrationTests.Tests._WF.ShipAccess;
using Content.Server._Forge.Shipyard.Hangar;
using Content.Server._NF.Shipyard.Systems;
using Content.Server._WF.ShipAccess;
using Content.Server._WF.Shipyard;
using Content.Server.Shuttles.Components;
using Content.Server.Shuttles.Systems;
using Content.Shared._NF.Shipyard.Prototypes;
using Content.Shared.Doors.Components;
using Robust.Shared.EntitySerialization.Systems;
using Content.Server.StationRecords;
using Content.Shared._WF.ShipAccess;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Inventory;
using Content.Shared.StationRecords;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Network;

namespace Content.IntegrationTests.Tests._Forge.Shipyard;

/// <summary>
/// The hangar remembers a ship's allow list by player and character, and lists each of them again with whatever
/// card they arrive with.
/// </summary>
[TestFixture]
[TestOf(typeof(ForgeHangarAccessSystem))]
public sealed class HangarTrustedAccessTest
{
    [Test]
    public async Task DoorSettingsSurviveSavingAndLoading()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var map = await pair.CreateTestMap();
        var friendId = new NetUserId(Guid.NewGuid());
        EntityUid hull = default;
        string? yaml = null;
        var entry = new HangarVesselEntry();
        Vector2 listedAt = default, sealedAt = default;

        await server.WaitAssertion(() =>
        {
            var hangar = entMan.System<ForgeHangarAccessSystem>();
            var access = entMan.System<WFShipAccessServerSystem>();
            var design = server.ProtoMan.Index<VesselPrototype>("Druid");
            server.System<SharedMapSystem>().CreateMap(out var mapId);
            Assert.That(server.System<MapLoaderSystem>().TryLoadGrid(mapId, design.ShuttlePath, out var grid), Is.True);
            var shuttle = grid!.Value.Owner;
            var ship = new Entity<WFShipAccessComponent>(shuttle, entMan.EnsureComponent<WFShipAccessComponent>(shuttle));

            var doors = Doors(shuttle);
            var sealedDoor = doors.First(d => entMan.HasComponent<DockingComponent>(d));
            var listed = doors.First(d => d != sealedDoor);
            sealedAt = entMan.GetComponent<TransformComponent>(sealedDoor).LocalPosition;
            listedAt = entMan.GetComponent<TransformComponent>(listed).LocalPosition;

            var friend = Person("Ben Ortiz", 2);
            hangar.Arrive(friendId, "Ben Ortiz", friend.Body);
            Assert.That(access.TryAddPerson(ship, friend.Body), Is.True);
            Assert.That(access.SetDoorRule(ship, listed, WFDoorAccessRule.PlayersOrCode), Is.True);
            Assert.That(access.SetDoorPlayer(ship, listed, ship.Comp.AllowList.Single().Key, true), Is.True);
            Assert.That(access.SetDoorCode(ship, listed, "1234"), Is.True);
            Assert.That(access.SetShipCode(ship, "4321"), Is.True);
            Assert.That(access.SetDoorRule(ship, sealedDoor, WFDoorAccessRule.Sealed), Is.True);

            entry.Trusted = hangar.Capture(shuttle);
            entry.Locked = false;
            server.System<DockingSystem>().UndockDocks(shuttle);
            Assert.That(server.System<ShipyardSystem>().TrySaveShip(shuttle, out yaml), Is.True);
            server.System<SharedMapSystem>().DeleteMap(mapId);
        });

        await server.WaitAssertion(() =>
        {
            var shipyard = server.System<ShipyardSystem>();
            shipyard.SetupShipyardIfNeeded();
            Assert.That(shipyard.TryAddSavedShip(yaml!, out var loaded), Is.True);
            hull = loaded!.Value;
            shipyard.StripForResale(hull, sameOwner: true);
            server.System<UsedShipReinitSystem>().ReinitLoadedShip(hull);

            var access = entMan.System<WFShipAccessServerSystem>();
            var ship = access.SetupShip(hull, null);
            entMan.System<ForgeHangarAccessSystem>().Restore(hull, entry);
            entMan.System<ForgeHangarAccessSystem>().Arrive(friendId, "Ben Ortiz", Person("Ben Ortiz", 7).Body);
            Assert.That(ship.Comp.Locked, Is.False);
        });

        await server.WaitRunTicks(120);

        await server.WaitAssertion(() =>
        {
            var listed = DoorAt(hull, listedAt);
            var sealedDoor = DoorAt(hull, sealedAt);
            var rule = entMan.GetComponent<WFDoorAccessRuleComponent>(listed);
            Assert.Multiple(() =>
            {
                Assert.That(rule.Rule, Is.EqualTo(WFDoorAccessRule.PlayersOrCode));
                Assert.That(rule.Players.Select(p => p.Id), Is.EqualTo(new[] { 7u }), "The door list holds this round's card.");
                Assert.That(entMan.GetComponent<WFDoorCodeComponent>(listed).Code, Is.EqualTo("1234"));
                Assert.That(entMan.GetComponent<WFShipAccessCodeComponent>(hull).ShipCode, Is.EqualTo("4321"));
                Assert.That(entMan.GetComponent<WFDoorAccessRuleComponent>(sealedDoor).Rule, Is.EqualTo(WFDoorAccessRule.Sealed));
                Assert.That(entMan.GetComponent<DoorBoltComponent>(sealedDoor).BoltsDown, Is.True, "A sealed airlock stays bolted.");
            });
        });

        await pair.CleanReturnAsync();
        return;

        List<EntityUid> Doors(EntityUid grid)
        {
            var result = new List<EntityUid>();
            var children = entMan.GetComponent<TransformComponent>(grid).ChildEnumerator;
            while (children.MoveNext(out var child))
            {
                if (entMan.HasComponent<DoorBoltComponent>(child) && !entMan.HasComponent<FirelockComponent>(child))
                    result.Add(child);
            }

            return result;
        }

        EntityUid DoorAt(EntityUid grid, Vector2 position)
        {
            return Doors(grid).Single(d => (entMan.GetComponent<TransformComponent>(d).LocalPosition - position).Length() < 0.1f);
        }

        (EntityUid Body, EntityUid Card) Person(string name, uint record)
        {
            var hands = entMan.System<SharedHandsSystem>();
            var (body, card) = ShipAccessTest.SpawnPersonWithCard(entMan, hands, map, name, record);
            Assert.That(hands.TryDrop(body, card), Is.True);
            Assert.That(entMan.System<InventorySystem>().TryEquip(body, card, "id", silent: true, force: true), Is.True);
            return (body, card);
        }
    }

    [Test]
    public async Task AllowListFollowsPlayersToTheNextShip()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var hangar = entMan.System<ForgeHangarAccessSystem>();
            var access = entMan.System<WFShipAccessServerSystem>();
            var friendId = new NetUserId(Guid.NewGuid());
            var guestId = new NetUserId(Guid.NewGuid());

            var stored = Ship();
            var friend = Person("Ben Ortiz", 2);
            var guest = Person("Gil Moss", 3);
            hangar.Arrive(friendId, "Ben Ortiz", friend.Body);
            hangar.Arrive(guestId, "Gil Moss", guest.Body);

            Assert.That(access.TryAddPerson(stored, friend.Body), Is.True);
            Assert.That(access.SetBuilder(stored, stored.Comp.AllowList.Single().Key, true), Is.True);
            access.OnGuestAccessGranted(stored, guest.Body);
            Assert.That(stored.Comp.AllowList, Has.Count.EqualTo(2));

            var remembered = hangar.Capture(stored);
            Assert.That(remembered.Select(p => p.UserId), Is.EqualTo(new[] { friendId.UserId }), "Console guests are not kept.");
            Assert.That(remembered.Single().Builder, Is.True);

            // The retrieved hull: nobody is listed until the character shows up with this round's card.
            var retrieved = Ship();
            hangar.Restore(retrieved, new HangarVesselEntry { Trusted = remembered });
            Assert.That(retrieved.Comp.AllowList, Is.Empty);
            Assert.That(hangar.Capture(retrieved), Has.Count.EqualTo(1), "Storing again keeps those who never arrived.");

            hangar.Arrive(friendId, "Another Character", Person("Another Character", 4).Body);
            Assert.That(retrieved.Comp.AllowList, Is.Empty, "Only the remembered character is admitted.");

            var again = Person("Ben Ortiz", 5);
            hangar.Arrive(friendId, "Ben Ortiz", again.Body);
            var entry = retrieved.Comp.AllowList.Single();
            Assert.That(entry.Name, Is.EqualTo("Ben Ortiz"));
            Assert.That(entry.Key.Id, Is.EqualTo(5u));
            Assert.That(entry.Builder, Is.True);

            // Clearing the list also forgets those still awaited.
            var cleared = Ship();
            hangar.Restore(cleared, new HangarVesselEntry { Trusted = remembered });
            access.ClearAllowList(cleared);
            Assert.That(hangar.Capture(cleared), Is.Empty);
        });

        await pair.CleanReturnAsync();
        return;

        Entity<WFShipAccessComponent> Ship()
        {
            var grid = server.System<SharedMapSystem>().CreateGridEntity(map.MapId);
            return (grid.Owner, entMan.EnsureComponent<WFShipAccessComponent>(grid.Owner));
        }

        (EntityUid Body, EntityUid Card) Person(string name, uint record)
        {
            var hands = entMan.System<SharedHandsSystem>();
            var (body, card) = ShipAccessTest.SpawnPersonWithCard(entMan, hands, map, name, record);
            Assert.That(hands.TryDrop(body, card), Is.True);
            Assert.That(entMan.System<InventorySystem>().TryEquip(body, card, "id", silent: true, force: true), Is.True);
            return (body, card);
        }
    }
}
