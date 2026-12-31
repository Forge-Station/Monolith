#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Content.Server._Forge.ShipWeapons;
using Content.Server._NF.Shipyard.Systems;
using Content.Shared._Forge.ShipWeapons.Components;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Forge.Shipyard;

/// <summary>A hangar trip must not make a gun taken off another ship work on the ship it was stored with.</summary>
[TestFixture]
[TestOf(typeof(ShipWeaponHomeGridSystem))]
public sealed class HangarShipWeaponLockTest
{
    [Test]
    public async Task StoringShipDoesNotRebindForeignWeapon()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = false, Dirty = true });
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var shipyard = entMan.System<ShipyardSystem>();
        var homeGrids = entMan.System<ShipWeaponHomeGridSystem>();
        var transform = entMan.System<SharedTransformSystem>();
        var maps = entMan.System<SharedMapSystem>();
        var protoMan = server.ResolveDependency<IPrototypeManager>();

        await server.WaitAssertion(() =>
        {
            var weapon = protoMan.EnumeratePrototypes<EntityPrototype>()
                .Where(proto => !proto.Abstract && proto.Components.ContainsKey("ShipWeaponHomeGrid"))
                .OrderBy(proto => proto.ID, StringComparer.Ordinal)
                .First().ID;

            var tile = maps.GetTileRef(map.Grid, map.Grid.Comp, map.GridCoords).Tile;
            for (var x = 0; x < 6; x++)
                maps.SetTile(map.Grid, map.Grid.Comp, new Vector2i(x, 0), tile);

            var donor = maps.CreateGridEntity(map.MapId);
            transform.SetWorldPosition(donor, new Vector2(100, 100));
            maps.SetTile(donor, donor.Comp, Vector2i.Zero, tile);

            var own = entMan.SpawnEntity(weapon, new EntityCoordinates(map.Grid, 0.5f, 0.5f));
            var foreign = entMan.SpawnEntity(weapon, new EntityCoordinates(donor, 0.5f, 0.5f));
            Assert.That(homeGrids.IsOnHomeGrid(foreign), "The gun should be at home on the ship it came with.");

            transform.SetCoordinates(foreign, new EntityCoordinates(map.Grid, 4.5f, 0.5f));
            Assert.That(homeGrids.IsOnHomeGrid(own));
            Assert.That(homeGrids.IsOnHomeGrid(foreign), Is.False, "The gun should be locked on another ship.");

            shipyard.SetupShipyardIfNeeded();

            // Twice: the lock has to survive every later trip as well.
            EntityUid ship = map.Grid;
            for (var trip = 1; trip <= 2; trip++)
            {
                Assert.That(shipyard.TrySaveShip(ship, out var data), Is.True);
                Assert.That(shipyard.TryAddSavedShip(data!, out var loaded), Is.True);
                ship = loaded!.Value;

                var states = new Dictionary<bool, bool>();
                var query = entMan.AllEntityQueryEnumerator<ShipWeaponHomeGridComponent, TransformComponent>();
                while (query.MoveNext(out var uid, out var comp, out var xform))
                {
                    if (xform.GridUid == ship)
                        states.Add(xform.LocalPosition.X > 2f, homeGrids.IsOnHomeGrid(uid, comp));
                }

                Assert.That(states, Has.Count.EqualTo(2));
                Assert.That(states[false], Is.True, $"The ship's own gun was locked after trip {trip}.");
                Assert.That(states[true], Is.False, $"The foreign gun was rebound after trip {trip}.");
            }
        });

        await pair.CleanReturnAsync();
    }
}
