using System.Linq;
using System.Numerics;
using Content.Server._Forge.PlanetExpeditions; // Forge-Change
using Content.Shared._Forge.PlanetExpeditions; // Forge-Change
using Content.Server._WF.PlanetExpeditions;
using Content.Server._WF.PlanetPois;
using Content.Shared._WF.Planets;
//using Content.Shared._WF.Vehicles.Base;
using Content.Shared.Mobs.Components;
using Robust.Server.Player;
using Content.Server.Ghost.Roles.Components;
using Content.Server.Salvage.Expeditions;
using Content.Server.Salvage.Expeditions.Structure;
using Content.Shared._NF.CCVar;
using Content.Shared._WF.CCVar;
using Content.Shared.Chat;
using Content.Shared.Light.Components;
using Content.Shared.Light.EntitySystems;
using Content.Shared.Physics;
using Content.Shared.Popups;
using Content.Shared.Salvage;
using Content.Shared.Salvage.Expeditions;
using Content.Server.Station.Systems;
using Content.Server._WF.Planets;
using Content.Shared._WF.RoundSetup;
using Content.Shared.Station.Components;
using Content.Shared.Storage;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Map.Components;
using Robust.Shared.Player;
using Robust.Shared.Random;

namespace Content.Server.Salvage;

/// <summary>
/// Expeditions on the sector's worlds: the console offers sites already standing on the planets instead of generating
/// a map, a claim arms the site with the mission's objectives and hostiles, and the crew flies there themselves.
/// </summary>
public sealed partial class SalvageSystem
{
    [Dependency] private WFPlanetPoiSystem _wfPois = default!;
    [Dependency] private SharedRoofSystem _wfRoof = default!;
    [Dependency] private IPlayerManager _wfPlayers = default!;
    [Dependency] private ServerStationJobsSystem _wfStationJobs = default!;

    private static readonly TimeSpan WfCheckInterval = TimeSpan.FromSeconds(1);

    /// <summary>How long a crew has to reach its site after claiming it, before the mission fails.</summary>
    private static readonly TimeSpan WfTravelTime = TimeSpan.FromMinutes(30);

    /// <summary>How far outside a site's bounds counts as having reached it.</summary>
    private const int WfArrivalMargin = 24;

    /// <summary>How far from the site's middle a crew on the ground hears the mission's announcements.</summary>
    private const float WfAnnounceRange = 96f;

    private TimeSpan _wfNextCheck;

    /// <summary>Worlds already considered for this round's uncontracted expedition.</summary>
    private readonly HashSet<EntityUid> _wfWildRolled = new();

    /// <summary>The uncontracted expedition standing on a world, if this round rolled one.</summary>
    private WFPlanetExpeditionActive? _wfWild;

    private void WfInitializePlanetExpeditions()
    {
        SubscribeLocalEvent<WFPlanetExpeditionComponent, ComponentShutdown>(WfOnExpeditionShutdown);
        WfInitializeSharedBoard();
    }

    /// <summary>
    /// Arms the site, and if the first mission type finds no floor for an objective, tries the other one.
    /// Hostiles from a failed attempt are removed.
    /// </summary>
    private List<EntityUid> WfTryArm(EntityUid ground, WFPlanetPoiSite site, SalvageMissionParams missionParams, List<EntityUid> hostiles, float scale, out SalvageMission mission)
    {
        mission = GetMission(missionParams.MissionType, missionParams.Difficulty, missionParams.Seed);
        WfLengthen(mission, missionParams);
        var objectives = WfArmSite(ground, site, mission, missionParams, hostiles, scale);
        if (objectives.Count > 0)
        {
            WfArmBasement(ground, site, mission, missionParams, hostiles, objectives, scale);
            return objectives;
        }

        foreach (var hostile in hostiles)
            QueueDel(hostile);
        hostiles.Clear();

        missionParams.MissionType = missionParams.MissionType == SalvageMissionType.Destruction
            ? SalvageMissionType.Elimination
            : SalvageMissionType.Destruction;
        mission = GetMission(missionParams.MissionType, missionParams.Difficulty, missionParams.Seed);
        WfLengthen(mission, missionParams);
        objectives = WfArmSite(ground, site, mission, missionParams, hostiles, scale);
        if (objectives.Count > 0)
            WfArmBasement(ground, site, mission, missionParams, hostiles, objectives, scale);
        return objectives;
    }

    /// <summary>A site with a floor in the cavern gets longer to clear. The console reads the same number.</summary>
    private static int WfBasementMinutes(WFPlanetPoiSite site) => site.Shafts.Count > 0 ? 15 : 0;

