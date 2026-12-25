using System.Linq;
using System.Numerics;
using Content.Server._NF.Trade;
using Content.Server._WF.SectorControl.Systems; // WOLFGATE(SectorControl): faction homes
using Content.Server._WF.TradeGoods.Components; // WOLFGATE(TradeGoods)
using Content.Server.GameTicking;
using Content.Server.Station.Systems;
using Content.Server._Forge.SectorSpacing; // Forge-Change
using Content.Shared._Forge.CCVars; // Forge-Change: faction bases sit on their hex centre
using Content.Shared._NF.CCVar;
using Content.Shared.GameTicking;
using Content.Shared.Maps;
using Robust.Shared.Configuration;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Content.Server._NF.Station.Systems;
using Robust.Shared.EntitySerialization.Systems;
using Content.Server._WF.PlanetCargoHubs; // WOLFGATE(PlanetCargoHubs)

namespace Content.Server._NF.GameRule;

/// <summary>
/// This handles the dungeon and trading post spawning, as well as round end capitalism summary
/// </summary>
//[Access(typeof(NfAdventureRuleSystem))]
public sealed partial class PointOfInterestSystem : EntitySystem
{
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private ServerGameTicker _ticker = default!;
    [Dependency] private MapLoaderSystem _map = default!;
    [Dependency] private MetaDataSystem _meta = default!;
    [Dependency] private StationRenameWarpsSystems _renameWarps = default!;
    [Dependency] private ServerStationSystem _station = default!;
    [Dependency] private WFPlanetCargoHubSystem _wfCargoHubs = default!; // WOLFGATE(PlanetCargoHubs)
    [Dependency] private WFSectorCompanyHomeSystem _homes = default!; // WOLFGATE(SectorControl)
    [Dependency] private SectorSpacingSystem _spacing = default!; // Forge-Change

    /// <summary>Prototype distances are written for the old sector. This spreads every POI out with the field.</summary>
    private float Spread => MathF.Max(_cfg.GetCVar(NFCCVars.POIDistanceModifier), 0f);

    private float Scaled(float metres) => metres * Spread;

    private readonly List<PoiPlacement> _stationPlacements = new();

