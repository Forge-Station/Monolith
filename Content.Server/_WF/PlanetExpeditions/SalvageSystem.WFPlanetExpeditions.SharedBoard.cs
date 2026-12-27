using System.Linq;
using System.Numerics;
using Content.Server._WF.PlanetExpeditions;
using Content.Server._WF.PlanetPois;
using Content.Server._WF.Planets;
using Content.Server.Shuttles.Components;
using Content.Shared._FarHorizons.StarSystem;
using Content.Shared._FarHorizons.StarSystem.Helpers;
using Content.Shared._NF.CCVar;
using Content.Shared._WF.CCVar;
using Content.Shared._WF.PlanetExpeditions;
using Content.Shared._WF.Planets;
using Content.Shared.GameTicking;
using Content.Shared.Popups;
using Content.Shared.Salvage;
using Content.Shared.Salvage.Expeditions;
using Content.Shared.Station.Components;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Prototypes;

namespace Content.Server.Salvage;

public sealed partial class SalvageSystem
{
    [Dependency] private WFPlanetNetworkSystem _wfNetworks = default!;
    [Dependency] private WFPlanetRegistrySystem _wfRegistry = default!;

    /// <summary>Shared expedition offers for every console this round.</summary>
    private readonly Dictionary<ushort, SalvageMissionParams> _wfBoard = new();

    private TimeSpan _wfBoardNextOffer;
    private ushort _wfBoardNextIndex = 1;
    private int _wfBoardSpawnCount;

    private static readonly string[] WfSurfacesByDifficulty =
    [
        "WFSurfaceFervidus", // Minimal / Minor fallback
        "WFSurfaceFervidus", // Minor
        "WFSurfaceAsclepiu", // Moderate
        "WFSurfaceMerak", // Hazardous
        "WFSurfaceThrascias", // Extreme
        "WFSurfaceCarcinoma", // ExtraHard
    ];