    private static void WfLengthen(SalvageMission mission, SalvageMissionParams missionParams)
    {
        mission.Duration = ForgePlanetExpeditions.MissionDuration; // Forge-Change: flat hour on every world
    }

    /// <summary>Spawns the mission's objectives and hostiles on the site's free floor; returns what must be cleared.</summary>
    private List<EntityUid> WfArmSite(EntityUid ground, WFPlanetPoiSite site, SalvageMission mission, SalvageMissionParams missionParams, List<EntityUid> hostiles, float scale)
    {
        var objectives = new List<EntityUid>();
        if (!TryComp<MapGridComponent>(ground, out var grid))
            return objectives;

        var random = new Random(missionParams.Seed);
        var faction = _prototypeManager.Index<SalvageFactionPrototype>(mission.Faction);
        var tiles = WfSiteTiles(ground, grid, site, random);
        var cursor = 0;

        EntityUid? Place(string proto)
        {
            while (cursor < tiles.Count)
            {
                var tile = tiles[cursor++];
                if (!_anchorable.TileFree(grid, tile, (int) CollisionGroup.MachineLayer, (int) CollisionGroup.MachineMask))
                    continue;

                var uid = EntityManager.CreateEntityUninitialized(proto, _mapSystem.GridTileToLocal(ground, grid, tile));
                RemComp<GhostTakeoverAvailableComponent>(uid);
                RemComp<GhostRoleComponent>(uid);
                EntityManager.InitializeAndStartEntity(uid);
                return uid;
            }

            return null;
        }

        var mobScale = scale;
        switch (missionParams.MissionType)
        {
            case SalvageMissionType.Destruction:
                var structures = Math.Max(1, (int) MathF.Round(GetStructureCount(missionParams.Difficulty) * scale));
                // With a floor below, the odd structure goes downstairs and at least one stays down.
                if (site.Shafts.Count > 0)
                    structures /= 2;
                for (var i = 0; i < structures; i++)
                {
                    if (Place(faction.Configs["DefenseStructure"]) is not { } structure)
                        break;

                    AddComp<SalvageStructureComponent>(structure);
                    objectives.Add(structure);
                }

                break;
            case SalvageMissionType.Elimination:
                // The creature is downstairs when the site has a floor there.
                if (site.Shafts.Count == 0 && Place(faction.Configs["Megafauna"]) is { } megafauna)
                    objectives.Add(megafauna);

                // Fewer groups, as upstream: the creature is the fight.
                mobScale = scale * 0.5f;
                break;
        }

        var groups = GetSpawnCount(missionParams.Difficulty) * mobScale;
        if (site.Shafts.Count > 0)
            groups *= 0.5f;
        var groupSum = faction.MobGroups.Sum(group => group.Prob);

        for (var i = 0; i < groups; i++)
        {
            var roll = random.NextFloat() * groupSum;
            var value = 0f;

            foreach (var group in faction.MobGroups)
            {
                value += group.Prob;
                if (value < roll)
                    continue;

                foreach (var proto in EntitySpawnCollection.GetSpawns(group.Entries, random))
                {
                    if (proto != null && Place(proto) is { } hostile)
                        hostiles.Add(hostile);
                }

                break;
            }
        }

        return objectives;
    }

    /// <summary>
    /// The floor in the cavern. It takes the structures or the creature the ground gave up, and a fuller set of
    /// hostiles than the ground, so the lower rooms are the fight rather than an empty cellar.
    /// </summary>
    private void WfArmBasement(EntityUid ground, WFPlanetPoiSite site, SalvageMission mission, SalvageMissionParams missionParams, List<EntityUid> hostiles, List<EntityUid> objectives, float scale)
    {
        if (site.Shafts.Count == 0 || WfLower(ground) is not { } lower || !TryComp<MapGridComponent>(lower, out var grid))
            return;

        var random = new Random(missionParams.Seed ^ 0x51F15);
        var tiles = WfSiteTiles(lower, grid, site, random);
        tiles.RemoveAll(site.Shafts.Contains);
        if (tiles.Count == 0)
            return;

        var cursor = 0;
        var faction = _prototypeManager.Index<SalvageFactionPrototype>(mission.Faction);

        EntityUid? Place(string proto)
        {
            while (cursor < tiles.Count)
            {
                var tile = tiles[cursor++];
                if (!_anchorable.TileFree(grid, tile, (int) CollisionGroup.MachineLayer, (int) CollisionGroup.MachineMask))
                    continue;

                var uid = EntityManager.CreateEntityUninitialized(proto, _mapSystem.GridTileToLocal(lower, grid, tile));
                RemComp<GhostTakeoverAvailableComponent>(uid);
                RemComp<GhostRoleComponent>(uid);
                EntityManager.InitializeAndStartEntity(uid);
                return uid;
            }

            return null;
        }

        if (missionParams.MissionType == SalvageMissionType.Destruction)
        {
            var total = Math.Max(1, (int) MathF.Round(GetStructureCount(missionParams.Difficulty) * scale));
            for (var i = 0; i < total - total / 2; i++)
            {
                if (Place(faction.Configs["DefenseStructure"]) is not { } structure)
                    break;

                AddComp<SalvageStructureComponent>(structure);
                objectives.Add(structure);
            }
        }
        else if (Place(faction.Configs["Megafauna"]) is { } megafauna)
        {
            objectives.Add(megafauna);
        }

        var groups = GetSpawnCount(missionParams.Difficulty) * scale * 1.5f;
        var groupSum = faction.MobGroups.Sum(group => group.Prob);
        if (groupSum <= 0f)
            return;

        for (var i = 0; i < groups; i++)
        {
            var roll = random.NextFloat() * groupSum;
            var value = 0f;

            foreach (var group in faction.MobGroups)
            {
                value += group.Prob;
                if (value < roll)
                    continue;

                foreach (var proto in EntitySpawnCollection.GetSpawns(group.Entries, random))
                {
                    if (proto != null && Place(proto) is { } hostile)
                        hostiles.Add(hostile);
                }

                break;
            }
        }
    }

