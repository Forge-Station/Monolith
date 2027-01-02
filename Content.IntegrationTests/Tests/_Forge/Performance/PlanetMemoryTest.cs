#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Content.IntegrationTests.Tests._WG.Planets;
using Content.Server._WG.Planets;
using Content.Server._WG.Planets.Bounds;
using Content.Shared._WG.CCVar;
using Content.Shared._WG.Planets;
using Content.Shared.Damage.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests._Forge.Performance;

/// <summary>
/// Not a check: prints what a formed world weighs, whether it grows with nobody on it and what is left of it once
/// it is deleted. Run by hand.
/// </summary>
[TestFixture, Explicit]
[TestOf(typeof(WGPlanetNetworkSystem))]
public sealed class PlanetMemoryTest
{
    [TestCase("WGSurfaceAerumna", 2)]
    [TestCase("WGSurfaceMerak", 1)]
    [TestCase("WGSurfaceAsclepiu", 1)]
    public async Task Weigh(string surface, int cycles)
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Dirty = true });
        var server = pair.Server;
        var entMan = server.EntMan;

        async Task Report(string what)
        {
            await server.WaitPost(() =>
            {
                var managed = GC.GetTotalMemory(true) / 1048576;
                TestContext.Out.WriteLine($"MEM {surface} {what}: {managed} MB, {entMan.EntityCount} entities");
            });
        }

        await Report("start");
        for (var cycle = 1; cycle <= cycles; cycle++)
        {
            var census = await PlanetEntityCensusTest.FormWorld(pair, surface, settleSeconds: 5f, sites: true);
            await Report($"cycle {cycle} formed");

            for (var minute = 1; minute <= 3; minute++)
            {
                await server.WaitRunTicks(pair.SecondsToTicks(60f));
                await Report($"cycle {cycle} idle {minute} min");
            }

            await PlanetFixture.Teardown(pair, census.Layers);
            await server.WaitRunTicks(30);
            await Report($"cycle {cycle} deleted");
        }

        await pair.CleanReturnAsync();
    }

    /// <summary>
    /// Eight people walk the same round over a world again and again, leaving long enough between stops for the ground
    /// behind them to be put away. Whatever a later lap adds over an earlier one is a leak.
    /// </summary>
    [TestCase("WGSurfaceMerak", 5)]
    [TestCase("WGSurfaceCarcinoma", 5)]
    public async Task Patrol(string surface, int laps)
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Dirty = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var census = await PlanetEntityCensusTest.FormWorld(pair, surface, settleSeconds: 5f, sites: true);
        var sessions = await server.AddDummySessions(8);
        var walkers = new List<EntityUid>();
        var ground = EntityUid.Invalid;

        await server.WaitPost(() =>
        {
            server.CfgMan.SetCVar(PlanetCVars.TerrainUnloadIdle, 4f);
            server.CfgMan.SetCVar(PlanetCVars.TerrainUnloadBudget, 100f);
            server.CfgMan.SetCVar(PlanetCVars.SiteStashIdle, 4f);
            server.CfgMan.SetCVar(PlanetCVars.SiteStashBudget, 100f);
            ground = census.Layers.First(entMan.HasComponent<WGPlanetPreloadedComponent>);
            foreach (var session in sessions)
            {
                var walker = entMan.SpawnEntity("MobHuman", new EntityCoordinates(ground, Vector2.Zero));
                server.System<SharedGodmodeSystem>().EnableGodmode(walker);
                server.PlayerMan.SetAttachedEntity(session, walker);
                walkers.Add(walker);
            }
        });

        var before = new Dictionary<string, int>();
        for (var lap = 0; lap <= laps; lap++)
        {
            for (var stop = 0; stop < 6 && lap > 0; stop++)
            {
                await server.WaitPost(() =>
                {
                    for (var i = 0; i < walkers.Count; i++)
                    {
                        var at = new Angle(MathF.Tau * (stop / 6f + i) / walkers.Count).ToVec() * (60 + 12 * i);
                        server.System<SharedTransformSystem>().SetCoordinates(walkers[i], new EntityCoordinates(ground, at));
                    }
                });
                await server.WaitRunTicks(pair.SecondsToTicks(6f));
            }

            await server.WaitPost(() =>
            {
                var now = new Dictionary<string, int>();
                var query = entMan.AllEntityQueryEnumerator<MetaDataComponent>();
                while (query.MoveNext(out var meta))
                {
                    var id = meta.EntityPrototype?.ID ?? "(none)";
                    now[id] = now.GetValueOrDefault(id) + 1;
                }

                var managed = GC.GetTotalMemory(true) / 1048576;
                TestContext.Out.WriteLine($"MEM {surface} lap {lap}: {managed} MB, {entMan.EntityCount} entities; gained "
                    + string.Join(", ", now.Select(p => (p.Key, Gain: p.Value - before.GetValueOrDefault(p.Key)))
                        .Where(p => p.Gain > 0 && lap > 0).OrderByDescending(p => p.Gain).Take(15).Select(p => $"{p.Key} +{p.Gain}")));
                before = now;
            });
        }

        await PlanetFixture.Teardown(pair, census.Layers);
        await pair.CleanReturnAsync();
    }
}