    private void WfInitializeSharedBoard()
    {
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ => WfClearSharedBoard());
    }

    private void WfClearSharedBoard()
    {
        _wfBoard.Clear();
        _wfBoardNextOffer = TimeSpan.Zero;
        _wfBoardNextIndex = 1;
        _wfBoardSpawnCount = 0;
        ForgeClearLingeringWorlds(); // Forge-Change
    }

    /// <summary>
    /// Keeps a shared planet-expedition board filled. True while planet expeditions + networks are on, so stations
    /// never fall back to FTL map missions.
    /// </summary>
    private bool WfTryOfferPlanetMissions(EntityUid station, SalvageExpeditionDataComponent data)
    {
        if (!_cfgManager.GetCVar(PlanetCVars.PlanetExpeditions))
            return false;

        if (!_cfgManager.GetCVar(PlanetCVars.PlanetNetworks))
            return false;

        WfEnsureSharedBoard();
        WfMirrorSharedBoard(station, data);
        return true;
    }

    private void WfEnsureSharedBoard()
    {
        var free = _wfBoard.Values.Count(mission => !mission.WfTaken);
        if (free > 0 && _wfBoard.Count > 0)
            return;

        if (_timing.CurTime < _wfBoardNextOffer && _wfBoard.Count > 0)
            return;

        // Drop finished / unused slots; keep taken ones until their mission ends.
        foreach (var index in _wfBoard.Keys.ToList())
        {
            if (!_wfBoard[index].WfTaken)
                _wfBoard.Remove(index);
        }

        var configs = Enum.GetValues<SalvageMissionType>().ToList();
        configs.Remove(SalvageMissionType.Mining);
        if (configs.Count == 0)
            return;

        var difficulties = _missionDifficulties.ToList();
        _random.Shuffle(difficulties);
        while (difficulties.Count < MissionLimit)
            difficulties.Add(_missionDifficulties[_random.Next(_missionDifficulties.Count)]);
        difficulties.Sort();

        for (var i = 0; i < MissionLimit; i++)
        {
            var rating = difficulties[i];
            var surface = WfSurfaceFor(rating);
            var index = _wfBoardNextIndex++;
            _wfBoard[index] = new SalvageMissionParams
            {
                Index = index,
                MissionType = configs[_random.Next(configs.Count)],
                Seed = _random.Next(),
                Difficulty = rating,
                WfSurface = surface,
                WfWorld = WfWorldName(surface),
                WfSite = "wf-poi-expedition-site",
            };
        }

        if (!_wfBoard.Values.Any(mission => mission.Difficulty == DifficultyRating.ExtraHard && !mission.WfTaken))
        {
            const string carcinoma = "WFSurfaceCarcinoma";
            var index = _wfBoardNextIndex++;
            _wfBoard[index] = new SalvageMissionParams
            {
                Index = index,
                MissionType = configs[_random.Next(configs.Count)],
                Seed = _random.Next(),
                Difficulty = DifficultyRating.ExtraHard,
                WfSurface = carcinoma,
                WfWorld = WfWorldName(carcinoma),
                WfSite = "wf-poi-expedition-site",
            };
        }

        _wfBoardNextOffer = _timing.CurTime + TimeSpan.FromSeconds(_cooldown);
    }

    private void WfMirrorSharedBoard(EntityUid station, SalvageExpeditionDataComponent data)
    {
        data.Missions.Clear();
        foreach (var (index, mission) in _wfBoard)
            data.Missions[index] = mission;

        // Forge-Change-Start: a board that still has free offers keeps its old time; a past NextOffer would rebuild
        // every console every tick
        data.NextOffer = _wfBoardNextOffer > _timing.CurTime
            ? _wfBoardNextOffer
            : _timing.CurTime + TimeSpan.FromSeconds(_cooldown);
        // Forge-Change-End
        EnsureComp<WFPlanetExpeditionComponent>(station).Offers.Clear();
    }

    private void WfUpdateAllExpeditionConsoles()
    {
        var query = EntityQueryEnumerator<SalvageExpeditionDataComponent>();
        while (query.MoveNext(out var station, out var data))
        {
            if (!data.Claimed)
                WfMirrorSharedBoard(station, data);
            else if (_wfBoard.TryGetValue(data.ActiveMission, out var active))
                data.Missions[data.ActiveMission] = active;

            UpdateConsoles(station, data);
        }
    }

    /// <summary>
    /// Claims a shared offer: spawns that planet on the sector map, locks the slot for everyone, and arms the site
    /// once its POI network is ready. Cannot be cancelled from the console.
    /// </summary>
    private bool WfTryClaimPlanetMission(
        EntityUid console,
        SalvageExpeditionConsoleComponent component,
        EntityUid station,
        SalvageExpeditionDataComponent data,
        SalvageMissionParams missionParams)
    {
        if (!_cfgManager.GetCVar(PlanetCVars.PlanetExpeditions)
            || !_cfgManager.GetCVar(PlanetCVars.PlanetNetworks))
            return false;

        if (!_wfBoard.TryGetValue(missionParams.Index, out var offer))
            return false;

        if (data.Claimed)
        {
            PlayDenySound(console, component);
            _popupSystem.PopupEntity(Loc.GetString("wf-expedition-already-busy"), console, PopupType.MediumCaution);
            return true;
        }

        if (offer.WfTaken)
        {
            PlayDenySound(console, component);
            _popupSystem.PopupEntity(Loc.GetString("wf-expedition-site-taken"), console, PopupType.MediumCaution);
            WfMirrorSharedBoard(station, data);
            UpdateConsoles(station, data);
            return true;
        }

        if (offer.WfSurface is not { } surfaceId
            || !_prototypeManager.TryIndex<WFPlanetSurfacePrototype>(surfaceId, out var surface))
        {
            PlayDenySound(console, component);
            _popupSystem.PopupEntity(Loc.GetString("wf-expedition-claim-requires-site"), console, PopupType.MediumCaution);
            return true;
        }

        // Forge-Change-Start: fly to the sector's own world for this surface (visible on the sector map and the radar,
        // with its sites already standing). A fresh body is only spawned when the sector has no such world.
        EntityUid body;
        EntityUid network;
        var ownsWorld = false;
        string worldName;

        if (WfTryFindSectorWorld(station, surfaceId, out var existing))
        {
            body = existing.Owner;
            worldName = Name(body);

            if (existing.Comp.Network is { } builtNet
                && TryGetEntity(builtNet, out var built)
                && TryComp<WFPlanetNetworkComponent>(built, out var builtComp)
                && !TerminatingOrDeleted(builtComp.GroundMap))
            {
                network = built.Value;
            }
            else
            {
                // If the world's ground map was deleted while its network remained, clean up the broken network first.
                if (existing.Comp.Network is { } brokenNet && TryGetEntity(brokenNet, out var broken) && !TerminatingOrDeleted(broken))
                    _wfNetworks.DeleteNetwork(broken.Value);

                if (!_wfNetworks.TryBuildNetwork(existing, out network))
                {
                    PlayDenySound(console, component);
                    _popupSystem.PopupEntity(Loc.GetString("wf-expedition-planet-failed"), console, PopupType.MediumCaution);
                    return true;
                }
            }
        }
        else
        {
            if (!WfTryGetSectorMap(station, out var sectorMap))
            {
                PlayDenySound(console, component);
                _popupSystem.PopupEntity(Loc.GetString("wf-expedition-no-sector-map"), console, PopupType.MediumCaution);
                return true;
            }

            // If this sector already has a configured star system and the target planet is missing (e.g. deleted by an admin),
            // do not spawn fresh planets on every claim.
            if (TryComp<StarSystemMapComponent>(sectorMap, out var starSystem) && starSystem.System != null)
            {
                PlayDenySound(console, component);
                _popupSystem.PopupEntity(Loc.GetString("wf-expedition-planet-failed"), console, PopupType.MediumCaution);
                return true;
            }

            var position = WfNextPlanetPosition();
            body = Spawn(Planet.PLANET_ENTITY, new EntityCoordinates(sectorMap, position));
            worldName = offer.WfWorld ?? WfWorldName(surfaceId);
            _metaData.SetEntityName(body, worldName);
            var sector = _wfRegistry.ApplySurface(body, surface);

            if (!_wfNetworks.TryBuildNetwork(sector, out network))
            {
                QueueDel(body);
                PlayDenySound(console, component);
                _popupSystem.PopupEntity(Loc.GetString("wf-expedition-planet-failed"), console, PopupType.MediumCaution);
                return true;
            }

            ownsWorld = true;
            EnsureComp<FTLBeaconComponent>(body);
        }

        var ground = Comp<WFPlanetNetworkComponent>(network).GroundMap;
        if (ownsWorld)
            EnsureComp<WFExpeditionPlanetComponent>(ground);
        // Forge-Change-End

        offer.WfTaken = true;
        _wfBoard[offer.Index] = offer;

        var mission = GetMission(offer.MissionType, offer.Difficulty, offer.Seed);
        WfLengthen(mission, offer); // Forge-Change
        var active = new WFPlanetExpeditionActive
        {
            Ground = ground,
            SiteIndex = -1,
            Params = offer,
            Mission = mission,
            Scale = offer.Difficulty == DifficultyRating.ExtraHard ? 1.5f : 1f,
            ArriveBy = _timing.CurTime + WfTravelTime + TimeSpan.FromMinutes(10),
            PendingArm = true,
            Body = body,
            Network = network,
            OwnsWorld = ownsWorld, // Forge-Change
        };

        var comp = EnsureComp<WFPlanetExpeditionComponent>(station);
        comp.Active = active;
        data.ActiveMission = offer.Index;
        data.CanFinish = false; // no cancel / abandon
        data.NextOffer = active.ArriveBy + mission.Duration + TimeSpan.FromSeconds(1);
        data.Missions[offer.Index] = offer;

        // Forge-Change: a borrowed sector world is already standing, so there is nothing to generate.
        WfAnnounce(station, active, Loc.GetString(ownsWorld ? "wf-expedition-generating" : "forge-expedition-route-claimed",
            ("world", worldName), ("travel", (int) WfTravelTime.TotalMinutes)));
        ForgePlotExpeditionRoute(station, console, active); // Forge-Change: the claiming hull is flown to the world
        WfUpdateAllExpeditionConsoles();
        return true;
    }

    // Forge-Change-Start
    /// <summary>
    /// The sector's own world with this surface, preferring one on the station's map. Worlds spawned for an earlier
    /// claim, running or finished but not yet deleted, are skipped, so their teardown never takes a crew's mission
    /// with it.
    /// </summary>
    private bool WfTryFindSectorWorld(EntityUid station, string surfaceId, out Entity<WFSectorPlanetComponent> world)
    {
        EntityUid? stationMap = null;
        if (TryComp<StationDataComponent>(station, out var stationData))
        {
            foreach (var grid in stationData.Grids)
            {
                if (Transform(grid).MapUid is { } map)
                {
                    stationMap = map;
                    break;
                }
            }
        }

        world = default;
        var found = false;
        var query = EntityQueryEnumerator<WFSectorPlanetComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var sector, out var xform))
        {
            if (sector.Surface != surfaceId || HasComp<FTLBeaconComponent>(uid) && WfSpawnedForClaim(uid))
                continue;

            if (!found || xform.MapUid == stationMap)
            {
                world = (uid, sector);
                found = true;
                if (xform.MapUid == stationMap)
                    return true;
            }
        }

        return found;
    }

    private bool WfSpawnedForClaim(EntityUid body)
    {
        var query = EntityQueryEnumerator<WFPlanetExpeditionComponent>();
        while (query.MoveNext(out var comp))
        {
            if (comp.Active is { OwnsWorld: true } active && active.Body == body)
                return true;
        }

        return ForgeWorldDoomed(body);
    }
    // Forge-Change-End

    private bool WfTryFinishPlanetMission(EntityUid station, SalvageExpeditionDataComponent data)
    {
        if (!TryComp<WFPlanetExpeditionComponent>(station, out var comp) || comp.Active == null)
            return false;

        // Claimed planet expeditions cannot be cancelled from the console.
        var query = EntityQueryEnumerator<SalvageExpeditionConsoleComponent, TransformComponent>();
        while (query.MoveNext(out var console, out var consoleComp, out var xform))
        {
            if (_station.GetOwningStation(console, xform) != station)
                continue;

            PlayDenySound(console, consoleComp);
            _popupSystem.PopupEntity(Loc.GetString("wf-expedition-cannot-cancel"), console, PopupType.MediumCaution);
            break;
        }

        return true;
    }

    /// <summary>Arms a pending on-demand expedition once its world POIs are ready.</summary>
    private void WfTryArmPending(EntityUid station, SalvageExpeditionDataComponent data, WFPlanetExpeditionComponent comp, WFPlanetExpeditionActive active)
    {
        if (!active.PendingArm)
            return;

        if (!TryComp<WFPlanetPoiComponent>(active.Ground, out var record) || !record.NetworkReady)
            return;

        // Forge-Change-Start: a shared world has many sites; take a random free one, and if one has no room for the
        // mission, try the next before giving up.
        var candidates = new List<int>();
        for (var i = 0; i < record.Sites.Count; i++)
        {
            var candidate = record.Sites[i];
            if (candidate.Expeditions && !candidate.Cleared && !candidate.Wild && candidate.ExpeditionClaim == null)
                candidates.Add(i);
        }

        _random.Shuffle(candidates);

        var siteIndex = -1;
        var hostiles = active.Hostiles;
        var objectives = new List<EntityUid>();
        var mission = active.Mission;
        foreach (var candidate in candidates)
        {
            objectives = WfTryArm(active.Ground, record.Sites[candidate], active.Params, hostiles, active.Scale, out mission);
            if (objectives.Count > 0)
            {
                siteIndex = candidate;
                break;
            }
        }

        if (siteIndex < 0)
        {
            WfEnd(station, data, comp, false, Loc.GetString("wf-expedition-site-unusable"));
            return;
        }

        var site = record.Sites[siteIndex];
        // Forge-Change-End

        site.ExpeditionClaim = station;
        active.SiteIndex = siteIndex;
        active.Mission = mission;
        active.Objectives = objectives;
        active.PendingArm = false;
        active.ArriveBy = _timing.CurTime + WfTravelTime;
        active.Params.WfExtraMinutes = WfBasementMinutes(site);
        active.Params.WfSite = site.Name;
        active.Params.WfWorld = Name(active.Body);
        _wfBoard[active.Params.Index] = active.Params;
        data.Missions[active.Params.Index] = active.Params;

        if (TryComp<WFPoiSignalComponent>(site.Signal, out var signal) && !signal.Revealed)
            _wfPois.Reveal((site.Signal, signal), null);

        WfAnnounce(station, active, Loc.GetString("wf-expedition-claimed",
            ("site", Loc.GetString(site.Name)),
            ("world", Name(active.Body)),
            ("minutes", (int) mission.Duration.TotalMinutes),
            ("travel", (int) WfTravelTime.TotalMinutes)));
        WfUpdateAllExpeditionConsoles();
    }

    private static string WfSurfaceFor(DifficultyRating rating)
    {
        var index = Math.Clamp((int) rating, 0, WfSurfacesByDifficulty.Length - 1);
        return WfSurfacesByDifficulty[index];
    }

    private string WfWorldName(string surfaceId)
    {
        if (_prototypeManager.TryIndex<WFPlanetSurfacePrototype>(surfaceId, out var surface)
            && _prototypeManager.TryIndex(surface.PlanetType, out var type))
            return type.Name;

        return surfaceId;
    }

    private Vector2 WfNextPlanetPosition()
    {
        var i = _wfBoardSpawnCount++;
        var angle = i * 1.2566f;
        var distance = 16000f + i * 2500f;
        return new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * distance;
    }

    private bool WfTryGetSectorMap(EntityUid station, out EntityUid map)
    {
        var stars = EntityQueryEnumerator<StarSystemMapComponent, MapComponent>();
        while (stars.MoveNext(out map, out _, out _))
            return true;

        if (TryComp<StationDataComponent>(station, out var stationData))
        {
            foreach (var grid in stationData.Grids)
            {
                if (Transform(grid).MapUid is { } stationMap)
                {
                    EnsureComp<StarSystemMapComponent>(stationMap);
                    map = stationMap;
                    return true;
                }
            }
        }

        map = default;
        return false;
    }
}