    /// <summary>The cavern under a world, the floor a hard expedition continues into.</summary>
    private EntityUid? WfLower(EntityUid ground)
    {
        if (!TryComp<WFPlanetLayerComponent>(ground, out var layer) || layer.Network is not { } net)
            return null;
        if (!TryGetEntity(net, out var network) || !TryComp<WFPlanetNetworkComponent>(network.Value, out var comp))
            return null;

        return comp.LowerLayers.Count > 0 ? comp.LowerLayers[0] : null;
    }

    /// <summary>The site's covered floor first, shuffled, then its open floor, so objectives sit inside its buildings.</summary>
    private List<Vector2i> WfSiteTiles(EntityUid ground, MapGridComponent grid, WFPlanetPoiSite site, Random random)
    {
        var covered = new List<Vector2i>();
        var open = new List<Vector2i>();
        TryComp<RoofComponent>(ground, out var roof);

        for (var x = site.Bounds.Left; x < site.Bounds.Right; x++)
        for (var y = site.Bounds.Bottom; y < site.Bounds.Top; y++)
        {
            var tile = new Vector2i(x, y);
            if (_mapSystem.GetTileRef(ground, grid, tile).Tile.IsEmpty)
                continue;

            if (roof != null && _wfRoof.IsRooved((ground, grid, roof), tile))
                covered.Add(tile);
            else
                open.Add(tile);
        }

        random.Shuffle(covered);
        random.Shuffle(open);
        covered.AddRange(open);
        return covered;
    }

