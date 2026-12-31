using System; // WOLFGATE(Wolfmed)
using System.Collections.Generic;
using System.Diagnostics; // WOLFGATE(Ci)
using System.IO; // WOLFGATE(Ci)
using System.Linq;
using System.Numerics;
using System.Text;
using Robust.Shared;
using Robust.Shared.Audio.Components;
using Robust.Shared.Configuration;
using Robust.Shared.GameObjects;
using Robust.Shared.Log;
using Robust.Shared.Map;
using Robust.Shared.Maths;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.Manager.Attributes;
using Robust.UnitTesting; // WOLFGATE(Ci)

namespace Content.IntegrationTests.Tests
{
    [TestFixture]
    [TestOf(typeof(EntityUid))]
    // WOLFGATE(Wolfmed): the spawn-all tests need about six gigabytes each; two at once go past the runner's heap limit
    [NonParallelizable]
    public sealed class EntityTest
    {
        private static readonly ProtoId<EntityCategoryPrototype> SpawnerCategory = "Spawner";

        [Test]
        public async Task SpawnAndDeleteAllEntitiesOnDifferentMaps()
        {
            // This test dirties the pair as it simply deletes ALL entities when done. Overhead of restarting the round
            // is minimal relative to the rest of the test.
            var settings = new PoolSettings { Dirty = true };
            await using var pair = await PoolManager.GetServerClient(settings);
            var server = pair.Server;
            var entityMan = server.ResolveDependency<IEntityManager>();
            var mapManager = server.System<SharedMapSystem>();
            var prototypeMan = server.ResolveDependency<IPrototypeManager>();
            var mapSystem = entityMan.System<SharedMapSystem>();

            // WOLFGATE(Wolfmed) START: in slices. All the prototypes at once, each on its own map and grid, held for 450
            // ticks, took the test host to 16.5 GB and the 16 GB runner cancelled the job every run. Each slice spawns,
            // runs the same 450 ticks and is deleted before the next, so every prototype still gets its update loops.
            var protoIds = new List<string>();
            await server.WaitPost(() =>
            {
                protoIds = prototypeMan
                    .EnumeratePrototypes<EntityPrototype>()
                    .Where(p => !p.Abstract)
                    .Where(p => !pair.IsTestPrototype(p))
                    .Where(p => !p.Components.ContainsKey("MapGrid")) // This will smash stuff otherwise.
                    .Where(p => !p.Components.ContainsKey("RoomFill")) // This comp can delete all entities, and spawn others
                    .Where(p => p.Categories.All(x => x.ID != SpawnerCategory)) // mono
                    .Select(p => p.ID)
                    .ToList();
            });

            for (var first = 0; first < protoIds.Count; first += SpawnAllSlice)
            {
                var slice = protoIds.Skip(first).Take(SpawnAllSlice).ToList();
                await server.WaitPost(() =>
                {
                    foreach (var protoId in slice)
                    {
                        mapSystem.CreateMap(out var mapId);
                        var grid = mapManager.CreateGridEntity(mapId);

                        // TODO: Fix this better in engine.
                        mapSystem.SetTile(grid.Owner, grid.Comp, Vector2i.Zero, new Tile(1));

                        var coord = new EntityCoordinates(grid.Owner, 0, 0);
                        SpawnEntity(entityMan, protoId, coord);
                    }
                });

                // await server.WaitRunTicks(450); // 15 seconds, enough to trigger most update loops
                await RunSpawnAllTicks(server, entityMan, "different-maps", first, protoIds.Count, slice);
                await server.WaitPost(() => DeleteEverything(entityMan, mapSystem));
                LogSpawnAllProgress($"different-maps {first}: deleted");
            }
            // WOLFGATE END

            await pair.CleanReturnAsync();
        }

