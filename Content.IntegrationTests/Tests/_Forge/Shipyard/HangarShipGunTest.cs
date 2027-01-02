#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Content.Server._Forge.ShipWeapons;
using Content.Server._NF.Shipyard.Systems;
using Content.Server._WG.Shipyard;
using Content.Server.Power.Components;
using Content.Shared.Power.Components;
using Content.Shared.Weapons.Ranged.Components;
using Content.Shared.Weapons.Ranged.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Forge.Shipyard;

/// <summary>Ship guns still fire after a hangar trip; those locked to a grid are not kept by self-built hulls.</summary>
[TestFixture]
[TestOf(typeof(UsedShipReinitSystem))]
public sealed class HangarShipGunTest
{
    private static readonly EntProtoId MiningLaser = "WGWeaponTurretMiningBeam";
    private static readonly EntProtoId LockedGun = "WeaponTurretType35";

    [Test]
    public async Task EveryShipGunFiresAtItsOwnRateAfterTheHangar()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = false, Dirty = true });
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var shipyard = entMan.System<ShipyardSystem>();
        var guns = entMan.System<SharedGunSystem>();
        var maps = entMan.System<SharedMapSystem>();
        var protoMan = server.ResolveDependency<IPrototypeManager>();

        await server.WaitAssertion(() =>
        {
            var ids = protoMan.EnumeratePrototypes<EntityPrototype>()
                .Where(proto => !proto.Abstract && proto.Components.ContainsKey("FireControllable") && proto.Components.ContainsKey("Gun"))
                .Select(proto => proto.ID)
                .OrderBy(id => id, StringComparer.Ordinal)
                .ToList();
            Assert.That(ids, Does.Contain(MiningLaser.Id));

            var tile = maps.GetTileRef(map.Grid, map.Grid.Comp, map.GridCoords).Tile;
            var rates = new Dictionary<string, float>();
            // One solid deck: separate tiles would split into grids of their own.
            for (var x = 0; x < 48; x++)
            {
                for (var y = 0; y <= ids.Count / 12 * 4; y++)
                    maps.SetTile(map.Grid, map.Grid.Comp, new Vector2i(x, y), tile);
            }

            for (var i = 0; i < ids.Count; i++)
            {
                var spot = new Vector2i(i % 12 * 4, i / 12 * 4);
                var gun = entMan.SpawnEntity(ids[i], new EntityCoordinates(map.Grid, spot + new Vector2(0.5f, 0.5f)));
                var comp = entMan.GetComponent<GunComponent>(gun);
                rates[ids[i]] = comp.FireRateModified;
                // As left by a round that ran for longer than this one.
                comp.LastFire = TimeSpan.FromHours(5);
                if (entMan.TryGetComponent(gun, out BatterySelfRechargerComponent? recharger))
                    recharger.NextAutoRecharge = TimeSpan.FromHours(5);
            }

            shipyard.SetupShipyardIfNeeded();
            Assert.That(shipyard.TrySaveShip(map.Grid, out var data), Is.True);
            Assert.That(shipyard.TryAddSavedShip(data!, out var loaded), Is.True);
            entMan.System<UsedShipReinitSystem>().ReinitLoadedShip(loaded!.Value);

            var seen = new HashSet<string>();
            EntityUid laser = default;
            var query = entMan.AllEntityQueryEnumerator<GunComponent, MetaDataComponent, TransformComponent>();
            while (query.MoveNext(out var uid, out var comp, out var meta, out var xform))
            {
                if (xform.ParentUid != loaded || meta.EntityPrototype?.ID is not { } id || !rates.TryGetValue(id, out var rate))
                    continue;

                seen.Add(id);
                Assert.That(comp.FireRateModified, Is.EqualTo(rate).Within(0.001f), $"{id} came back with another fire rate.");
                Assert.That(comp.LastFire, Is.EqualTo(TimeSpan.Zero), id);
                if (entMan.TryGetComponent(uid, out BatterySelfRechargerComponent? recharger))
                    Assert.That(recharger.NextAutoRecharge, Is.EqualTo(TimeSpan.Zero), id);
                if (id == MiningLaser.Id)
                    laser = uid;
            }

            Assert.That(ids.Except(seen), Is.Empty, "Guns lost in the hangar.");

            var battery = entMan.GetComponent<BatteryComponent>(laser);
            var charge = battery.CurrentCharge;
            guns.AttemptShoot(laser, laser, entMan.GetComponent<GunComponent>(laser), new EntityCoordinates(laser, 0f, 20f));
            Assert.That(battery.CurrentCharge, Is.LessThan(charge), "The mining laser does not fire.");
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task GridLockedGunsAreNotKept()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = false, Dirty = true });
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var maps = entMan.System<SharedMapSystem>();

        await server.WaitAssertion(() =>
        {
            var tile = maps.GetTileRef(map.Grid, map.Grid.Comp, map.GridCoords).Tile;
            for (var x = 0; x < 6; x++)
                maps.SetTile(map.Grid, map.Grid.Comp, new Vector2i(x, 0), tile);

            var locked = entMan.SpawnEntity(LockedGun, new EntityCoordinates(map.Grid, 0.5f, 0.5f));
            var made = entMan.SpawnEntity(MiningLaser, new EntityCoordinates(map.Grid, 4.5f, 0.5f));

            Assert.That(entMan.System<ShipWeaponHomeGridSystem>().RemoveLockedWeapons(map.Grid), Is.EqualTo(1));
            Assert.That(entMan.Deleted(locked), Is.True);
            Assert.That(entMan.Deleted(made), Is.False);
        });

        await pair.CleanReturnAsync();
    }
}