    /// <summary>Tracks every station's site mission: objectives cleared, time running out, the world gone.</summary>
    private void WfUpdatePlanetExpeditions()
    {
        ForgeUpdateExpeditionRoutes(); // Forge-Change: claimed hulls are flown to their world
        ForgeUpdateLingeringWorlds(); // Forge-Change

        if (_timing.CurTime < _wfNextCheck)
            return;

        _wfNextCheck = _timing.CurTime + WfCheckInterval;
        WfRollWild();
        WfUpdateWild();

        var query = EntityQueryEnumerator<WFPlanetExpeditionComponent, SalvageExpeditionDataComponent>();
        while (query.MoveNext(out var station, out var comp, out var data))
        {
            if (comp.Active is not { } active)
                continue;

            if (TerminatingOrDeleted(active.Ground))
            {
                WfEnd(station, data, comp, false, Loc.GetString("wf-expedition-failed"));
                continue;
            }

            if (active.PendingArm)
            {
                WfTryArmPending(station, data, comp, active);
                continue;
            }

            // The clock only runs once the crew is there; until then it is the time to get there that counts.
            if (!active.Arrived)
            {
                if (WfArrived(station, active, false))
                {
                    active.Arrived = true;
                    active.EndTime = _timing.CurTime + active.Mission.Duration;
                    data.NextOffer = active.EndTime + TimeSpan.FromSeconds(1);
                    WfAnnounce(station, active, Loc.GetString("wf-expedition-arrived", ("minutes", (int) active.Mission.Duration.TotalMinutes)));
                }
                else if (_timing.CurTime > active.ArriveBy)
                {
                    WfEnd(station, data, comp, false, Loc.GetString("wf-expedition-never-arrived"));
                    continue;
                }
                else if (!active.WarnedTravel && active.ArriveBy - _timing.CurTime < TimeSpan.FromMinutes(5))
                {
                    active.WarnedTravel = true;
                    WfAnnounce(station, active, Loc.GetString("wf-expedition-travel-warning", ("minutes", 5)));
                }
            }

            var before = active.Objectives.Count;
            active.Objectives.RemoveAll(uid => Deleted(uid) || _mobState.IsDead(uid));

            if (active.Objectives.Count == 0)
            {
                // A fight that ends before the crew arrives does not pay.
                var completed = active.Arrived;
                var key = completed ? "wf-expedition-completed" : "wf-expedition-lost-before-arrival";
                WfEnd(station, data, comp, completed, Loc.GetString(key));
                continue;
            }

            if (active.Objectives.Count != before)
            {
                var key = active.Params.MissionType == SalvageMissionType.Destruction
                    ? "salvage-expedition-structure-remaining"
                    : "salvage-expedition-megafauna-remaining";
                WfAnnounce(station, active, Loc.GetString(key, ("count", active.Objectives.Count)));
            }

            if (!active.Arrived)
                continue;

            var remaining = active.EndTime - _timing.CurTime;
            if (remaining <= TimeSpan.Zero)
            {
                WfEnd(station, data, comp, false, Loc.GetString("wf-expedition-out-of-time"));
            }
            else if (!active.WarnedMinutes && remaining < TimeSpan.FromMinutes(5))
            {
                active.WarnedMinutes = true;
                WfAnnounce(station, active, Loc.GetString("salvage-expedition-announcement-countdown-minutes", ("duration", 5)));
            }
            else if (!active.WarnedSeconds && remaining < TimeSpan.FromSeconds(45))
            {
                active.WarnedSeconds = true;
                WfAnnounce(station, active, Loc.GetString("salvage-expedition-announcement-countdown-seconds", ("duration", 45)));
            }
        }
    }

    /// <summary>
    /// Whether the crew has reached its site: the claiming ship landed at it or flying low over it, a driven vehicle at
    /// it, or anyone alive on foot at it.
    /// </summary>
    private bool WfArrived(EntityUid station, WFPlanetExpeditionActive active, bool anyGrid)
    {
        if (!TryComp<WFPlanetPoiComponent>(active.Ground, out var record) || (uint) active.SiteIndex >= (uint) record.Sites.Count)
            return false;

        var bounds = record.Sites[active.SiteIndex].Bounds;
        var area = new Box2(bounds.Left - WfArrivalMargin, bounds.Bottom - WfArrivalMargin,
            bounds.Right + WfArrivalMargin, bounds.Top + WfArrivalMargin);
        var network = CompOrNull<WFPlanetLayerComponent>(active.Ground)?.Network;

        bool At(EntityUid uid, bool anyLowLayer)
        {
            var xform = Transform(uid);
            if (xform.MapUid is not { } map)
                return false;

            var here = map == active.Ground
                || anyLowLayer && network != null && !HasComp<WFOrbitLayerComponent>(map)
                    && CompOrNull<WFPlanetLayerComponent>(map)?.Network == network;
            return here && area.Contains(_transform.GetWorldPosition(xform));
        }

        if (!anyGrid && TryComp<StationDataComponent>(station, out var stationData))
        {
            foreach (var grid in stationData.Grids)
            {
                if (At(grid, true))
                    return true;
            }
        }
        else if (anyGrid)
        {
            var grids = EntityQueryEnumerator<MapGridComponent, TransformComponent>();
            while (grids.MoveNext(out var grid, out _, out _))
            {
                if (At(grid, true))
                    return true;
            }
        }

        // var vehicles = EntityQueryEnumerator<RMCVehicleComponent>();
        // while (vehicles.MoveNext(out var vehicle, out var comp))
        // {
        //     if (comp.Operator != null && At(vehicle, false))
        //         return true;
        // }

        foreach (var session in _wfPlayers.Sessions)
        {
            if (session.AttachedEntity is { } player && HasComp<MobStateComponent>(player) && !_mobState.IsDead(player) && At(player, false))
                return true;
        }

        return false;
    }