        [Test]
        public async Task SpawnAndDeleteAllEntitiesInTheSameSpot()
        {
            // This test dirties the pair as it simply deletes ALL entities when done. Overhead of restarting the round
            // is minimal relative to the rest of the test.
            var settings = new PoolSettings { Dirty = true };
            await using var pair = await PoolManager.GetServerClient(settings);
            var server = pair.Server;
            // WOLFGATE(Ci) START: in slices, as the different-maps test; all at once ran the 16 GB runner out of memory
            var entityMan = server.ResolveDependency<IEntityManager>();
            var prototypeMan = server.ResolveDependency<IPrototypeManager>();
            var mapSystem = entityMan.System<SharedMapSystem>();

            var protoIds = new List<string>();
            await server.WaitPost(() =>
            {
                protoIds = prototypeMan
                    .EnumeratePrototypes<EntityPrototype>()
                    .Where(p => !p.Abstract)
                    .Where(p => !pair.IsTestPrototype(p))
                    .Where(p => !p.Components.ContainsKey("MapGrid")) // This will smash stuff otherwise.
                    .Where(p => !p.Components.ContainsKey("RoomFill")) // This comp can delete all entities, and spawn others
                    .Where(p => !p.Components.ContainsKey("GridSpawner")) // Mono - We shouldn't spawn grids.
                    .Where(p => !p.Components.ContainsKey("Meteor")) // Mono
                    .Where(p => p.Categories.All(x => x.ID != SpawnerCategory)) // mono
                    .Select(p => p.ID)
                    .ToList();
            });

            for (var first = 0; first < protoIds.Count; first += SameSpotSlice)
            {
                var slice = protoIds.Skip(first).Take(SameSpotSlice).ToList();
                var map = await pair.CreateTestMap();
                await server.WaitPost(() =>
                {
                    foreach (var protoId in slice)
                    {
                        SpawnEntity(entityMan, protoId, map.GridCoords); // Monolith
                    }
                });

                await RunSpawnAllTicks(server, entityMan, "same-spot", first, protoIds.Count, slice);
                await server.WaitPost(() => DeleteEverything(entityMan, mapSystem));
                LogSpawnAllProgress($"same-spot {first}: deleted");
            }
            // WOLFGATE END

            await pair.CleanReturnAsync();
        }

        // WOLFGATE(Wolfmed) START: the slice size and the delete of the sliced spawn-all test.
        /// <summary>Prototypes spawned per slice of the different-maps spawn-all test: about a seventh of them.</summary>
        private const int SpawnAllSlice = 2500;

