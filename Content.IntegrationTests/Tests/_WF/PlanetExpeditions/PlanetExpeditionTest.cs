#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Content.IntegrationTests.Tests._WF.Planets;
using Content.Server._Forge.PlanetExpeditions;
using Content.Server._WF.PlanetExpeditions;
using Content.Server._WF.PlanetPois;
using Content.Server._WF.Planets;
using Content.Server._WF.Planets.Hop;
using Content.Server.Salvage;
using Content.Server.Station.Systems;
using Content.Shared._FarHorizons.StarSystem;
using Content.Shared._WF.CCVar;
using Content.Shared._WF.Planets;
using Content.Shared.CCVar;
using Content.Shared.Maps;
using Content.Shared.Salvage.Expeditions;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._WF.PlanetExpeditions;

/// <summary>
/// Shared planet expeditions: claiming an offer borrows the sector's own world for that surface, arms a free site on
/// it, flies the claiming hull there (FTL jump, then the hop into orbit right above the site), and clearing the site
/// on arrival ends the mission without tearing the world down. Cancel from the console is refused.
/// </summary>
[TestFixture]
[TestOf(typeof(SalvageSystem))]
public sealed class PlanetExpeditionTest
{
    private const string MapProto = "WFExpeditionTestMap";
    private const string Surface = "WFSurfaceFervidus";

    /// <summary>Far enough from the world that the hull has to jump to it.</summary>
    private static readonly Vector2 WorldPosition = new(4000f, 0f);

    [TestPrototypes]
    private const string Prototypes = $@"
- type: gameMap
  id: {MapProto}
  minPlayers: 0
  mapName: {MapProto}
  mapPath: /Maps/Test/empty.yml
  stations:
    Station:
      mapNameTemplate: {MapProto}
      stationProto: StandardNanotrasenStation
      components:
        - type: SalvageExpeditionData
";

    [Test]
    public async Task ClaimFliesHullIntoOrbitAboveSiteAndClears()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var proto = server.ResolveDependency<IPrototypeManager>();
        var stations = server.System<StationSystem>();
        var networks = server.System<WFPlanetNetworkSystem>();
        var hops = server.System<WFPlanetHopSystem>();
        var transform = server.System<SharedTransformSystem>();

        await PlanetFixture.EnableFeature(pair);
        await server.WaitPost(() =>
        {
            server.CfgMan.SetCVar(PlanetCVars.Bounds, true);
            server.CfgMan.SetCVar(PlanetCVars.Preload, true);
            server.CfgMan.SetCVar(PlanetCVars.PreloadBudget, 1000f);
            server.CfgMan.SetCVar(PlanetCVars.PlanetExpeditions, true);
            server.CfgMan.SetCVar(PlanetCVars.ExpeditionWildChance, 0f);
            server.CfgMan.SetCVar(CCVars.NPCEnabled, false);

            // Only the expedition site: the world's settlements, hubs and relays are other modules' tests.
            server.CfgMan.SetCVar(PlanetCVars.PoiTable, "WFPoisExpeditionMission");
            server.CfgMan.SetCVar(PlanetCommsCVars.Enabled, false);
            server.CfgMan.SetCVar(Content.Shared._WF.PlanetCargoHubs.PlanetCargoHubCVars.Chance, 0f);
        });

        var sector = await pair.CreateTestMap();
        var body = EntityUid.Invalid;
        var network = EntityUid.Invalid;
        var ground = EntityUid.Invalid;
        var orbit = EntityUid.Invalid;
        var station = EntityUid.Invalid;
        var console = EntityUid.Invalid;

        await server.WaitPost(() =>
        {
            entMan.EnsureComponent<StarSystemMapComponent>(sector.MapUid);
            body = entMan.SpawnEntity(PlanetFixture.PlanetBodyProto, new MapCoordinates(WorldPosition, sector.MapId));
            PlanetFixture.ApplySurfaceTo(pair, body, Surface);
            var planet = new Entity<WFSectorPlanetComponent>(body, entMan.GetComponent<WFSectorPlanetComponent>(body));
            Assert.That(networks.TryBuildNetwork(planet, out network), Is.True, "The sector world failed to build.");
            var netComp = entMan.GetComponent<WFPlanetNetworkComponent>(network);
            ground = netComp.GroundMap;
            orbit = netComp.OrbitMap;
        });

        var hull = await PlanetFixture.BuildHull(pair, sector.MapId);
        await server.WaitPost(() =>
        {
            console = entMan.SpawnEntity("ComputerSalvageExpedition", new EntityCoordinates(hull, 4.5f, 4.5f));
            station = stations.InitializeNewStation(proto.Index<GameMapPrototype>(MapProto).Stations["Station"], new[] { hull }, MapProto);
        });