    /// <summary>Ends the station's site mission: the site is cleared or released, the rewards paid or the failed cooldown run.</summary>
    private void WfEnd(EntityUid station, SalvageExpeditionDataComponent data, WFPlanetExpeditionComponent comp, bool completed, string message)
    {
        var active = comp.Active!;
        comp.Active = null;
        WfAnnounce(station, active, message);
        WfRelease(active, completed);

        var index = active.Params.Index;
        _wfBoard.Remove(index);
        ForgeClearExpeditionTarget(station); // Forge-Change
        RemCompDeferred<ForgeExpeditionRouteComponent>(station); // Forge-Change

        // Forge-Change-Start: a completed world stays until the mission clock runs out, and so does one whose
        // objectives died while the crew was still on the way; an occupied world is never deleted
        var lostOnTheWay = !active.PendingArm && !active.Arrived && active.Objectives.Count == 0;
        if (lostOnTheWay)
            active.EndTime = _timing.CurTime + active.Mission.Duration;

        if ((completed || lostOnTheWay) && active.OwnsWorld)
            ForgeKeepWorld(station, active);
        else
            ForgeDisposeWorld(station, active);
        // Forge-Change-End

        if (completed)
        {
            data.NextOffer = _timing.CurTime + TimeSpan.FromSeconds(_cooldown);
            WfGiveRewards(station, active.Mission.Rewards);
        }
        else
        {
            data.NextOffer = _timing.CurTime + TimeSpan.FromSeconds(_failedCooldown);
        }

        _wfBoardNextOffer = data.NextOffer;
        data.ActiveMission = 0;
        data.Cooldown = true;
        data.CanFinish = false;
        WfUpdateAllExpeditionConsoles();
    }

    /// <summary>
    /// Frees a mission's site, cleared or not. What an unfinished mission left standing goes, objectives and living
    /// hostiles both, so the next claim of the site doesn't stack on it.
    /// </summary>
    private void WfRelease(WFPlanetExpeditionActive active, bool completed)
    {
        if (TryComp<WFPlanetPoiComponent>(active.Ground, out var record) && (uint) active.SiteIndex < (uint) record.Sites.Count)
        {
            var site = record.Sites[active.SiteIndex];
            site.ExpeditionClaim = null;
            site.Cleared = completed;
            if (!completed)
                site.Wild = false;
        }

        if (completed)
            return;

        foreach (var objective in active.Objectives)
        {
            if (!TerminatingOrDeleted(objective))
                QueueDel(objective);
        }

        foreach (var hostile in active.Hostiles)
        {
            if (!TerminatingOrDeleted(hostile) && !_mobState.IsDead(hostile))
                QueueDel(hostile);
        }
    }

    /// <summary>A station deleted mid-mission, such as a sold ship, gives its site back.</summary>
    private void WfOnExpeditionShutdown(Entity<WFPlanetExpeditionComponent> station, ref ComponentShutdown args)
    {
        if (station.Comp.Active is not { } active)
            return;

        station.Comp.Active = null;
        ForgeClearExpeditionTarget(station); // Forge-Change
        WfRelease(active, false);
        _wfBoard.Remove(active.Params.Index);

        // Forge-Change: only a world spawned for this claim is torn down, and only once nobody is on it
        ForgeDisposeWorld(station, active);

        WfUpdateAllExpeditionConsoles();
    }

    /// <summary>The mission's rewards, at one of the station's expedition consoles, as upstream pays them.</summary>
    private void WfGiveRewards(EntityUid station, List<string> rewards)
    {
        if (!_cfgManager.GetCVar(NFCCVars.SalvageExpeditionRewardsEnabled))
            return;

        var consoles = new List<EntityUid>();
        var query = EntityQueryEnumerator<SalvageExpeditionConsoleComponent>();
        while (query.MoveNext(out var console, out _))
        {
            if (_station.GetOwningStation(console) == station)
                consoles.Add(console);
        }

        if (consoles.Count == 0)
            return;

        foreach (var reward in rewards)
        {
            Spawn(reward, Transform(_random.Pick(consoles)).Coordinates);
        }
    }

    /// <summary>Radio to the station's hulls and to anyone on the ground near the site.</summary>
    private void WfAnnounce(EntityUid station, WFPlanetExpeditionActive active, string text)
    {
        var filter = Filter.Empty();
        var source = station;

        if (TryComp<StationDataComponent>(station, out var stationData))
        {
            foreach (var grid in stationData.Grids)
            {
                filter.AddInGrid(grid, EntityManager);
                source = grid;
            }
        }

        if (TryComp<WFPlanetPoiComponent>(active.Ground, out var record)
            && (uint) active.SiteIndex < (uint) record.Sites.Count
            && TryComp<MapComponent>(active.Ground, out var map))
        {
            var bounds = record.Sites[active.SiteIndex].Bounds;
            var middle = new Vector2((bounds.Left + bounds.Right) / 2f, (bounds.Bottom + bounds.Top) / 2f);
            filter.AddInRange(new MapCoordinates(middle, map.MapId), WfAnnounceRange);
        }

        _chat.ChatMessageToManyFiltered(filter, ChatChannel.Radio, text, text, source, false, true, null);
    }