        /// <summary>
        /// Maps first, so everything on them goes parent-first, as it does when a round ends. Deleting in enumeration
        /// order could delete a held item out of a live xenoborg's hand before its module, which
        /// DroppableBorgModuleSystem logs as an error; the order follows prototype file order, which differs between
        /// Windows and Linux, so it failed on CI only. Then whatever is left, and nothing may remain.
        /// </summary>
        private static void DeleteEverything(IEntityManager entityMan, SharedMapSystem mapSystem)
        {
            foreach (var mapId in mapSystem.GetAllMapIds().ToList())
            {
                mapSystem.DeleteMap(mapId);
            }

            var entityMetas = new List<(EntityUid, MetaDataComponent)>();
            var query = entityMan.AllEntityQueryEnumerator<MetaDataComponent>();
            while (query.MoveNext(out var uid, out var meta))
            {
                entityMetas.Add((uid, meta));
            }

            foreach (var (uid, meta) in entityMetas)
            {
                if (!meta.EntityDeleted)
                    entityMan.DeleteEntity(uid);
            }

            Assert.That(entityMan.EntityCount, Is.Zero);

            // The slice's garbage goes now, not when the next slice has already been spawned on top of it.
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        // WOLFGATE END

        // WOLFGATE(Ci) START: timed progress of the spawn-all slices, so a slow core shard shows where the time goes
        /// <summary>
        /// Prototypes per slice of the same-spot test. Smaller than <see cref="SpawnAllSlice"/>: in one spot, portals,
        /// EMPs and the like act on everything piled with them, so a slice's cost grows with its square.
        /// </summary>
        private const int SameSpotSlice = 1000;

        /// <summary>
        /// Runs a slice's 450 ticks in thirds, logging after each. A slice whose first third is over 30 seconds has its
        /// prototypes written out, to bisect what made it slow.
        /// </summary>
        private static async Task RunSpawnAllTicks(RobustIntegrationTest.ServerIntegrationInstance server,
            IEntityManager entityMan, string test, int first, int total, List<string> slice)
        {
            LogSpawnAllProgress($"{test} {first}/{total}: spawned, {entityMan.EntityCount} entities");
            var watch = Stopwatch.StartNew();
            for (var third = 1; third <= 3; third++)
            {
                await server.WaitRunTicks(150); // 450 in all: 15 seconds, enough to trigger most update loops
                LogSpawnAllProgress($"{test} {first}/{total}: {third * 150} ticks, {entityMan.EntityCount} entities");
                if (third != 1 || watch.Elapsed.TotalSeconds <= 30)
                    continue;

                File.AppendAllText(Path.Combine(TestContext.CurrentContext.WorkDirectory, "spawn-all-slow-slices.txt"),
                    $"{test} {first} ({watch.Elapsed.TotalSeconds:F0} s): {string.Join(' ', slice)}\n");
            }
        }

        /// <summary>Writes a timed line with the heap and working set to the test log and to a file the CI artifact keeps.</summary>
        private static void LogSpawnAllProgress(string message)
        {
            var line = $"{DateTime.UtcNow:HH:mm:ss} {message}; heap {GC.GetTotalMemory(false) >> 20} MB, "
                + $"working set {Environment.WorkingSet >> 20} MB, gen2 GCs {GC.CollectionCount(2)}";
            TestContext.Progress.WriteLine(line);
            File.AppendAllText(Path.Combine(TestContext.CurrentContext.WorkDirectory, "spawn-all-progress.txt"),
                line + "\n");
        }

        // WOLFGATE END

        /// <summary>
        ///     Variant of <see cref="SpawnAndDeleteAllEntitiesOnDifferentMaps"/> that also launches a client and dirties
        ///     all components on every entity.
        /// </summary>
        [Test]
        [Ignore("Preventing CI tests from failing")] // Frontier: FIXME - these take forever to run and fail.
        public async Task SpawnAndDirtyAllEntities()
        {
            // This test dirties the pair as it simply deletes ALL entities when done. Overhead of restarting the round
            // is minimal relative to the rest of the test.
            var settings = new PoolSettings { Connected = true, Dirty = true };
            await using var pair = await PoolManager.GetServerClient(settings);
            var server = pair.Server;
            var client = pair.Client;

            var cfg = server.ResolveDependency<IConfigurationManager>();
            var prototypeMan = server.ResolveDependency<IPrototypeManager>();
            var mapManager = server.System<SharedMapSystem>();
            var sEntMan = server.ResolveDependency<IEntityManager>();
            var mapSys = server.System<SharedMapSystem>();

            Assert.That(cfg.GetCVar(CVars.NetPVS), Is.False);

            var protoIds = prototypeMan
                .EnumeratePrototypes<EntityPrototype>()
                .Where(p => !p.Abstract)
                .Where(p => !pair.IsTestPrototype(p))
                .Where(p => !p.Components.ContainsKey("MapGrid")) // This will smash stuff otherwise.
                .Where(p => p.Categories.All(x => x.ID != SpawnerCategory)) // mono
                .Select(p => p.ID)
                .ToList();

            await server.WaitPost(() =>
            {
                foreach (var protoId in protoIds)
                {
                    mapSys.CreateMap(out var mapId);
                    var grid = mapManager.CreateGridEntity(mapId);
                    var ent = SpawnEntity(sEntMan, protoId, new EntityCoordinates(grid.Owner, 0.5f, 0.5f)); // Monolith

                    foreach (var (_, component) in sEntMan.GetNetComponents(ent))
                    {
                        sEntMan.Dirty(ent, component);
                    }
                }
            });

            await pair.RunTicksSync(15);

            // Make sure the client actually received the entities
            // 500 is completely arbitrary. Note that the client & sever entity counts aren't expected to match.
            Assert.That(client.ResolveDependency<IEntityManager>().EntityCount, Is.GreaterThan(500));

            await server.WaitPost(() =>
            {
                static IEnumerable<(EntityUid, TComp)> Query<TComp>(IEntityManager entityMan)
                    where TComp : Component
                {
                    var query = entityMan.AllEntityQueryEnumerator<TComp>();
                    while (query.MoveNext(out var uid, out var meta))
                    {
                        yield return (uid, meta);
                    }
                }

                var entityMetas = Query<MetaDataComponent>(sEntMan).ToList();
                foreach (var (uid, meta) in entityMetas)
                {
                    if (!meta.EntityDeleted)
                        sEntMan.DeleteEntity(uid);
                }

                Assert.That(sEntMan.EntityCount, Is.Zero);
            });

            await pair.CleanReturnAsync();
        }

        /// <summary>
        /// This test checks that spawning and deleting an entity doesn't somehow create other unrelated entities.
        /// </summary>
        /// <remarks>
        /// Unless an entity is intentionally designed to spawn other entities (e.g., mob spawners), they should
        /// generally not spawn unrelated / detached entities. Any entities that do get spawned should be parented to
        /// the spawned entity (e.g., in a container). If an entity needs to spawn an entity somewhere in null-space,
        /// it should delete that entity when it is no longer required. This test mainly exists to prevent "entity leak"
        /// bugs, where spawning some entity starts spawning unrelated entities in null space that stick around after
        /// the original entity is gone.
        ///
        /// Note that this isn't really a strict requirement, and there are probably quite a few edge cases. Its a pretty
        /// crude test to try catch issues like this, and possibly should just be disabled.
        /// </remarks>
        [Test]
        [Ignore("Even wizden calls this test ass")]
        public async Task SpawnAndDeleteEntityCountTest()
        {
            var settings = new PoolSettings { Connected = true, Dirty = true };
            await using var pair = await PoolManager.GetServerClient(settings);
            var mapSys = pair.Server.System<SharedMapSystem>();
            var server = pair.Server;
            var client = pair.Client;

            var excluded = new[]
            {
                "MapGrid",
                "StationEvent",
                "TimedDespawn",
                "TransferMindOnDespawn", // Frontier
                "BluespaceErrorRule", // Frontier

                // makes an announcement on mapInit.
                "AnnounceOnSpawn",
            };

            Assert.That(server.CfgMan.GetCVar(CVars.NetPVS), Is.False);

            var protoIds = server.ProtoMan
                .EnumeratePrototypes<EntityPrototype>()
                .Where(p => !p.Abstract)
                .Where(p => !pair.IsTestPrototype(p))
                .Where(p => !excluded.Any(p.Components.ContainsKey))
                .Where(p => p.Categories.All(x => x.ID != SpawnerCategory))
                .Select(p => p.ID)
                .ToList();

            protoIds.Sort();
            var mapId = MapId.Nullspace;

            await server.WaitPost(() =>
            {
                mapSys.CreateMap(out mapId);
            });

            var coords = new MapCoordinates(Vector2.Zero, mapId);

            await pair.RunTicksSync(3);

            // We consider only non-audio entities, as some entities will just play sounds when they spawn.
            int Count(IEntityManager ent) => ent.EntityCount - ent.Count<AudioComponent>();
            IEnumerable<EntityUid> Entities(IEntityManager entMan) => entMan.GetEntities().Where(e => !entMan.HasComponent<AudioComponent>(e));

            await Assert.MultipleAsync(async () =>
            {
                foreach (var protoId in protoIds)
                {
                    var count = Count(server.EntMan);
                    var clientCount = Count(client.EntMan);
                    var serverEntities = new HashSet<EntityUid>(Entities(server.EntMan));
                    var clientEntities = new HashSet<EntityUid>(Entities(client.EntMan));
                    EntityUid uid = default;
                    await server.WaitPost(() => uid = SpawnEntity(server.EntMan, protoId, coords)); // Monolith
                    await pair.RunTicksSync(3);

                    // If the entity deleted itself, check that it didn't spawn other entities
                    if (!server.EntMan.EntityExists(uid))
                    {
                        Assert.That(Count(server.EntMan), Is.EqualTo(count), $"Server prototype {protoId} failed on deleting itself\n" +
                            BuildDiffString(serverEntities, Entities(server.EntMan), server.EntMan));
                        Assert.That(Count(client.EntMan), Is.EqualTo(clientCount), $"Client prototype {protoId} failed on deleting itself\n" +
                            $"Expected {clientCount} and found {client.EntMan.EntityCount}.\n" +
                            $"Server count was {count}.\n" +
                            BuildDiffString(clientEntities, Entities(client.EntMan), client.EntMan));
                        continue;
                    }

                    // Check that the number of entities has increased.
                    Assert.That(Count(server.EntMan), Is.GreaterThan(count), $"Server prototype {protoId} failed on spawning as entity count didn't increase\n" +
                        BuildDiffString(serverEntities, Entities(server.EntMan), server.EntMan));
                    Assert.That(Count(client.EntMan), Is.GreaterThan(clientCount), $"Client prototype {protoId} failed on spawning as entity count didn't increase\n" +
                        $"Expected at least {clientCount} and found {client.EntMan.EntityCount}. " +
                        $"Server count was {count}.\n" +
                        BuildDiffString(clientEntities, Entities(client.EntMan), client.EntMan));

                    await server.WaitPost(() => server.EntMan.DeleteEntity(uid));
                    await pair.RunTicksSync(3);

                    // Check that the number of entities has gone back to the original value.
                    Assert.That(Count(server.EntMan), Is.EqualTo(count), $"Server prototype {protoId} failed on deletion: count didn't reset properly\n" +
                        BuildDiffString(serverEntities, Entities(server.EntMan), server.EntMan));
                    Assert.That(Count(client.EntMan), Is.EqualTo(clientCount), $"Client prototype {protoId} failed on deletion: count didn't reset properly:\n" +
                        $"Expected {clientCount} and found {Count(client.EntMan)}.\n" +
                        $"Server count was {count}.\n" +
                        BuildDiffString(clientEntities, Entities(client.EntMan), client.EntMan));
                }
            });

            await pair.CleanReturnAsync();
        }

        private static string BuildDiffString(IEnumerable<EntityUid> oldEnts, IEnumerable<EntityUid> newEnts, IEntityManager entMan)
        {
            var sb = new StringBuilder();
            var addedEnts = newEnts.Except(oldEnts);
            var removedEnts = oldEnts.Except(newEnts);
            if (addedEnts.Any())
                sb.AppendLine("Listing new entities:");
            foreach (var addedEnt in addedEnts)
            {
                sb.AppendLine(entMan.ToPrettyString(addedEnt));
            }
            if (removedEnts.Any())
                sb.AppendLine("Listing removed entities:");
            foreach (var removedEnt in removedEnts)
            {
                sb.AppendLine("\t" + entMan.ToPrettyString(removedEnt));
            }
            return sb.ToString();
        }

        private static bool HasRequiredDataField(Component component)
        {
            foreach (var field in component.GetType().GetFields())
            {
                foreach (var attribute in field.GetCustomAttributes(true))
                {
                    if (attribute is not DataFieldAttribute dataField)
                        continue;

                    if (dataField.Required)
                        return true;
                }
            }
            foreach (var property in component.GetType().GetProperties())
            {
                foreach (var attribute in property.GetCustomAttributes(true))
                {
                    if (attribute is not DataFieldAttribute dataField)
                        continue;

                    if (dataField.Required)
                        return true;
                }
            }
            return false;
        }

        [Test]
        public async Task AllComponentsOneToOneDeleteTest()
        {
            var skipComponents = new[]
            {
                "DebugExceptionOnAdd", // Debug components that explicitly throw exceptions
                "DebugExceptionExposeData",
                "DebugExceptionInitialize",
                "DebugExceptionStartup",
                "GridFill",
                "RoomFill",
                "Map", // We aren't testing a map entity in this test
                "MapGrid",
                "Broadphase",
                "StationData", // errors when removed mid-round
                "StationJobs",
                "ActiveGameRule", // Requires GameRule :P
                "Actor", // We aren't testing actor components, those need their player session set.
                "BlobFloorPlanBuilder", // Implodes if unconfigured.
                "DebrisFeaturePlacerController", // Above.
                "LoadedChunk", // Worldgen chunk loading malding.
                "BiomeSelection", // Whaddya know, requires config.
                "ActivatableUI", // Frontier: Requires enum key
                "AlertLevel", // Frontier: requires alert set
                "BluespaceErrorRule", // Frontier
                "GridSpawner", // mono - i wouldn't
            };

            await using var pair = await PoolManager.GetServerClient();
            var server = pair.Server;
            var entityManager = server.ResolveDependency<IEntityManager>();
            var componentFactory = server.ResolveDependency<IComponentFactory>();
            var logmill = server.ResolveDependency<ILogManager>().GetSawmill("EntityTest");

            await pair.CreateTestMap();
            await server.WaitRunTicks(5);
            var testLocation = pair.TestMap.GridCoords;

            await server.WaitAssertion(() =>
            {
                Assert.Multiple(() =>
                {

                    foreach (var type in componentFactory.AllRegisteredTypes)
                    {
                        var component = (Component)componentFactory.GetComponent(type);
                        var name = componentFactory.GetComponentName(type);

                        if (HasRequiredDataField(component))
                            continue;

                        // If this component is ignored
                        if (skipComponents.Contains(name))
                        {
                            continue;
                        }

                        var entity = SpawnEntity(entityManager, null, testLocation); // Monolith

                        Assert.That(entityManager.GetComponent<MetaDataComponent>(entity).EntityInitialized);

                        // The component may already exist if it is a mandatory component
                        // such as MetaData or Transform
                        if (entityManager.HasComponent(entity, type))
                        {
                            entityManager.DeleteEntity(entity);
                            continue;
                        }

                        logmill.Debug($"Adding component: {name}");

                        Assert.DoesNotThrow(() =>
                            {
                                entityManager.AddComponent(entity, component);
                            }, "Component '{0}' threw an exception.",
                            name);

                        entityManager.DeleteEntity(entity);
                    }
                });
            });

            await pair.CleanReturnAsync();
        }

        private EntityUid SpawnEntity(
            IEntityManager entManager,
            string protoName,
            MapCoordinates coordinates,
            ComponentRegistry registry = null)
        {
            try
            {
                return entManager.SpawnEntity(protoName, coordinates, registry);
            }
            catch (Exception e)
            {
                // hey look, it tells you specifically what entity now!
                Assert.Fail($"Failed to spawn entity {protoName}\n{e}");
            }

            return EntityUid.Invalid;
        }

        private EntityUid SpawnEntity(
            IEntityManager entManager,
            string protoName,
            EntityCoordinates coordinates,
            ComponentRegistry registry = null)
        {
            try
            {
                return entManager.SpawnEntity(protoName, coordinates, registry);
            }
            catch (Exception e)
            {
                // hey look, it tells you specifically what entity now!
                Assert.Fail($"Failed to spawn entity {protoName}\n{e}");
            }

            return EntityUid.Invalid;
        }
    }
}
