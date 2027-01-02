#nullable enable
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using Content.Server._Forge.Performance;
using Content.Server.GameTicking;
using Content.Shared._WG.CCVar;
using Content.Shared._NF.Shipyard.Prototypes;
using Content.Shared.CCVar;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Network;

namespace Content.IntegrationTests.Tests._Forge.Performance;

/// <summary>
/// Not a check: runs a real round of one of our presets with a player in it and prints, every few minutes of game
/// time, the managed memory and what the world gained. Run by hand when the server's memory grows.
/// </summary>
[TestFixture, Explicit]
[TestOf(typeof(ServerGameTicker))]
public sealed class RoundMemoryTest
{
    /// <summary>Real time after which the run stops, whatever game time it got to.</summary>
    private static readonly TimeSpan WallLimit = TimeSpan.FromMinutes(Environment.GetEnvironmentVariable("FORGE_MEM_MINUTES") is { } set ? int.Parse(set) : 6);

    [TestCase("MonoADS", true)]
    [TestCase("MonoADS", false)]
    public async Task Grow(string preset, bool planets)
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings
        {
            InLobby = true, Dirty = true, Map = "Icarus",
        });
        var server = pair.Server;
        var entMan = server.EntMan;
        var ticker = server.System<ServerGameTicker>();
        var prototypes = new Dictionary<string, int>();
        var components = new Dictionary<string, int>();
        var collections = new Dictionary<string, int>();

        async Task Report(string when)
        {
            await server.WaitPost(() =>
            {
                // Before the forced collection: what the process really takes while running.
                using var self = Process.GetCurrentProcess();
                TestContext.Out.WriteLine($"MEM {preset} planets={planets} {when} running: process {self.WorkingSet64 / 1048576} MB, peak {self.PeakWorkingSet64 / 1048576} MB, committed {GC.GetGCMemoryInfo().TotalCommittedBytes / 1048576} MB, server GC {System.Runtime.GCSettings.IsServerGC}");
                var managed = GC.GetTotalMemory(true) / 1048576;
                var working = Process.GetCurrentProcess().WorkingSet64 / 1048576;
                var protos = new Dictionary<string, int>();
                var maps = new Dictionary<string, int>();
                var query = entMan.AllEntityQueryEnumerator<MetaDataComponent, TransformComponent>();
                while (query.MoveNext(out _, out var meta, out var xform))
                {
                    var id = meta.EntityPrototype?.ID ?? "(none)";
                    protos[id] = protos.GetValueOrDefault(id) + 1;
                    var map = xform.MapUid is { } uid ? entMan.GetComponent<MetaDataComponent>(uid).EntityName : "nullspace";
                    maps[map] = maps.GetValueOrDefault(map) + 1;
                }

                var comps = new Dictionary<string, int>();
                foreach (var type in entMan.ComponentFactory.AllRegisteredTypes)
                {
                    comps[type.Name] = entMan.Count(type);
                }

                TestContext.Out.WriteLine($"MEM {preset} planets={planets} {when}: managed {managed} MB, process {working} MB, {entMan.EntityCount} entities");
                TestContext.Out.WriteLine("MEM   maps: " + string.Join(", ", maps.OrderByDescending(p => p.Value).Take(10).Select(p => $"{p.Key} {p.Value}")));
                TestContext.Out.WriteLine("MEM   gained: " + MemoryCensus.Gained(protos, prototypes, 20));
                TestContext.Out.WriteLine("MEM   components: " + MemoryCensus.Gained(comps, components, 20));
                prototypes = protos;
                components = comps;
                var held = MemoryCensus.Take(entMan, server.InstanceDependencyCollection, true).Collections;
                TestContext.Out.WriteLine("MEM   collections: " + MemoryCensus.Gained(held, collections, 45));
                collections = held;
            });
        }

        // Our own client trips a debug assert on a sprite; dummies are enough to keep a crew aboard.
        await pair.Client.WaitPost(() => pair.Client.ResolveDependency<IClientNetManager>().ClientDisconnect("server only"));
        await pair.RunTicksSync(5);
        await server.AddDummySessions(8);
        await server.WaitRunTicks(5);

        await server.WaitPost(() =>
        {
            server.CfgMan.SetCVar(CCVars.GameRoleTimers, false);
            server.CfgMan.SetCVar(PlanetCVars.PlanetNetworks, planets);
            ticker.SetGamePreset(preset);
            ticker.ToggleReadyAll(true);
        });
        await Report("lobby");
        await server.WaitPost(() => ticker.StartRound(force: true));
        await server.WaitRunTicks(30);
        await Report("0 min");

        var wall = Stopwatch.StartNew();
        for (var minute = 1; wall.Elapsed < WallLimit; minute++)
        {
            await server.WaitRunTicks(pair.SecondsToTicks(60f));
            if (minute % 3 == 0)
                await Report($"{minute} min");
        }

        await Report("end");
        await pair.CleanReturnAsync();
    }

    /// <summary>What the lobby weighs after each whole round: whatever a restart does not give back.</summary>
    [Test]
    public async Task RoundAfterRound()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { InLobby = true, Dirty = true, Map = "Icarus" });
        var server = pair.Server;
        var ticker = server.System<ServerGameTicker>();
        await pair.Client.WaitPost(() => pair.Client.ResolveDependency<IClientNetManager>().ClientDisconnect("server only"));
        await pair.RunTicksSync(5);
        await server.AddDummySessions(8);

        async Task Report(string when)
        {
            await server.WaitPost(() =>
            {
                var managed = GC.GetTotalMemory(true) / 1048576;
                TestContext.Out.WriteLine($"MEM rounds {when}: managed {managed} MB, {server.EntMan.EntityCount} entities");
            });
        }

        await server.WaitPost(() =>
        {
            server.CfgMan.SetCVar(CCVars.GameRoleTimers, false);
            server.CfgMan.SetCVar(PlanetCVars.PlanetNetworks, false);
        });
        await Report("lobby 0");
        for (var round = 1; round <= 3; round++)
        {
            await server.WaitPost(() =>
            {
                ticker.SetGamePreset("MonoADS");
                ticker.ToggleReadyAll(true);
                ticker.StartRound(force: true);
            });
            await server.WaitRunTicks(60);
            await Report($"round {round}");
            await server.WaitPost(() => ticker.RestartRound());
            await server.WaitRunTicks(30);
            await Report($"lobby {round}");
        }

        await pair.CleanReturnAsync();
    }

    /// <summary>
    /// Loads and deletes the same ships, and spawns, kills and deletes the same crowd, pass after pass. What a later
    /// pass leaves behind over an earlier one is a leak.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task Churn(bool ships)
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = false, Dirty = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var map = await pair.CreateTestMap();
        var keep = entMan.GetEntities().ToHashSet();
        MemoryCensus? last = null;

        for (var pass = 0; pass <= 4; pass++)
        {
            for (var step = 0; step < 8 && pass > 0; step++)
            {
                await server.WaitPost(() =>
                {
                    if (ships)
                    {
                        var vessel = server.ProtoMan.EnumeratePrototypes<VesselPrototype>().OrderBy(v => v.ID).Skip(step * 12).First();
                        server.System<MapLoaderSystem>().TryLoadGrid(map.MapId, vessel.ShuttlePath, out _, offset: new Vector2(500, 0));
                        return;
                    }

                    for (var i = 0; i < 25; i++)
                    {
                        var body = entMan.SpawnEntity("MobHuman", map.GridCoords);
                        server.System<MobStateSystem>().ChangeMobState(body, MobState.Dead);
                    }
                });
                await server.WaitRunTicks(30);
                if (step == 7)
                    await Report($"pass {pass} full");
                await server.WaitPost(() =>
                {
                    foreach (var uid in entMan.GetEntities().Where(uid => !keep.Contains(uid)).ToArray())
                    {
                        entMan.DeleteEntity(uid);
                    }
                });
                await server.WaitRunTicks(30);
            }

            await Report($"pass {pass} empty");
        }

        await pair.CleanReturnAsync();

        async Task Report(string when)
        {
            await server.WaitPost(() =>
            {
                var managed = GC.GetTotalMemory(true) / 1048576f;
                var census = MemoryCensus.Take(entMan, server.InstanceDependencyCollection, true);
                TestContext.Out.WriteLine($"MEM churn ships={ships} {when}: managed {managed:F1} MB, {entMan.EntityCount} entities; collections: "
                    + MemoryCensus.Gained(census.Collections, last?.Collections, when.EndsWith("empty") ? 25 : 0));
                if (when.EndsWith("empty"))
                    last = census;
            });
        }
    }

    /// <summary>The admin command prints both of its forms without an error.</summary>
    [Test]
    public async Task CommandRuns()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = false });
        await pair.CreateTestMap();
        await pair.Server.WaitPost(() =>
        {
            pair.Server.ConsoleHost.ExecuteCommand("forge_memory");
            pair.Server.ConsoleHost.ExecuteCommand("forge_memory full");
        });
        await pair.CleanReturnAsync();
    }
}