    /// <summary>
    /// Near worlds (Fervidus, Merak, Asclepiu) are the regular board. The far ones are the faction board.
    /// Carcinoma, on the outer orbit, is the extra-hard expedition: the hive loadout, flown to, not jumped.
    /// Thrascias shares that orbit and fields more of an extreme fight. A world with no sector body keeps the
    /// rating written on its site.
    /// </summary>
    private (DifficultyRating Rating, float Scale) WfSiteTier(EntityUid ground, WFPlanetPoiSite site)
    {
        var index = WfTierIndex(ground, site);
        if (index >= 5 && WfExtraHardWorld(ground, site))
            return (DifficultyRating.ExtraHard, 1f);

        var rating = index switch
        {
            <= 1 => DifficultyRating.Minor,
            2 => DifficultyRating.Moderate,
            3 => DifficultyRating.Hazardous,
            _ => DifficultyRating.Extreme,
        };
        return (rating, index >= 5 ? 1.35f : 1f);
    }

    private int WfTierIndex(EntityUid ground, WFPlanetPoiSite site)
    {
        if (WfPlanetDistance(ground) is not { } distance)
        {
            return site.Difficulty switch
            {
                DifficultyRating.Minimal or DifficultyRating.Minor => 1,
                DifficultyRating.Moderate => 2,
                DifficultyRating.Hazardous => 3,
                DifficultyRating.Extreme => 4,
                _ => 5,
            };
        }

        // Bands follow the doubled orbits: 12.4, 18.8, 23, 28 and 29 km.
        if (distance < 16000f)
            return 1;
        if (distance < 21000f)
            return 2;
        if (distance < 26000f)
            return 3;
        if (distance < 28600f)
            return 4;
        return 5;
    }

    /// <summary>Carcinoma. Its sites are the extra-hard expedition and are claimed in place.</summary>
    private bool WfExtraHardWorld(EntityUid ground, WFPlanetPoiSite site)
    {
        if (WfSurface(ground) is { } surface)
            return surface == "WFSurfaceCarcinoma";

        return site.Difficulty == DifficultyRating.ExtraHard;
    }

    private ProtoId<WFPlanetSurfacePrototype>? WfSurface(EntityUid ground)
    {
        if (!TryComp<WFPlanetLayerComponent>(ground, out var layer) || layer.Network is not { } net)
            return null;
        if (!TryGetEntity(net, out var network) || !TryComp<WFPlanetNetworkComponent>(network.Value, out var comp))
            return null;

        return comp.Surface;
    }

    /// <summary>Metres from the star to the sector body, when this ground belongs to one.</summary>
    private float? WfPlanetDistance(EntityUid ground)
    {
        if (!TryComp<WFPlanetLayerComponent>(ground, out var layer) || layer.Network is not { } net)
            return null;
        if (!TryGetEntity(net, out var network) || !TryComp<WFPlanetNetworkComponent>(network.Value, out var comp))
            return null;
        if (comp.Planet is not { } planet || !Exists(planet))
            return null;

        return Transform(planet).LocalPosition.Length();
    }

    /// <summary>A faction crew's station, or a station whose jobs are a faction's command.</summary>
    private bool WfFactionBoard(EntityUid station)
    {
        if (HasComp<WFExpeditionFactionBoardComponent>(station))
            return true;

        foreach (var faction in WFFactionCrewPolicy.All)
        {
            if (WFFactionCrewPolicy.CommandJob(faction) is { } job && _wfStationJobs.TryGetJobSlot(station, job, out _))
                return true;
        }

        return false;
    }

    private bool WfFarSite(EntityUid ground, WFPlanetPoiSite site) => WfTierIndex(ground, site) >= 4;

    /// <summary>True once any world's POI network has finished and can be offered.</summary>
    private bool WfAnyNetworkReady()
    {
        var query = EntityQueryEnumerator<WFPlanetPoiComponent>();
        while (query.MoveNext(out _, out var record))
        {
            if (record.NetworkReady)
                return true;
        }

        return false;
    }

    /// <summary>
    /// Free sites for one board. A null board is every free site. A site listed on another console stays there.
    /// </summary>
    private List<(EntityUid Ground, int Index)> WfFreeSites(EntityUid station, bool? factionBoard)
    {
        var free = new List<(EntityUid Ground, int Index)>();
        var query = EntityQueryEnumerator<WFPlanetPoiComponent>();
        while (query.MoveNext(out var ground, out var record))
        {
            if (!record.NetworkReady)
                continue;

            for (var i = 0; i < record.Sites.Count; i++)
            {
                var site = record.Sites[i];
                if (!site.Expeditions || site.ExpeditionClaim != null || site.Cleared || site.Wild)
                    continue;
                if (factionBoard != null && WfFarSite(ground, site) != factionBoard)
                    continue;
                if (WfSiteListed(station, ground, i))
                    continue;

                free.Add((ground, i));
            }
        }

        return free;
    }

