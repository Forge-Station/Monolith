using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Content.IntegrationTests.Pair;
using Content.Server._Forge.Drones.Components;
using Content.Server._Forge.DroneVaults;
using Content.Server._Mono.NPC.HTN;
using Content.Server.NPC.HTN;
using Content.Server.NPC.Queries;
using Content.Server.NPC.Systems;
using Content.Shared._Forge.DroneVaults;
using Content.Shared.Projectiles;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;
using Robust.Shared.Physics.Components;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Forge.DroneVaults;

[TestFixture]
[TestOf(typeof(DroneVaultSystem))]
public sealed class DroneVaultTest
{
    [TestPrototypes]
    private const string Prototypes = @"
- type: entity
  id: DroneVaultTestTarget
  components:
  - type: ShipNpcTarget
    needGrid: Either

- type: entity
  id: DroneVaultTestSpawner
  components:
  - type: DroneVaultSpawner
    vaults:
      ForgeDroneVaultResearch: 1
    droneCount: 3
    drones:
      ForgeDroneAttackT1A: 1
      ForgeDroneDefenseT1A: 1
";

    /// <summary>
    /// Every drone map loads and has a core the vault system can give guard duty to.
    /// </summary>
    [Test]
    public async Task DronesHaveGuardableCores()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var loader = server.System<MapLoaderSystem>();
        var maps = server.System<SharedMapSystem>();

        foreach (var drone in server.ProtoMan.EnumeratePrototypes<ForgeDronePrototype>().ToList())
        {
            await server.WaitAssertion(() =>
            {
                maps.CreateMap(out var map);
                Assert.That(loader.TryLoadGrid(map, drone.Path, out var grid), $"{drone.ID} did not load.");

                var cores = new List<string>();
                var query = entMan.EntityQueryEnumerator<HTNComponent, TransformComponent>();
                while (query.MoveNext(out _, out var htn, out var xform))
                {
                    if (xform.GridUid == grid!.Value.Owner)
                        cores.Add(htn.RootTask.Task);
                }

                Assert.That(cores, Has.Some.AnyOf("AttackerShuttleSmartCompound", "RammerShuttleSmartCompound"), drone.ID);
                maps.DeleteMap(map);
            });
        }

