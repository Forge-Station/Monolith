using System.Linq;
using System.Numerics;
using Content.Server._WG.PlanetExpeditions;
using Content.Server._WG.PlanetPois;
using Content.Server._WG.Planets;
using Content.Server.Shuttles.Components;
using Content.Shared._FarHorizons.StarSystem;
using Content.Shared._FarHorizons.StarSystem.Helpers;
using Content.Shared._NF.CCVar;
using Content.Shared._WG.CCVar;
using Content.Shared._WG.PlanetExpeditions;
using Content.Shared._WG.Planets;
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
    [Dependency] private WGPlanetNetworkSystem _wgNetworks = default!;
    [Dependency] private WGPlanetRegistrySystem _wgRegistry = default!;

    /// <summary>Shared expedition offers for every console this round.</summary>
    private readonly Dictionary<ushort, SalvageMissionParams> _wgBoard = new();

    private TimeSpan _wgBoardNextOffer;
    private ushort _wgBoardNextIndex = 1;
    private int _wgBoardSpawnCount;

    private static readonly string[] WgSurfacesByDifficulty =
    [
        "WGSurfaceFervidus", // Minimal / Minor fallback
        "WGSurfaceFervidus", // Minor
        "WGSurfaceAsclepiu", // Moderate
        "WGSurfaceMerak", // Hazardous
        "WGSurfaceThrascias", // Extreme
        "WGSurfaceCarcinoma", // ExtraHard
    ];

    private void WgInitializeSharedBoard()
    {
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ => WgClearSharedBoard());
    }

    private void WgClearSharedBoard()
    {
        _wgBoard.Clear();
        _wgBoardNextOffer = TimeSpan.Zero;
        _wgBoardNextIndex = 1;
        _wgBoardSpawnCount = 0;
        ForgeClearLingeringWorlds(); // Forge-Change
    }

    /// <summary>
    /// Keeps a shared planet-expedition board filled. True while planet expeditions + networks are on, so stations
    /// never fall back to FTL map missions.
    /// </summary>
    private bool WgTryOfferPlanetMissions(EntityUid station, SalvageExpeditionDataComponent data)
    {
        if (!_cfgManager.GetCVar(PlanetCVars.PlanetExpeditions))
            return false;

        if (!_cfgManager.GetCVar(PlanetCVars.PlanetNetworks))
            return false;

        WgEnsureSharedBoard();
        WgMirrorSharedBoard(station, data);
        return true;
    }

    private void WgEnsureSharedBoard()
    {
        var free = _wgBoard.Values.Count(mission => !mission.WgTaken);
        if (free > 0 && _wgBoard.Count > 0)
            return;

        if (_timing.CurTime < _wgBoardNextOffer && _wgBoard.Count > 0)
            return;

        // Drop finished / unused slots; keep taken ones until their mission ends.
        foreach (var index in _wgBoard.Keys.ToList())
        {
            if (!_wgBoard[index].WgTaken)
                _wgBoard.Remove(index);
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
            var surface = WgSurfaceFor(rating);
            var index = _wgBoardNextIndex++;
            _wgBoard[index] = new SalvageMissionParams
            {
                Index = index,
                MissionType = configs[_random.Next(configs.Count)],
                Seed = _random.Next(),
                Difficulty = rating,
                WgSurface = surface,
                WgWorld = WgWorldName(surface),
                WgSite = "wg-poi-expedition-site",
            };
        }

        if (!_wgBoard.Values.Any(mission => mission.Difficulty == DifficultyRating.ExtraHard && !mission.WgTaken))
        {
            const string carcinoma = "WGSurfaceCarcinoma";
            var index = _wgBoardNextIndex++;
            _wgBoard[index] = new SalvageMissionParams
            {
                Index = index,
                MissionType = configs[_random.Next(configs.Count)],
                Seed = _random.Next(),
                Difficulty = DifficultyRating.ExtraHard,
                WgSurface = carcinoma,
                WgWorld = WgWorldName(carcinoma),
                WgSite = "wg-poi-expedition-site",
            };
        }

        _wgBoardNextOffer = _timing.CurTime + TimeSpan.FromSeconds(_cooldown);
    }

    private void WgMirrorSharedBoard(EntityUid station, SalvageExpeditionDataComponent data)
    {
        data.Missions.Clear();
        foreach (var (index, mission) in _wgBoard)
            data.Missions[index] = mission;

        // Forge-Change-Start: a board that still has free offers keeps its old time; a past NextOffer would rebuild
        // every console every tick
        data.NextOffer = _wgBoardNextOffer > _timing.CurTime
            ? _wgBoardNextOffer
            : _timing.CurTime + TimeSpan.FromSeconds(_cooldown);
        // Forge-Change-End
        EnsureComp<WGPlanetExpeditionComponent>(station).Offers.Clear();
    }

    private void WgUpdateAllExpeditionConsoles()
    {
        var query = EntityQueryEnumerator<SalvageExpeditionDataComponent>();
        while (query.MoveNext(out var station, out var data))
        {
            if (!data.Claimed)
                WgMirrorSharedBoard(station, data);
            else if (_wgBoard.TryGetValue(data.ActiveMission, out var active))
                data.Missions[data.ActiveMission] = active;

            UpdateConsoles(station, data);
        }
    }

    /// <summary>
    /// Claims a shared offer: spawns that planet on the sector map, locks the slot for everyone, and arms the site
    /// once its POI network is ready. Cannot be cancelled from the console.
    /// </summary>
    private bool WgTryClaimPlanetMission(
        EntityUid console,
        SalvageExpeditionConsoleComponent component,
        EntityUid station,
        SalvageExpeditionDataComponent data,
        SalvageMissionParams missionParams)
    {
        if (!_cfgManager.GetCVar(PlanetCVars.PlanetExpeditions)
            || !_cfgManager.GetCVar(PlanetCVars.PlanetNetworks))
            return false;

        if (!_wgBoard.TryGetValue(missionParams.Index, out var offer))
            return false;

        if (data.Claimed)
        {
            PlayDenySound(console, component);
            _popupSystem.PopupEntity(Loc.GetString("wg-expedition-already-busy"), console, PopupType.MediumCaution);
            return true;
        }

        if (offer.WgTaken)
        {
            PlayDenySound(console, component);
            _popupSystem.PopupEntity(Loc.GetString("wg-expedition-site-taken"), console, PopupType.MediumCaution);
            WgMirrorSharedBoard(station, data);
            UpdateConsoles(station, data);
            return true;
        }

        if (offer.WgSurface is not { } surfaceId
            || !_prototypeManager.TryIndex<WGPlanetSurfacePrototype>(surfaceId, out var surface))
        {
            PlayDenySound(console, component);
            _popupSystem.PopupEntity(Loc.GetString("wg-expedition-claim-requires-site"), console, PopupType.MediumCaution);
            return true;
        }

        // Forge-Change-Start: fly to the sector's own world for this surface (visible on the sector map and the radar,
        // with its sites already standing). A fresh body is only spawned when the sector has no such world.
        EntityUid body;
        EntityUid network;
        var ownsWorld = false;
        string worldName;

        if (WgTryFindSectorWorld(station, surfaceId, out var existing))
        {
            body = existing.Owner;
            worldName = Name(body);

            if (existing.Comp.Network is { } builtNet
                && TryGetEntity(builtNet, out var built)
                && TryComp<WGPlanetNetworkComponent>(built, out var builtComp)
                && !TerminatingOrDeleted(builtComp.GroundMap))
            {
                network = built.Value;
            }
            else
            {
                // If the world's ground map was deleted while its network remained, clean up the broken network first.
                if (existing.Comp.Network is { } brokenNet && TryGetEntity(brokenNet, out var broken) && !TerminatingOrDeleted(broken))
                    _wgNetworks.DeleteNetwork(broken.Value);

                if (!_wgNetworks.TryBuildNetwork(existing, out network))
                {
                    PlayDenySound(console, component);
                    _popupSystem.PopupEntity(Loc.GetString("wg-expedition-planet-failed"), console, PopupType.MediumCaution);
                    return true;
                }
            }
        }
        else
        {
            if (!WgTryGetSectorMap(station, out var sectorMap))
            {
                PlayDenySound(console, component);
                _popupSystem.PopupEntity(Loc.GetString("wg-expedition-no-sector-map"), console, PopupType.MediumCaution);
                return true;
            }

            // If this sector already has a configured star system and the target planet is missing (e.g. deleted by an admin),
            // do not spawn fresh planets on every claim.
            if (TryComp<StarSystemMapComponent>(sectorMap, out var starSystem) && starSystem.System != null)
            {
                PlayDenySound(console, component);
                _popupSystem.PopupEntity(Loc.GetString("wg-expedition-planet-failed"), console, PopupType.MediumCaution);
                return true;
            }

            var position = WgNextPlanetPosition();
            body = Spawn(Planet.PLANET_ENTITY, new EntityCoordinates(sectorMap, position));
            worldName = offer.WgWorld ?? WgWorldName(surfaceId);
            _metaData.SetEntityName(body, worldName);
            var sector = _wgRegistry.ApplySurface(body, surface);

            if (!_wgNetworks.TryBuildNetwork(sector, out network))
            {
                QueueDel(body);
                PlayDenySound(console, component);
                _popupSystem.PopupEntity(Loc.GetString("wg-expedition-planet-failed"), console, PopupType.MediumCaution);
                return true;
            }

            ownsWorld = true;
            EnsureComp<FTLBeaconComponent>(body);
        }

        var ground = Comp<WGPlanetNetworkComponent>(network).GroundMap;
        if (ownsWorld)
            EnsureComp<WGExpeditionPlanetComponent>(ground);
        // Forge-Change-End

        offer.WgTaken = true;
        _wgBoard[offer.Index] = offer;

        var mission = GetMission(offer.MissionType, offer.Difficulty, offer.Seed);
        WgLengthen(mission, offer); // Forge-Change
        var active = new WGPlanetExpeditionActive
        {
            Ground = ground,
            SiteIndex = -1,
            Params = offer,
            Mission = mission,
            Scale = offer.Difficulty == DifficultyRating.ExtraHard ? 1.5f : 1f,
            ArriveBy = _timing.CurTime + WgTravelTime + TimeSpan.FromMinutes(10),
            PendingArm = true,
            Body = body,
            Network = network,
            OwnsWorld = ownsWorld, // Forge-Change
        };

        var comp = EnsureComp<WGPlanetExpeditionComponent>(station);
        comp.Active = active;
        data.ActiveMission = offer.Index;
        data.CanFinish = false; // no cancel / abandon
        data.NextOffer = active.ArriveBy + mission.Duration + TimeSpan.FromSeconds(1);
        data.Missions[offer.Index] = offer;

        // Forge-Change: a borrowed sector world is already standing, so there is nothing to generate.
        WgAnnounce(station, active, Loc.GetString(ownsWorld ? "wg-expedition-generating" : "forge-expedition-route-claimed",
            ("world", worldName), ("travel", (int) WgTravelTime.TotalMinutes)));
        ForgePlotExpeditionRoute(station, console, active); // Forge-Change: the claiming hull is flown to the world
        WgUpdateAllExpeditionConsoles();
        return true;
    }

    // Forge-Change-Start
    /// <summary>
    /// The sector's own world with this surface, preferring one on the station's map. Worlds spawned for an earlier
    /// claim, running or finished but not yet deleted, are skipped, so their teardown never takes a crew's mission
    /// with it.
    /// </summary>
    private bool WgTryFindSectorWorld(EntityUid station, string surfaceId, out Entity<WGSectorPlanetComponent> world)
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
        var query = EntityQueryEnumerator<WGSectorPlanetComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var sector, out var xform))
        {
            if (sector.Surface != surfaceId || HasComp<FTLBeaconComponent>(uid) && WgSpawnedForClaim(uid))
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

    private bool WgSpawnedForClaim(EntityUid body)
    {
        var query = EntityQueryEnumerator<WGPlanetExpeditionComponent>();
        while (query.MoveNext(out var comp))
        {
            if (comp.Active is { OwnsWorld: true } active && active.Body == body)
                return true;
        }

        return ForgeWorldDoomed(body);
    }
    // Forge-Change-End

    private bool WgTryFinishPlanetMission(EntityUid station, SalvageExpeditionDataComponent data)
    {
        if (!TryComp<WGPlanetExpeditionComponent>(station, out var comp) || comp.Active == null)
            return false;

        // Claimed planet expeditions cannot be cancelled from the console.
        var query = EntityQueryEnumerator<SalvageExpeditionConsoleComponent, TransformComponent>();
        while (query.MoveNext(out var console, out var consoleComp, out var xform))
        {
            if (_station.GetOwningStation(console, xform) != station)
                continue;

            PlayDenySound(console, consoleComp);
            _popupSystem.PopupEntity(Loc.GetString("wg-expedition-cannot-cancel"), console, PopupType.MediumCaution);
            break;
        }

        return true;
    }

    /// <summary>Arms a pending on-demand expedition once its world POIs are ready.</summary>
    private void WgTryArmPending(EntityUid station, SalvageExpeditionDataComponent data, WGPlanetExpeditionComponent comp, WGPlanetExpeditionActive active)
    {
        if (!active.PendingArm)
            return;

        if (!TryComp<WGPlanetPoiComponent>(active.Ground, out var record) || !record.NetworkReady)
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
            objectives = WgTryArm(active.Ground, record.Sites[candidate], active.Params, hostiles, active.Scale, out mission);
            if (objectives.Count > 0)
            {
                siteIndex = candidate;
                break;
            }
        }

        if (siteIndex < 0)
        {
            WgEnd(station, data, comp, false, Loc.GetString("wg-expedition-site-unusable"));
            return;
        }

        var site = record.Sites[siteIndex];
        // Forge-Change-End

        site.ExpeditionClaim = station;
        active.SiteIndex = siteIndex;
        active.Mission = mission;
        active.Objectives = objectives;
        active.PendingArm = false;
        active.ArriveBy = _timing.CurTime + WgTravelTime;
        active.Params.WgExtraMinutes = WgBasementMinutes(site);
        active.Params.WgSite = site.Name;
        active.Params.WgWorld = Name(active.Body);
        _wgBoard[active.Params.Index] = active.Params;
        data.Missions[active.Params.Index] = active.Params;

        if (TryComp<WGPoiSignalComponent>(site.Signal, out var signal) && !signal.Revealed)
            _wgPois.Reveal((site.Signal, signal), null);

        WgAnnounce(station, active, Loc.GetString("wg-expedition-claimed",
            ("site", Loc.GetString(site.Name)),
            ("world", Name(active.Body)),
            ("minutes", (int) mission.Duration.TotalMinutes),
            ("travel", (int) WgTravelTime.TotalMinutes)));
        WgUpdateAllExpeditionConsoles();
    }

    private static string WgSurfaceFor(DifficultyRating rating)
    {
        var index = Math.Clamp((int) rating, 0, WgSurfacesByDifficulty.Length - 1);
        return WgSurfacesByDifficulty[index];
    }

    private string WgWorldName(string surfaceId)
    {
        if (_prototypeManager.TryIndex<WGPlanetSurfacePrototype>(surfaceId, out var surface)
            && _prototypeManager.TryIndex(surface.PlanetType, out var type))
            return type.Name;

        return surfaceId;
    }

    private Vector2 WgNextPlanetPosition()
    {
        var i = _wgBoardSpawnCount++;
        var angle = i * 1.2566f;
        var distance = 16000f + i * 2500f;
        return new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * distance;
    }

    private bool WgTryGetSectorMap(EntityUid station, out EntityUid map)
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