    private bool WfSiteListed(EntityUid exceptStation, EntityUid ground, int index)
    {
        var query = EntityQueryEnumerator<WFPlanetExpeditionComponent>();
        while (query.MoveNext(out var station, out var comp))
        {
            if (station == exceptStation)
                continue;

            foreach (var offer in comp.Offers.Values)
            {
                if (offer.Ground == ground && offer.SiteIndex == index)
                    return true;
            }
        }

        return false;
    }

    private int WfBoardPeers(bool factionBoard)
    {
        var peers = 0;
        var query = EntityQueryEnumerator<SalvageExpeditionDataComponent>();
        while (query.MoveNext(out var station, out _))
        {
            if (WfFactionBoard(station) == factionBoard)
                peers++;
        }

        return peers;
    }

    private bool WfAnyoneOffers()
    {
        var query = EntityQueryEnumerator<SalvageExpeditionDataComponent>();
        return query.MoveNext(out _, out _);
    }

    private bool WfOtherBoardExists(EntityUid station, bool factionBoard)
    {
        var query = EntityQueryEnumerator<SalvageExpeditionDataComponent>();
        while (query.MoveNext(out var other, out _))
        {
            if (other != station && WfFactionBoard(other) != factionBoard)
                return true;
        }

        return false;
    }

    /// <summary>
    /// Puts one Carcinoma site on the board when the tier split did not already. Claiming it is a flight, and the
    /// hive loadout is what gets armed there.
    /// </summary>
    private void WfEnsureExtraHard(EntityUid station, SalvageExpeditionDataComponent data, WFPlanetExpeditionComponent offers)
    {
        foreach (var offer in offers.Offers.Values)
        {
            if (offer.SiteIndex < Comp<WFPlanetPoiComponent>(offer.Ground).Sites.Count
                && WfExtraHardWorld(offer.Ground, Comp<WFPlanetPoiComponent>(offer.Ground).Sites[offer.SiteIndex]))
                return;
        }

        var hard = WfFreeSites(station, null);
        hard.RemoveAll(site => !WfExtraHardWorld(site.Ground, Comp<WFPlanetPoiComponent>(site.Ground).Sites[site.Index]));
        if (hard.Count == 0)
            return;

        var (ground, index) = _random.Pick(hard);
        var site = Comp<WFPlanetPoiComponent>(ground).Sites[index];
        var mission = new SalvageMissionParams
        {
            Index = data.NextIndex,
            MissionType = _random.Prob(0.5f) ? SalvageMissionType.Destruction : SalvageMissionType.Elimination,
            Seed = _random.Next(),
            Difficulty = DifficultyRating.ExtraHard,
            WfSite = site.Name,
            WfWorld = Name(ground),
            WfExtraMinutes = WfBasementMinutes(site),
        };

        data.Missions[data.NextIndex] = mission;
        offers.Offers[data.NextIndex] = new WFPlanetExpeditionOffer(ground, index);
        data.NextIndex++;
    }

    /// <summary>
    /// Once each ready world, rolls an uncontracted expedition. Farther worlds roll higher. The first success is
    /// the only one that round, and it is never listed on a console.
    /// </summary>
    private void WfRollWild()
    {
        if (_wfWild != null || !_cfgManager.GetCVar(PlanetCVars.PlanetExpeditions) || !WfAnyoneOffers())
            return;

        var weight = _cfgManager.GetCVar(PlanetCVars.ExpeditionWildChance);
        if (weight <= 0f)
            return;

        var query = EntityQueryEnumerator<WFPlanetPoiComponent>();
        while (query.MoveNext(out var ground, out var record))
        {
            if (!record.NetworkReady || !_wfWildRolled.Add(ground))
                continue;

            var open = new List<int>();
            for (var i = 0; i < record.Sites.Count; i++)
            {
                var site = record.Sites[i];
                if (site.Expeditions && site.ExpeditionClaim == null && !site.Cleared && !site.Wild && !WfSiteListed(EntityUid.Invalid, ground, i))
                    open.Add(i);
            }

            if (open.Count == 0)
                continue;

            var tier = WfTierIndex(ground, record.Sites[open[0]]);
            if (!_random.Prob(Math.Clamp(weight * tier / 5f, 0f, 1f)))
                continue;

            var index = _random.Pick(open);
            if (WfArmWild(ground, record.Sites[index], index))
                return;
        }
    }