        try
        {
            // The world's sites stand once its POI network is done.
            var ready = false;
            for (var i = 0; i < 600 && !ready; i++)
            {
                await pair.RunTicksSync(10);
                await server.WaitPost(() =>
                    ready = entMan.TryGetComponent(ground, out WFPlanetPoiComponent? record) && record.NetworkReady);
            }

            Assert.That(ready, Is.True, "The world's sites never finished.");

            await server.WaitPost(() => entMan.GetComponent<SalvageExpeditionDataComponent>(station).NextOffer = TimeSpan.Zero);
            await pair.RunTicksSync(5);

            SalvageMissionParams offer = default!;
            await server.WaitPost(() =>
            {
                var data = entMan.GetComponent<SalvageExpeditionDataComponent>(station);
                Assert.That(data.Missions, Is.Not.Empty, "Shared board should list planet expeditions.");
                offer = data.Missions.Values.First(mission => mission.Difficulty != Content.Shared.Salvage.DifficultyRating.ExtraHard);
                Assert.That(offer.WfTaken, Is.False);

                // The board points this offer at the test's world.
                offer.WfSurface = Surface;
                entMan.EventBus.RaiseLocalEvent(console, new ClaimSalvageMessage { Index = offer.Index });

                var active = entMan.GetComponent<WFPlanetExpeditionComponent>(station).Active;
                Assert.That(active, Is.Not.Null, "The claim was refused.");
                Assert.That(active!.Body, Is.EqualTo(body), "The claim should borrow the sector's own world.");
                Assert.That(active.OwnsWorld, Is.False);
                Assert.That(entMan.HasComponent<ForgeExpeditionRouteComponent>(station), Is.True, "No route was plotted.");
            });

            // Jump, then hop into orbit: well under a minute and a half of game time.
            var inOrbit = false;
            for (var i = 0; i < 90 && !inOrbit; i++)
            {
                await pair.RunTicksSync(pair.SecondsToTicks(1f));
                await server.WaitPost(() =>
                    inOrbit = entMan.GetComponent<TransformComponent>(hull).MapUid == orbit && !hops.IsHopping(hull));
            }

            // The route notices the hull is parked on its next check.
            await pair.RunTicksSync(pair.SecondsToTicks(1f));

            WFPlanetPoiSite site = default!;
            List<EntityUid> objectives = new();
            await server.WaitPost(() =>
            {
                var data = entMan.GetComponent<SalvageExpeditionDataComponent>(station);
                var active = entMan.GetComponent<WFPlanetExpeditionComponent>(station).Active;
                Assert.That(active, Is.Not.Null);
                Assert.That(active!.PendingArm, Is.False, "The world's site never armed.");
                Assert.That(active.Objectives, Is.Not.Empty);
                Assert.That(data.CanFinish, Is.False, "Planet expeditions must not be cancellable.");
                Assert.That(data.Missions[offer.Index].WfTaken, Is.True);
                Assert.That(inOrbit, Is.True, "The hull was not flown into the world's orbit.");
                Assert.That(entMan.HasComponent<ForgeExpeditionRouteComponent>(station), Is.False, "The route never finished.");

                site = entMan.GetComponent<WFPlanetPoiComponent>(ground).Sites[active.SiteIndex];
                var middle = new Vector2((site.Bounds.Left + site.Bounds.Right) / 2f, (site.Bounds.Bottom + site.Bounds.Top) / 2f);
                var hullPos = transform.GetWorldPosition(hull);
                Assert.That((hullPos - middle).Length(), Is.LessThan(64f), "The hull should park in orbit above the site.");
                objectives.AddRange(active.Objectives);
            });

            // Land on the site (the descent itself is the flight tests' business).
            await server.WaitPost(() =>
            {
                var middle = new Vector2((site.Bounds.Left + site.Bounds.Right) / 2f, (site.Bounds.Bottom + site.Bounds.Top) / 2f);
                transform.SetCoordinates(hull, new EntityCoordinates(ground, middle));
            });
            await pair.RunTicksSync(pair.SecondsToTicks(1.5f));

            await server.WaitPost(() =>
            {
                Assert.That(entMan.GetComponent<WFPlanetExpeditionComponent>(station).Active!.Arrived, Is.True);
                foreach (var objective in objectives)
                    entMan.DeleteEntity(objective);
            });

            await pair.RunTicksSync(pair.SecondsToTicks(2.5f));

            await server.WaitPost(() =>
            {
                var data = entMan.GetComponent<SalvageExpeditionDataComponent>(station);
                Assert.That(entMan.GetComponent<WFPlanetExpeditionComponent>(station).Active, Is.Null);
                Assert.That(data.ActiveMission, Is.Zero);
                Assert.That(entMan.EntityExists(network), Is.True, "A borrowed world must outlive the mission.");
                Assert.That(entMan.EntityExists(body), Is.True);
            });        }
        finally
        {
            await server.WaitPost(() =>
            {
                if (entMan.EntityExists(station))
                    stations.DeleteStation(station);
                if (entMan.EntityExists(hull))
                    entMan.DeleteEntity(hull);
                if (entMan.EntityExists(network))
                    networks.DeleteNetwork(network);
                if (entMan.EntityExists(sector.MapUid))
                    entMan.DeleteEntity(sector.MapUid);
            });
        }

        await pair.CleanReturnAsync();
    }
}
