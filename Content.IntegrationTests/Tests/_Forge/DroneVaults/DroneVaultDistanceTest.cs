#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Content.Server._Forge.DroneVaults;
using Content.Server._Mono.NPC.HTN;
using Content.Server._Mono.Projectiles.TargetSeeking;
using Content.Shared._Forge.CCVars;
using Content.Shared.Damage;
using Content.Shared.Projectiles;
using Robust.Server.Player;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;
using Robust.Shared.Physics.Components;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Forge.DroneVaults;

/// <summary>A vault generated next to a player appears far enough away to leave, and so do its guards.</summary>
[TestFixture]
[TestOf(typeof(DroneVaultSystem))]
public sealed class DroneVaultDistanceTest
{
    private static readonly EntProtoId Spawner = "ForgeDroneVaultSpawnerT1";
    private const float Minimum = 1500f;

    [Test]
    public async Task VaultAndGuardsKeepTheirDistanceFromPlayers()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true });
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var transform = entMan.System<SharedTransformSystem>();
        var session = server.ResolveDependency<IPlayerManager>().Sessions.Single();

        await server.WaitPost(() =>
        {
            var body = entMan.SpawnEntity("MobHuman", map.GridCoords);
            server.PlayerMan.SetAttachedEntity(session, body);
            entMan.SpawnEntity(Spawner, new MapCoordinates(new Vector2(250f, 0f), map.MapId));
        });

        // The guards load one a second.
        await pair.RunSeconds(6);

        await server.WaitAssertion(() =>
        {
            var player = transform.GetWorldPosition(session.AttachedEntity!.Value);
            var vaults = 0;
            var vaultQuery = entMan.EntityQueryEnumerator<DroneVaultComponent, TransformComponent>();
            while (vaultQuery.MoveNext(out _, out var vault, out var xform))
            {
                vaults++;
                Assert.That(vault.PendingGuards, Is.Empty);
                Assert.That(Vector2.Distance(transform.GetWorldPosition(xform), player), Is.GreaterThan(vault.GuardRadius));
            }

            var guards = 0;
            var guardQuery = entMan.EntityQueryEnumerator<DroneVaultGuardComponent, TransformComponent>();
            while (guardQuery.MoveNext(out _, out _, out var xform))
            {
                guards++;
                Assert.That(Vector2.Distance(transform.GetWorldPosition(xform), player), Is.GreaterThan(Minimum));
            }

            Assert.That(vaults, Is.EqualTo(1));
            Assert.That(guards, Is.EqualTo(3));
        });

        await pair.CleanReturnAsync();
    }

    /// <summary>Guards go for a ship within their reach, and for one beyond it only once it has shot at them.</summary>
    [Test]
    public async Task GuardsHuntWhoeverShootsThemFromAfar()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true });
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var transform = entMan.System<SharedTransformSystem>();
        var vaults = entMan.System<DroneVaultSystem>();
        var session = server.ResolveDependency<IPlayerManager>().Sessions.Single();
        EntityUid body = default;
        EntityUid vault = default;

        await server.WaitPost(() =>
        {
            // Drones flee the middle of the map, where the test takes place.
            server.CfgMan.SetCVar(ForgeCCVars.DroneInnerZoneRadius, 0f);
            body = entMan.SpawnEntity("MobHuman", map.GridCoords);
            server.PlayerMan.SetAttachedEntity(session, body);
            entMan.SpawnEntity(Spawner, new MapCoordinates(new Vector2(250f, 0f), map.MapId));
        });
        await pair.RunSeconds(6);

        List<EntityUid> Guards()
        {
            var guards = new List<EntityUid>();
            var query = entMan.EntityQueryEnumerator<DroneVaultGuardComponent>();
            while (query.MoveNext(out var uid, out _))
                guards.Add(uid);
            return guards;
        }

        // How many guards are flying at the player's ship rather than back to the vault.
        int Hunting()
        {
            var count = 0;
            var query = entMan.EntityQueryEnumerator<ShipSteererComponent, TransformComponent>();
            while (query.MoveNext(out _, out var steerer, out var xform))
            {
                if (xform.GridUid is { } grid && entMan.HasComponent<DroneVaultGuardComponent>(grid) &&
                    entMan.TryGetComponent(steerer.Coordinates.EntityId, out TransformComponent? target) &&
                    target.GridUid == map.Grid.Owner)
                    count++;
            }

            return count;
        }

        void MoveTo(float distance)
        {
            var at = transform.GetWorldPosition(vault);
            transform.SetWorldPosition(map.Grid.Owner, at - new Vector2(distance, 0f));
        }

        await server.WaitAssertion(() =>
        {
            var query = entMan.EntityQueryEnumerator<DroneVaultComponent>();
            Assert.That(query.MoveNext(out vault, out _), Is.True);
            // Stands in for a powered console: drones aim at those, and at people only in open space.
            entMan.AddComponent<ShipNpcTargetComponent>(entMan.SpawnEntity(null, map.GridCoords));
            MoveTo(2700f);
        });
        await pair.RunSeconds(5);

        await server.WaitAssertion(() =>
        {
            Assert.That(Hunting(), Is.Zero, "The guards attack a ship beyond their reach unprovoked.");
            MoveTo(1700f);
        });
        await pair.RunSeconds(5);

        await server.WaitAssertion(() =>
        {
            Assert.That(Hunting(), Is.GreaterThan(0), "The guards ignore a ship within their reach.");
            MoveTo(2700f);
        });
        await pair.RunSeconds(10);

        await server.WaitAssertion(() =>
        {
            Assert.That(Hunting(), Is.Zero, "The guards chase a ship that left their reach.");
            var guard = Guards()[0];
            var children = entMan.GetComponent<TransformComponent>(guard).ChildEnumerator;
            while (children.MoveNext(out var child))
            {
                if (!entMan.HasComponent<DamageableComponent>(child))
                    continue;

                var damage = new DamageSpecifier();
                damage.DamageDict["Blunt"] = 1;
                entMan.System<DamageableSystem>().TryChangeDamage(child, damage, origin: body);
                break;
            }

            Assert.That(vaults.CanTarget(guard, body), Is.True);
        });
        await pair.RunSeconds(5);

        await server.WaitAssertion(() => Assert.That(Hunting(), Is.GreaterThan(0), "Nobody answers fire from afar."));
        await pair.CleanReturnAsync();
    }

    /// <summary>A missile fired by one drone skips the drone in front of it and takes the ship behind.</summary>
    [Test]
    public async Task DroneMissilesSkipOtherDrones()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = false, Dirty = true });
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var maps = entMan.System<SharedMapSystem>();
        var transform = entMan.System<SharedTransformSystem>();
        EntityUid missile = default;
        EntityUid ship = default;

        await server.WaitPost(() =>
        {
            var tile = maps.GetTileRef(map.Grid, map.Grid.Comp, map.GridCoords).Tile;
            EntityUid Grid(float y, bool drone)
            {
                var grid = maps.CreateGridEntity(map.MapId);
                transform.SetWorldPosition(grid, new Vector2(500f, y));
                maps.SetTile(grid, grid.Comp, Vector2i.Zero, tile);
                entMan.AddComponent<TargetSeekingTargetComponent>(
                    entMan.SpawnEntity(null, new EntityCoordinates(grid, 0.5f, 0.5f)));
                if (drone)
                    entMan.AddComponent<ForgeDroneGridComponent>(grid);
                return grid;
            }

            var shooter = Grid(0f, true);
            Grid(-100f, true);
            ship = Grid(-200f, false);

            missile = entMan.SpawnEntity(null, new MapCoordinates(new Vector2(500.5f, -20f), map.MapId));
            entMan.AddComponent<PhysicsComponent>(missile);
            entMan.AddComponent<ProjectileComponent>(missile).Shooter =
                entMan.SpawnEntity(null, new EntityCoordinates(shooter, 0.5f, 0.5f));
            var seeking = entMan.AddComponent<TargetSeekingComponent>(missile);
            seeking.DetectionRange = 1000f;
            seeking.ScanArc = 360f;
            seeking.TrackDelay = 0f;
        });
        await pair.RunTicksSync(3);

        await server.WaitAssertion(() =>
            Assert.That(entMan.GetComponent<TargetSeekingComponent>(missile).CurrentTarget, Is.EqualTo(ship)));
        await pair.CleanReturnAsync();
    }
}