    private bool WfArmWild(EntityUid ground, WFPlanetPoiSite site, int index)
    {
        var (rating, scale) = WfSiteTier(ground, site);
        var missionParams = new SalvageMissionParams
        {
            MissionType = _random.Prob(0.5f) ? SalvageMissionType.Destruction : SalvageMissionType.Elimination,
            Seed = _random.Next(),
            Difficulty = rating,
            WfSite = site.Name,
            WfWorld = Name(ground),
            WfExtraMinutes = WfBasementMinutes(site),
        };
        var hostiles = new List<EntityUid>();
        var objectives = WfTryArm(ground, site, missionParams, hostiles, scale, out var mission);
        if (objectives.Count == 0)
        {
            Log.Warning($"{site.Name} on {ToPrettyString(ground)} had no room for an uncontracted expedition.");
            return false;
        }

        site.Wild = true;
        _wfWild = new WFPlanetExpeditionActive
        {
            Ground = ground,
            SiteIndex = index,
            Params = missionParams,
            Mission = mission,
            Objectives = objectives,
            Hostiles = hostiles,
            Scale = scale,
        };

        if (TryComp<WFPoiSignalComponent>(site.Signal, out var signal) && !signal.Revealed)
            _wfPois.Reveal((site.Signal, signal), null);

        _chat.DispatchServerAnnouncement(Loc.GetString("wf-expedition-wild-spotted", ("world", Name(ground))));
        return true;
    }

    private void WfUpdateWild()
    {
        if (_wfWild is not { } active)
            return;

        if (TerminatingOrDeleted(active.Ground))
        {
            WfEndWild(false, Loc.GetString("wf-expedition-wild-failed"));
            return;
        }

        if (!active.Arrived && WfArrived(EntityUid.Invalid, active, true))
        {
            active.Arrived = true;
            active.EndTime = _timing.CurTime + active.Mission.Duration;
            WfAnnounceAt(active, Loc.GetString("wf-expedition-arrived", ("minutes", (int) active.Mission.Duration.TotalMinutes)));
        }

        active.Objectives.RemoveAll(uid => Deleted(uid) || _mobState.IsDead(uid));
        if (active.Objectives.Count == 0)
        {
            if (active.Arrived)
            {
                WfGiveSiteRewards(active);
                WfEndWild(true, Loc.GetString("wf-expedition-wild-completed"));
            }
            else
            {
                WfEndWild(false, Loc.GetString("wf-expedition-wild-lost"));
            }

            return;
        }

        if (!active.Arrived)
            return;

        if (_timing.CurTime >= active.EndTime)
            WfEndWild(false, Loc.GetString("wf-expedition-wild-failed"));
    }

    private void WfEndWild(bool completed, string message)
    {
        if (_wfWild is not { } active)
            return;

        _wfWild = null;
        WfAnnounceAt(active, message);
        if (completed)
            _chat.DispatchServerAnnouncement(message);

        WfRelease(active, completed);
    }

    /// <summary>The uncontracted expedition's pay, on the site itself.</summary>
    private void WfGiveSiteRewards(WFPlanetExpeditionActive active)
    {
        if (!_cfgManager.GetCVar(NFCCVars.SalvageExpeditionRewardsEnabled))
            return;
        if (!TryComp<WFPlanetPoiComponent>(active.Ground, out var record) || (uint) active.SiteIndex >= (uint) record.Sites.Count)
            return;

        var bounds = record.Sites[active.SiteIndex].Bounds;
        var middle = new Vector2((bounds.Left + bounds.Right) / 2f, (bounds.Bottom + bounds.Top) / 2f);
        var coords = new EntityCoordinates(active.Ground, middle);
        foreach (var reward in active.Mission.Rewards)
            Spawn(reward, coords);
    }

    private void WfAnnounceAt(WFPlanetExpeditionActive active, string text)
    {
        if (!TryComp<WFPlanetPoiComponent>(active.Ground, out var record)
            || (uint) active.SiteIndex >= (uint) record.Sites.Count
            || !TryComp<MapComponent>(active.Ground, out var map))
            return;

        var bounds = record.Sites[active.SiteIndex].Bounds;
        var middle = new Vector2((bounds.Left + bounds.Right) / 2f, (bounds.Bottom + bounds.Top) / 2f);
        var filter = Filter.Empty();
        filter.AddInRange(new MapCoordinates(middle, map.MapId), WfAnnounceRange);
        _chat.ChatMessageToManyFiltered(filter, ChatChannel.Radio, text, text, active.Ground, false, true, null);
    }
}