        await pair.CleanReturnAsync();
    }

    /// <summary>
    /// Every vault has loot for each tier of guard, and loot spots on its floor.
    /// </summary>
    [Test]
    public async Task VaultsHaveLootSpots()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var loader = server.System<MapLoaderSystem>();
        var maps = server.System<SharedMapSystem>();

        await server.WaitAssertion(() =>
        {
            foreach (var vault in server.ProtoMan.EnumeratePrototypes<ForgeDroneVaultPrototype>())
            {
                var path = vault.Path;
                Assert.That(vault.Loot.Keys, Is.EquivalentTo(Enum.GetValues<ForgeDroneTier>()), $"{vault.ID} misses loot.");
                maps.CreateMap(out var map);
                Assert.That(loader.TryLoadGrid(map, path, out var grid), $"{path} did not load.");

                var spots = 0;
                var query = entMan.EntityQueryEnumerator<DroneVaultLootMarkerComponent, TransformComponent>();
                while (query.MoveNext(out _, out _, out var xform))
                {
                    if (xform.GridUid != grid!.Value.Owner)
                        continue;

                    spots++;
                    Assert.That(maps.GetTileRef(grid.Value, xform.Coordinates).Tile.IsEmpty, Is.False,
                        $"{path} has a loot spot in space at {xform.LocalPosition}");
                }

                Assert.That(spots, Is.GreaterThan(0), $"{path} has no loot spots.");
                maps.DeleteMap(map);
            }
        });

        await pair.CleanReturnAsync();
    }

    /// <summary>
    /// A spawner makes one vault with its guards and loot, the guards see targets near the vault but not far ones,
    /// and a second spawner nearby makes nothing.
    /// </summary>
    [Test]
    [TestCase("ForgeDroneVaultSpawnerT1", 3)]
    [TestCase("ForgeDroneVaultSpawnerT12", 3)]
    [TestCase("ForgeDroneVaultSpawnerT2", 2)]
    public async Task VaultIsGuarded(string spawner, int guards)
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Dirty = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var xforms = server.System<SharedTransformSystem>();
        var utility = server.System<NPCUtilitySystem>();
        MapId map = default;

        await server.WaitPost(() =>
        {
            server.System<SharedMapSystem>().CreateMap(out map);
            entMan.SpawnEntity(spawner, new MapCoordinates(Vector2.Zero, map));
            entMan.SpawnEntity(spawner, new MapCoordinates(new Vector2(1000f, 0f), map));
        });
        await pair.RunSeconds(5);

        await server.WaitAssertion(() =>
        {
            var vaults = entMan.EntityQuery<DroneVaultComponent>().ToList();
            Assert.That(vaults, Has.Count.EqualTo(1));
            var vault = vaults[0].Owner;
            var at = xforms.GetWorldPosition(vault);

            Assert.That(entMan.EntityQuery<DroneVaultLootMarkerComponent>(), Is.Empty, "Loot spots were not filled.");
            Assert.That(entMan.EntityQuery<DroneVaultGuardComponent>().Count(), Is.EqualTo(guards));

            var cores = new List<HTNComponent>();
            var query = entMan.EntityQueryEnumerator<HTNComponent>();
            while (query.MoveNext(out _, out var htn))
            {
                if (htn.RootTask.Task.StartsWith("ForgeDroneVault"))
                    cores.Add(htn);
            }

            Assert.That(cores, Has.Count.GreaterThanOrEqualTo(guards));

            var target = entMan.SpawnEntity("DroneVaultTestTarget", new MapCoordinates(at + new Vector2(1500f, 0f), map));
            foreach (var core in cores)
            {
                Assert.That(utility.GetEntities(core.Blackboard, "NearbyShuttleTargets").GetHighest(), Is.EqualTo(target));
            }

            xforms.SetWorldPosition(target, at + new Vector2(2500f, 0f));
            foreach (var core in cores)
            {
                Assert.That(utility.GetEntities(core.Blackboard, "NearbyShuttleTargets").GetHighest(), Is.EqualTo(EntityUid.Invalid));
            }
        });

        await pair.CleanReturnAsync();
    }

    /// <summary>
    /// Every drone, as mapped, has the power and thrust to attack: rammers close in, the rest open fire.
    /// </summary>
    [Test]
    public async Task EveryDroneAttacks()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var xforms = server.System<SharedTransformSystem>();
        var loader = server.System<MapLoaderSystem>();
        var drones = server.ProtoMan.EnumeratePrototypes<ForgeDronePrototype>().OrderBy(d => d.ID).ToList();
        var grids = new List<(ForgeDronePrototype Drone, EntityUid Grid)>();
        var fired = new HashSet<EntityUid>();
        var closest = new Dictionary<string, float>();
        EntityUid target = default;
        const float start = 700f;

        await server.WaitPost(() =>
        {
            server.System<SharedMapSystem>().CreateMap(out var map);
            target = entMan.SpawnEntity("DroneVaultTestTarget", new MapCoordinates(Vector2.Zero, map));
            server.PlayerMan.SetAttachedEntity(pair.Player!, target);

            for (var i = 0; i < drones.Count; i++)
            {
                var at = new Angle(MathF.Tau * i / drones.Count).ToVec() * start;
                Assert.That(loader.TryLoadGrid(map, drones[i].Path, out var grid, offset: at));
                grids.Add((drones[i], grid!.Value.Owner));
                closest[drones[i].ID] = start;
            }
        });

        for (var i = 0; i < 25; i++)
        {
            await pair.RunSeconds(1);
            await server.WaitPost(() =>
            {
                CollectFiring(entMan, fired);
                foreach (var (drone, grid) in grids)
                {
                    if (entMan.EntityExists(grid))
                        closest[drone.ID] = Math.Min(closest[drone.ID], xforms.GetWorldPosition(grid).Length());
                }
            });
        }

        using (Assert.EnterMultipleScope())
        {
            foreach (var (drone, grid) in grids)
            {
                if (drone.ID.Contains("Ram"))
                    Assert.That(closest[drone.ID], Is.LessThan(start - 150f), $"{drone.ID} does not close in.");
                else
                    Assert.That(fired, Does.Contain(grid), $"{drone.ID} does not fire.");
            }
        }

        await pair.CleanReturnAsync();
    }

    /// <summary>
    /// Guards fire on whoever comes near the vault, and are back beside it once they have left.
    /// </summary>
    [Test]
    public async Task GuardsFireAndReturn()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var xforms = server.System<SharedTransformSystem>();
        EntityUid target = default;
        EntityUid vault = default;
        var fired = new HashSet<EntityUid>();

        await server.WaitPost(() =>
        {
            server.System<SharedMapSystem>().CreateMap(out var map);
            entMan.SpawnEntity("DroneVaultTestSpawner", new MapCoordinates(Vector2.Zero, map));
            target = entMan.SpawnEntity("DroneVaultTestTarget", new MapCoordinates(new Vector2(3000f, 0f), map));
            server.PlayerMan.SetAttachedEntity(pair.Player!, target);
        });
        await pair.RunSeconds(10);

        List<EntityUid> guards = default!;
        await server.WaitAssertion(() =>
        {
            vault = entMan.EntityQuery<DroneVaultComponent>().Single().Owner;
            guards = entMan.EntityQuery<DroneVaultGuardComponent>().Select(g => g.Owner).ToList();
            Assert.That(guards, Has.Count.EqualTo(3));
            CollectFiring(entMan, fired);
            Assert.That(fired, Is.Empty, "Fired on someone far from the vault.");
            xforms.SetWorldPosition(target, new Vector2(900f, 0f));
        });

        for (var i = 0; i < 30; i++)
        {
            await pair.RunSeconds(1);
            await server.WaitPost(() => CollectFiring(entMan, fired));
        }

        await server.WaitAssertion(() =>
        {
            foreach (var guard in guards)
            {
                Assert.That(fired, Does.Contain(guard), $"{entMan.ToPrettyString(guard)} did not fire.");
            }

            Assert.That(fired, Does.Contain(vault), "The vault did not fire.");
            xforms.SetWorldPosition(target, new Vector2(3000f, 0f));
        });
        await pair.RunSeconds(60);

        await server.WaitAssertion(() =>
        {
            foreach (var guard in guards)
            {
                var distance = Vector2.Distance(xforms.GetWorldPosition(guard), xforms.GetWorldPosition(vault));
                var speed = entMan.GetComponent<PhysicsComponent>(guard).LinearVelocity.Length();
                Assert.That(distance, Is.LessThan(450f), $"{entMan.ToPrettyString(guard)} is {distance} m out at {speed} m/s.");
            }
        });

        await pair.CleanReturnAsync();
    }

    /// <summary>
    /// An ambush near the sector's centre surrounds its target and stays, though other drones are driven off there.
    /// </summary>
    [Test]
    public async Task AmbushStaysNearCentre()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var xforms = server.System<SharedTransformSystem>();
        var at = new Vector2(5000f, 0f);
        List<EntityUid> cores = default!;

        await server.WaitAssertion(() =>
        {
            server.System<SharedMapSystem>().CreateMap(out var map);
            var target = entMan.SpawnEntity("DroneVaultTestTarget", new MapCoordinates(at, map));
            server.PlayerMan.SetAttachedEntity(pair.Player!, target);

            cores = server.System<DroneVaultSystem>().SpawnAmbush("ForgeDroneSpawnerAmbush", new MapCoordinates(at, map));
            var grids = cores.Select(core => entMan.GetComponent<TransformComponent>(core).GridUid!.Value).Distinct().ToList();
            Assert.That(grids, Has.Count.EqualTo(3));
            foreach (var grid in grids)
            {
                Assert.That(Vector2.Distance(xforms.GetWorldPosition(grid), at), Is.InRange(700f, 1200f));
            }
        });

        // Longer than the drive-off check and its delay together.
        await pair.RunSeconds(35);

        await server.WaitAssertion(() =>
        {
            Assert.That(entMan.Count<DroneInnerZoneFleeGridComponent>(), Is.Zero, "The ambush was driven off.");
            Assert.That(cores.Where(core => entMan.EntityExists(core)), Is.Not.Empty, "The ambush is gone.");
        });

        await pair.CleanReturnAsync();
    }

    /// <summary>
    /// Adds the grids whose guns have projectiles in flight.
    /// </summary>
    private static void CollectFiring(IEntityManager entMan, HashSet<EntityUid> grids)
    {
        var query = entMan.EntityQueryEnumerator<ProjectileComponent>();
        while (query.MoveNext(out _, out var projectile))
        {
            if (projectile.Weapon is { } weapon && entMan.TryGetComponent(weapon, out TransformComponent xform) &&
                xform.GridUid is { } grid)
                grids.Add(grid);
        }
    }
}