    private readonly record struct PoiPlacement(
        Vector2 Coords,
        HashSet<string> Tags,
        Dictionary<string, float> MinDistanceFromTags);

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundRestart);
    }

    private void OnRoundRestart(RoundRestartCleanupEvent ev)
    {
        _stationPlacements.Clear();
    }

    private void AddStationPlacement(Vector2 coords, PointOfInterestPrototype proto)
    {
        _stationPlacements.Add(new PoiPlacement(
            coords,
            proto.PlacementTags.Count > 0 ? proto.PlacementTags.ToHashSet() : [],
            proto.MinDistanceFromTags));
    }

    public void GenerateDepots(MapId mapUid, List<PointOfInterestPrototype> depotPrototypes, out List<EntityUid> depotStations)
    {
        //For depots, we want them to fill a circular type dystance formula to try to keep them as far apart as possible
        //Therefore, we will be taking our range properties and treating them as magnitudes of a direction vector divided
        //by the number of depots set in our corresponding cvar

        depotStations = new List<EntityUid>();
        var depotCount = _cfg.GetCVar(NFCCVars.CargoDepots);
        var rotation = 2 * Math.PI / depotCount;
        var rotationOffset = _random.NextAngle() / depotCount;

        if (_ticker.CurrentPreset is null)
            return;

        var currentPreset = _ticker.CurrentPreset.ID;

        for (int i = 0; i < depotCount && depotPrototypes.Count > 0; i++)
        {
            // WOLFGATE(PlanetCargoHubs) START: a depot built on a planet this round gets no space station
            if (_wfCargoHubs.IsPlanetside(i))
            {
                rotationOffset += rotation;
                continue;
            }
            // WOLFGATE END

            var proto = _random.Pick(depotPrototypes);

            // Safety check: ensure selected POIs are either fine in any preset or accepts this current one.
            if (proto.SpawnGamePreset.Length > 0 && !proto.SpawnGamePreset.Contains(currentPreset))
                continue;

            var near = (int) Scaled(proto.MinimumDistance);
            var far = (int) Scaled(proto.MaximumDistance);
            if (far <= near)
                far = near + 1;
            Vector2i offset = new Vector2i(_random.Next(near, far), 0);
            offset = offset.Rotate(rotationOffset);
            // Forge-Change-Start: off the planets, without leaving the depot's own side of the sector
            for (var retry = 0; retry < 50 && !_spacing.ClearOfPlanets(offset); retry++)
            {
                offset = new Vector2i(_random.Next(near, far), 0)
                    .Rotate(rotationOffset + _random.NextFloat(-0.3f, 0.3f));
            }
            // Forge-Change-End
            rotationOffset += rotation;
            // Append letter to depot name.

            string overrideName = proto.Name;
            if (i < 26)
                overrideName += $" {(char)('A' + i)}"; // " A" ... " Z"
            else
                overrideName += $" {i + 1}"; // " 27", " 28"...
            if (TrySpawnPoiGrid(mapUid, proto, offset, out var depotUid, overrideName: overrideName) && depotUid is { Valid: true } depot)
            {
                // Nasty jank: set up destination in the station.
                var depotStation = _station.GetOwningStation(depot);
                if (TryComp<TradeCrateDestinationComponent>(depotStation, out var destComp))
                {
                    if (i < 26)
                        destComp.DestinationProto = $"Cargo{(char)('A' + i)}";
                    else
                        destComp.DestinationProto = "CargoOther";
                }
                depotStations.Add(depot);
                AddStationPlacement(offset, proto);
            }
        }
    }

    public void GenerateMarkets(MapId mapUid, List<PointOfInterestPrototype> marketPrototypes, out List<EntityUid> marketStations)
    {
        //For market stations, we are going to allow for a bit of randomness and a different offset configuration. We dont
        //want copies of this one, since these can be more themed and duplicate names, for instance, can make for a less
        //ideal world

        marketStations = new List<EntityUid>();
        var marketCount = _cfg.GetCVar(NFCCVars.MarketStations);
        _random.Shuffle(marketPrototypes);
        int marketsAdded = 0;

        if (_ticker.CurrentPreset is null)
            return;
        var currentPreset = _ticker.CurrentPreset.ID;

        foreach (var proto in marketPrototypes)
        {
            // Safety check: ensure selected POIs are either fine in any preset or accepts this current one.
            if (proto.SpawnGamePreset.Length > 0 && !proto.SpawnGamePreset.Contains(currentPreset))
                continue;

            if (marketsAdded >= marketCount)
                break;

            var offset = GetRandomPOICoord(proto);
            Log.Info($"pre-offset coords for {proto.Name}: {offset.X}, {offset.Y}");
            var coords = Placed(proto, offset);
            Log.Info($"post-offset coords for {proto.Name}: {coords.X}, {coords.Y}");

            if (TrySpawnPoiGrid(mapUid, proto, coords, out var marketUid) && marketUid is { Valid: true } market)
            {
                marketStations.Add(market);
                marketsAdded++;
                AddStationPlacement(coords, proto);
            }
        }
    }

    public void GenerateOptionals(MapId mapUid, List<PointOfInterestPrototype> optionalPrototypes, out List<EntityUid> optionalStations)
    {
        //Stations that do not have a defined grouping in their prototype get a default of "Optional" and get put into the
        //generic random rotation of POIs. This should include traditional places like Tinnia's rest, the Science Lab, The Pit,
        //and most RP places. This will essentially put them all into a pool to pull from, and still does not use the RNG function.

        optionalStations = new List<EntityUid>();
        var optionalCount = _cfg.GetCVar(NFCCVars.OptionalStations);
        _random.Shuffle(optionalPrototypes);
        int optionalsAdded = 0;

        if (_ticker.CurrentPreset is null)
            return;
        var currentPreset = _ticker.CurrentPreset.ID;

        foreach (var proto in optionalPrototypes)
        {
            // Safety check: ensure selected POIs are either fine in any preset or accepts this current one.
            if (proto.SpawnGamePreset.Length > 0 && !proto.SpawnGamePreset.Contains(currentPreset))
                continue;

            if (optionalsAdded >= optionalCount)
                break;

            var offset = GetRandomPOICoord(proto);
            Log.Info($"pre-offset coords for {proto.Name}: {offset.X}, {offset.Y}");
            var coords = Placed(proto, offset);
            Log.Info($"post-offset coords for {proto.Name}: {coords.X}, {coords.Y}");

            if (TrySpawnPoiGrid(mapUid, proto, coords, out var optionalUid) && optionalUid is { Valid: true } uid)
            {
                optionalStations.Add(uid);
                AddStationPlacement(coords, proto);
            }
        }
    }

    public void GenerateRequireds(MapId mapUid, List<PointOfInterestPrototype> requiredPrototypes, out List<EntityUid> requiredStations)
    {
        //Stations are required are ones that are vital to function but otherwise still follow a generic random spawn logic
        //Traditionally these would be stations like Expedition Lodge, NFSD station, Prison/Courthouse POI, etc.
        //There are no limit to these, and any prototype marked alwaysSpawn = true will get pulled out of any list that isnt Markets/Depots
        //And will always appear every time, and also will not be included in other optional/dynamic lists

        requiredStations = new List<EntityUid>();

        if (_ticker.CurrentPreset is null)
            return;
        var currentPreset = _ticker.CurrentPreset!.ID;

        // Forge-Change: stations with a fixed place go first, so the rest keep clear of them
        foreach (var proto in requiredPrototypes.OrderByDescending(p => p.PositionX != 0 || p.PositionY != 0))
        {
            // Safety check: ensure selected POIs are either fine in any preset or accepts this current one.
            if (proto.SpawnGamePreset.Length > 0 && !proto.SpawnGamePreset.Contains(currentPreset))
                continue;

            var offset = GetRandomPOICoord(proto);
            Log.Info($"pre-offset coords for {proto.Name}: {offset.X}, {offset.Y}");
            var coords = Placed(proto, offset);
            Log.Info($"post-offset coords for {proto.Name}: {coords.X}, {coords.Y}");

            if (TrySpawnPoiGrid(mapUid, proto, coords, out var requiredUid) && requiredUid is { Valid: true } uid)
            {
                requiredStations.Add(uid);
                AddStationPlacement(coords, proto);
            }
        }
    }

    public void GenerateUniques(MapId mapUid, Dictionary<string, List<PointOfInterestPrototype>> uniquePrototypes, out List<EntityUid> uniqueStations)
    {
        //Unique locations are semi-dynamic groupings of POIs that rely each independantly on the SpawnChance per POI prototype
        //Since these are the remainder, and logically must have custom-designated groupings, we can then know to subdivide
        //our random pool into these found groups.
        //To do this with an equal distribution on a per-POI, per-round percentage basis, we are going to ensure a random
        //pick order of which we analyze our weighted chances to spawn, and if successful, remove every entry of that group
        //entirely.

        uniqueStations = new List<EntityUid>();

        if (_ticker.CurrentPreset is null)
            return;
        var currentPreset = _ticker.CurrentPreset!.ID;

        foreach (var prototypeList in uniquePrototypes.Values)
        {
            // Try to spawn
            _random.Shuffle(prototypeList);
            foreach (var proto in prototypeList)
            {
                // Safety check: ensure selected POIs are either fine in any preset or accepts this current one.
                if (proto.SpawnGamePreset.Length > 0 && !proto.SpawnGamePreset.Contains(currentPreset))
                    continue;

                var chance = _random.NextFloat(0, 1);
                if (chance <= proto.SpawnChance)
                {
                    var offset = GetRandomPOICoord(proto);
                    Log.Info($"pre-offset coords for {proto.Name}: {offset.X}, {offset.Y}");
                    var coords = Placed(proto, offset);
                    Log.Info($"post-offset coords for {proto.Name}: {coords.X}, {coords.Y}");

                    if (TrySpawnPoiGrid(mapUid, proto, coords, out var optionalUid) && optionalUid is { Valid: true } uid)
                    {
                        uniqueStations.Add(uid);
                        AddStationPlacement(coords, proto);
                        break;
                    }
                }
            }
        }
    }

    private bool TrySpawnPoiGrid(MapId mapUid, PointOfInterestPrototype proto, Vector2 offset, out EntityUid? gridUid, string? overrideName = null)
    {
        gridUid = null;
        if (!_map.TryLoadGrid(mapUid, proto.GridPath, out var loadedGrid, offset: offset, rot: _random.NextAngle()))
            return false;
        gridUid = loadedGrid.Value;
        List<EntityUid> gridList = [loadedGrid.Value];

        string stationName = string.IsNullOrEmpty(overrideName) ? proto.Name : overrideName;

        EntityUid? stationUid = null;
        if (_proto.TryIndex<GameMapPrototype>(proto.ID, out var stationProto))
            stationUid = _station.InitializeNewStation(stationProto.Stations[proto.ID], gridList, stationName);

        var meta = EnsureComp<MetaDataComponent>(loadedGrid.Value);
        _meta.SetEntityName(loadedGrid.Value, stationName, meta);

        EntityManager.AddComponents(loadedGrid.Value, proto.AddComponents);
        EnsureComp<WFTradeStationComponent>(loadedGrid.Value).Id = proto.ID; // WOLFGATE(TradeGoods): stations take their economy role from their POI
        _homes.ClaimPoi(loadedGrid.Value, proto.PlacementTags); // WOLFGATE(SectorControl): faction stations paint their hex

        // Rename warp points after set up if needed
        if (proto.NameWarp)
        {
            bool? hideWarp = proto.HideWarp ? true : null;
            if (stationUid != null)
                _renameWarps.SyncWarpPointsToStation(stationUid.Value, forceAdminOnly: hideWarp);
            else
                _renameWarps.SyncWarpPointsToGrids(gridList, forceAdminOnly: hideWarp);
        }

        return true;
    }

    private Vector2 GetRandomPOICoord(PointOfInterestPrototype proto)
    {
        var numRetries = int.Max(_cfg.GetCVar(NFCCVars.POIPlacementRetries), 0);
        if (proto.MinDistanceFromTags.Count > 0)
            numRetries = int.Max(numRetries, 50);

        var min = Scaled(proto.MinimumDistance);
        var max = Scaled(proto.MaximumDistance);
        if (max <= min)
            max = min + 1f;

        // Forge-Change-Start: a faction base is put on the centre of the hex it lands in, so the hex it holds is centred
        /// on it. A centre outside the prototype's distance band is rejected like any other bad roll.
        var snap = SnapsToHex(proto);
        if (snap)
            numRetries = int.Max(numRetries, 50);

        var coords = _random.NextVector2(min, max);
        for (var i = 0; i < numRetries; i++)
        {
            var candidate = coords;
            var inBand = true;
            if (snap && _homes.TryGetHomeCentre(proto.PlacementTags, coords, out var centre))
            {
                candidate = centre;
                var length = centre.Length();
                inBand = length >= min && length <= max;
            }

            if (inBand && IsPoiPlacementValid(Placed(proto, candidate), proto)) // Forge-Change: check where it ends up
            {
                coords = candidate;
                break;
            }

            coords = _random.NextVector2(min, max);
        }

        // Out of retries: the last roll still lands on its hex centre, as a base would anyway.
        if (snap && _homes.TryGetHomeCentre(proto.PlacementTags, coords, out var last))
            coords = last;
        // Forge-Change-End

        return coords;
    }

    // Forge-Change-Start
    private bool SnapsToHex(PointOfInterestPrototype proto)
    {
        return _cfg.GetCVar(ForgeCCVars.PoiSnapFactionToHex) && _homes.IsHomePoi(proto.PlacementTags);
    }
    // Forge-Change-End

    private bool IsPoiPlacementValid(Vector2 coords, PointOfInterestPrototype proto)
    {
        // Forge-Change-Start
        if (!_spacing.ClearOfPlanets(coords))
            return false;
        // Forge-Change-End

        var minDistance = Scaled(float.Max(_cfg.GetCVar(NFCCVars.MinPOIDistance), 0));

        foreach (var existing in _stationPlacements)
        {
            var dist = Vector2.Distance(existing.Coords, coords);
            if (dist < minDistance)
                return false;

            foreach (var tag in existing.Tags)
            {
                if (proto.MinDistanceFromTags.TryGetValue(tag, out var required) && dist < Scaled(required))
                    return false;
            }

            foreach (var tag in proto.PlacementTags)
            {
                if (existing.MinDistanceFromTags.TryGetValue(tag, out var required) && dist < Scaled(required))
                    return false;
            }
        }

        return true;
    }

    /// <summary>The random offset plus the prototype's fixed shift, both at the sector's spread.</summary>
    private Vector2 Placed(PointOfInterestPrototype proto, Vector2 offset)
    {
        // Forge-Change-Start: a base on its hex centre takes no fixed shift, which would push it off again
        if (SnapsToHex(proto))
            return offset;
        // Forge-Change-End

        return new Vector2(offset.X + Scaled(proto.PositionX), offset.Y + Scaled(proto.PositionY));
    }
}
