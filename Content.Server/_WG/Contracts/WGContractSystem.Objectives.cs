using System.Linq;
using System.Numerics;
using Content.Server._Forge.Genetics; // Forge-Change: genetics contracts
using Content.Server._WG.Encounters;
using Content.Server._WG.Encounters.Systems;
using Content.Server.Anomaly.Components;
using Content.Server.Storage.Components;
using Content.Shared._WG.Contracts;
using Content.Shared._WG.Encounters;
using Content.Shared.Anomaly;
using Content.Shared.Anomaly.Components;
using Content.Shared.Examine;
using Content.Shared.Physics;
using Content.Shared.Stacks;
using Content.Shared.Storage.Components;
using Content.Shared.Tag;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Server._WG.Contracts;

/// <summary>Rolling, starting, checking and clearing up each kind of objective.</summary>
public sealed partial class WGContractSystem
{
    [Dependency] private TagSystem _tags = default!;
    [Dependency] private IComponentFactory _factory = default!;
    [Dependency] private WGEncounterSchedulerSystem _scheduler = default!;
    [Dependency] private SharedAnomalySystem _anomalies = default!;
    [Dependency] private GeneOrderSystem _geneOrders = default!; // Forge-Change: genetics contracts

    /// <summary>How close a player must be to a wreck to keep it in the world once its contract ends.</summary>
    private const float WreckKeepRange = 300f;

    /// <summary>Open space a bounty or wreck needs round it.</summary>
    private const float SiteClearance = 250f;

    /// <summary>How far an escort's rendezvous must be from any station.</summary>
    private const float EscortClearance = 800f;

    /// <summary>Highest severity a survey's anomaly starts at, so it does not go critical before the survey team arrives.</summary>
    private const float SurveyStartSeverity = 0.3f;

    private void InitializeObjectives()
    {
        SubscribeLocalEvent<WGContractItemComponent, ComponentShutdown>(OnItemShutdown);
        SubscribeLocalEvent<WGContractItemComponent, ExaminedEvent>(OnItemExamined);
        SubscribeLocalEvent<WGContractItemComponent, StorageAfterCloseEvent>(OnCrateClosed);
        SubscribeLocalEvent<WGEncounterResolvedEvent>(OnEncounterResolved);
        InitializeOperations();
    }

    /// <summary>Fixes an offer's ends, counts and pay from its template. False if the round cannot give it.</summary>
    private bool TryRoll(WGContract contract, WGContractPrototype template, Dictionary<string, EntityUid> homes, EntityUid board)
    {
        var boardTag = _proto.Index(template.Contractor).Board;
        switch (template.Objective)
        {
            case WGContractCourier courier:
            {
                if (EndStation(courier.From, contract.Home, board, courier.Destinations, homes, null, boardTag) is not { } from
                    || EndStation(courier.To, contract.Home, board, courier.Destinations, homes, from, boardTag) is not { } to
                    || from == to)
                    return false;

                contract.Origin = courier.From == WGContractEnd.Board ? null : from;
                contract.Destination = to;
                contract.Count = _random.Next(courier.Count.X, Math.Max(courier.Count.X, courier.Count.Y) + 1);
                contract.Distance = Distance(from, to);
                contract.Reward += courier.PerPackage * contract.Count + DistancePay(courier.PerKilometre, contract.Distance);
                return true;
            }
            case WGContractSupply supply:
            {
                if (supply.Goods.Count == 0)
                    return false;

                contract.Destination = contract.Home;
                var lines = Enumerable.Range(0, supply.Goods.Count).ToList();
                _random.Shuffle(lines);
                if (supply.Pick > 0)
                    lines = lines.Take(supply.Pick).OrderBy(i => i).ToList();
                else
                    lines.Sort();

                var value = 0.0;
                foreach (var line in lines)
                {
                    var goods = supply.Goods[line];
                    /// Forge-Change-Start: genetics contracts
                    if (goods.Gene is { } kind)
                    {
                        contract.Gene = _geneOrders.RollOrder(kind);
                        if (contract.Gene == null)
                            return false;
                    }
                    /// Forge-Change-End
                    var count = _random.Next(goods.Count.X, Math.Max(goods.Count.X, goods.Count.Y) + 1);
                    contract.Goods.Add((line, count));
                    value += UnitValue(goods) * count;
                }

                contract.Distance = Distance(board, contract.Home);
                contract.Reward += (int) Math.Min(value * supply.Premium, supply.GoodsCap ?? template.Reward.Y)
                                   + DistancePay(supply.PerKilometre, contract.Distance);
                return true;
            }
            case WGContractBounty bounty:
            {
                var options = bounty.Encounters.Where(id => _proto.HasIndex(id)).ToList();
                if (options.Count == 0)
                    return false;

                contract.Encounter = _random.Pick(options);
                contract.Distance = (bounty.MinDistance + bounty.MaxDistance) / 2f;
                return true;
            }
            case WGContractRecovery recovery:
            {
                if (recovery.Wrecks.Count == 0 || !_proto.HasIndex(recovery.Item))
                    return false;

                contract.Wreck = _random.Pick(recovery.Wrecks);
                contract.Destination = recovery.To == WGContractEnd.Board ? board : contract.Home;
                contract.Distance = (recovery.MinDistance + recovery.MaxDistance) / 2f;
                return true;
            }
            case WGContractTow tow:
                contract.Destination = contract.Home;
                return RollWreck(contract, tow.Wrecks, tow.MinDistance, tow.MaxDistance);
            case WGContractSurvey survey:
            {
                if (!survey.Anomalies.Any(id => _proto.HasIndex(id)) || !RollWreck(contract, survey.Wrecks, survey.MinDistance, survey.MaxDistance))
                    return false;

                contract.Count = _random.Next(survey.Count.X, Math.Max(survey.Count.X, survey.Count.Y) + 1);
                contract.Reward += survey.PerAnomaly * contract.Count;
                return true;
            }
            case WGContractEscort escort:
            {
                var options = escort.Encounters.Where(id => _proto.HasIndex(id)).ToList();
                if (options.Count == 0
                    || EndStation(WGContractEnd.Other, contract.Home, board, escort.Destinations, homes, null, boardTag) is not { } to)
                    return false;

                contract.Encounter = _random.Pick(options);
                contract.Destination = to;
                contract.Distance = Distance(contract.Home, to);
                contract.Reward += DistancePay(escort.PerKilometre, contract.Distance);
                return true;
            }
        }

        if (TryRollOperation(contract, template, homes, board, boardTag) is { } rolled)
            return rolled;

        Log.Error($"Contract {template.ID} has an objective the board cannot run: {template.Objective.GetType().Name}.");
        return false;
    }

    /// <summary>Kilometres past this are not paid: every station is within about 12 km of Caelestinus.</summary>
    public const float MaxPaidKilometres = 12f;

    /// <summary>Pay for a run's distance, up to <see cref="MaxPaidKilometres"/>.</summary>
    public static int DistancePay(int perKilometre, float metres) =>
        (int) (perKilometre * Math.Min(metres / 1000f, MaxPaidKilometres));

    /// <summary>The station one end of a run is at; <paramref name="not"/> keeps the far end off the near one.</summary>
    private EntityUid? EndStation(WGContractEnd end, EntityUid home, EntityUid board, List<ProtoId<WGContractorPrototype>> others,
        Dictionary<string, EntityUid> homes, EntityUid? not, string boardTag)
    {
        switch (end)
        {
            case WGContractEnd.Contractor:
                return home;
            case WGContractEnd.Board:
                return board;
        }

        var candidates = (others.Count == 0 ? homes.Values : others.Where(id => homes.ContainsKey(id)).Select(id => homes[id]))
            .Where(station => station != home && station != not && OpenTo(station, boardTag, homes))
            .Distinct()
            .ToList();
        return candidates.Count == 0 ? null : _random.Pick(candidates);
    }

    /// <summary>Whether a station may end a run posted on a board: faction-only stations (Helios) take their own board's work alone.</summary>
    private bool OpenTo(EntityUid station, string boardTag, Dictionary<string, EntityUid> homes)
    {
        var boards = homes.Where(h => h.Value == station).Select(h => _proto.Index<WGContractorPrototype>(h.Key).Board).ToHashSet();
        return boards.Contains(WGContractBoards.Central) || boards.Contains(boardTag);
    }

    /// <summary>Market value of one of a supply line's goods.</summary>
    public double UnitValue(WGContractGoods goods)
    {
        if (goods.Value is { } value)
            return value;

        if (goods.Stack is { } stack && _proto.TryIndex(stack, out var stackProto)
            && _proto.TryIndex(stackProto.Spawn, out var single))
            return _pricing.GetEstimatedPrice(single);

        if (goods.Entity is { } entity && _proto.TryIndex(entity, out var entityProto))
            return _pricing.GetEstimatedPrice(entityProto);

        return 0;
    }

    /// Forge-Change-Start: genetics contracts
    /// <summary>What one of a contract's lines is called: the ordered gene, or the goods' own name.</summary>
    private string LineName(WGContract contract, WGContractGoods goods) =>
        goods.Gene != null && contract.Gene is { } gene ? _geneOrders.Title(gene) : GoodsName(goods);
    /// Forge-Change-End

    /// <summary>What a supply line is called on the manifest.</summary>
    public string GoodsName(WGContractGoods goods)
    {
        if (goods.Name is { } name)
            return Loc.GetString(name);

        if (goods.Stack is { } stack && _proto.TryIndex(stack, out var stackProto))
            return Loc.GetString(stackProto.Name);

        if (goods.Entity is { } entity && _proto.TryIndex(entity, out var entityProto))
            return entityProto.Name;

        return goods.Tag?.Id ?? goods.Component ?? "?";
    }

    /// <summary>How many of a supply line an entity counts for: its stack size, or one.</summary>
    private int Matches(WGContractGoods goods, EntityUid uid)
    {
        if (goods.Stack is { } stack)
            return TryComp<StackComponent>(uid, out var stackComp) && stackComp.StackTypeId == stack ? stackComp.Count : 0;

        if (goods.Entity is { } entity)
        {
            if (MetaData(uid).EntityPrototype is not { } proto)
                return 0;

            if (proto.ID != entity && !_proto.EnumerateParents<EntityPrototype>(proto.ID).Any(parent => parent.ID == entity))
                return 0;

            return TryComp<StackComponent>(uid, out var count) ? count.Count : 1;
        }

        if (goods.Tag is { } tag && _tags.HasTag(uid, tag))
            return TryComp<StackComponent>(uid, out var count) ? count.Count : 1;

        if (goods.Component is { } component && _factory.TryGetRegistration(component, out var registration)
            && HasComp(uid, registration.Type))
            return TryComp<StackComponent>(uid, out var count) ? count.Count : 1;

        return 0;
    }

    /// <summary>How much of each supply line a crate holds, in manifest order. An entity counts for the first line it fits.</summary>
    public List<int> Packed(WGContract contract, EntityUid crate)
    {
        var have = new List<int>(contract.Goods.Select(_ => 0));
        if (_proto.Index(contract.Prototype).Objective is not WGContractSupply supply
            || !TryComp<EntityStorageComponent>(crate, out var storage))
            return have;

        foreach (var uid in storage.Contents.ContainedEntities)
        {
            for (var i = 0; i < contract.Goods.Count; i++)
            {
                var goods = supply.Goods[contract.Goods[i].Line]; // Forge-Change: genetics contracts
                // Forge-Change: a gene line takes only the ordered gene
                if (goods.Gene != null && (contract.Gene is not { } gene || !_geneOrders.Fits(gene, uid)))
                    continue;

                var count = Matches(goods, uid); // Forge-Change
                if (count <= 0)
                    continue;

                have[i] += count;
                break;
            }
        }

        return have;
    }

    /// <summary>Puts a newly accepted contract's cargo or target in the world. False, leaving nothing behind, if it cannot.</summary>
    private bool TryStart(WGContract contract, EntityUid board)
    {
        var proto = _proto.Index(contract.Prototype);
        switch (proto.Objective)
        {
            case WGContractCourier courier:
            {
                // Forge-Change: a station without a terminal on its map gets one by the docks
                if (contract.Origin is { } origin && _dockPickup.EnsureConsole(origin))
                {
                    contract.PendingPickup = true;
                    contract.UsedPickupConsole = true;
                    return true;
                }

                return TrySpawnCourierCargo(contract, courier, () => contract.Origin is { } start ? Anchor(start) : ConsoleDrop(board));
            }
            case WGContractSupply supply:
            {
                if (BoardDrop(board) is not { } coords)
                    return false;

                var crate = Spawn(supply.Crate, coords);
                Track(contract, crate);
                _meta.SetEntityName(crate, Loc.GetString("wg-contract-crate-name", ("id", contract.Id),
                    ("destination", StationName(contract.Destination))));
                return true;
            }
            case WGContractBounty bounty:
            {
                if (contract.Encounter is not { } encounterId || !_proto.TryIndex(encounterId, out var encounterProto))
                    return false;

                for (var attempt = 0; attempt < 3; attempt++)
                {
                    if (PickSite(contract.Home, bounty.MinDistance, bounty.MaxDistance, bounty.StationClearance) is not { } site)
                        continue;

                    if (!_encounters.TrySpawn(encounterProto, site, out var encounter, offBudget: true))
                        continue;

                    contract.Site = site;
                    contract.EncounterEntity = encounter;
                    return true;
                }

                return false;
            }
            case WGContractRecovery recovery:
            {
                if (LoadWreck(contract, recovery.MinDistance, recovery.MaxDistance, recovery.StationClearance) is not { } grid)
                    return false;

                if (FreeTile(grid) is not { } tile)
                {
                    DropWreck(contract);
                    return false;
                }

                Track(contract, Spawn(recovery.Item, tile));
                Infest(grid, recovery.Infestation);
                return true;
            }
            case WGContractTow tow:
            {
                if (LoadWreck(contract, tow.MinDistance, tow.MaxDistance, tow.StationClearance) is not { } grid)
                    return false;

                Infest(grid, tow.Infestation);
                return true;
            }
            case WGContractSurvey survey:
            {
                if (LoadWreck(contract, survey.MinDistance, survey.MaxDistance, survey.StationClearance) is not { } grid)
                    return false;

                var grids = LoadTwins(contract, grid, survey.Derelicts);
                PlaceAnomalies(contract, grids, survey.Anomalies);
                if (contract.Anomalies.Count < contract.Count)
                {
                    DropWreck(contract);
                    return false;
                }

                foreach (var derelict in grids)
                {
                    Infest(derelict, survey.Infestation);
                }

                return true;
            }
            case WGContractEscort escort:
            {
                if (contract.Encounter is not { } encounterId || !_proto.TryIndex(encounterId, out var encounterProto)
                    || contract.Destination is not { } destination
                    // Stops must be grids: a station entity fails the orders and the encounter removes itself.
                    || _station.GetLargestGrid(destination) is not { } stop)
                    return false;

                for (var attempt = 0; attempt < 3; attempt++)
                {
                    if (PickSite(contract.Home, escort.MinDistance, escort.MaxDistance, EscortClearance) is not { } site
                        || !_encounters.TrySpawn(encounterProto, site, out var encounter, stops: new[] { stop }, offBudget: true))
                        continue;

                    contract.Site = site;
                    contract.EncounterEntity = encounter;
                    return true;
                }

                return false;
            }
        }

        return TryStartOperation(contract, proto.Objective, board) ?? false;
    }

    private void Track(WGContract contract, EntityUid item)
    {
        EnsureComp<WGContractItemComponent>(item).Contract = contract.Id;
        contract.Items.Add(item);
    }

    /// <summary>Spawns all packages of a courier contract atomically; deletes any partial spawns if the floor runs out of space.</summary>
    private bool TrySpawnCourierCargo(WGContract contract, WGContractCourier courier, Func<EntityCoordinates?> getCoords)
    {
        // Parcels share a tile; each freight crate takes the next clear one.
        // Spawn untracked first so rolling back a full floor never triggers OnItemShutdown.
        var spawned = new List<EntityUid>(contract.Count);
        for (var i = 0; i < contract.Count; i++)
        {
            if (getCoords() is not { } coords)
            {
                foreach (var item in spawned)
                {
                    QueueDel(item);
                }

                return false;
            }

            spawned.Add(Spawn(courier.Package, coords));
        }

        var destination = StationName(contract.Destination);
        foreach (var package in spawned)
        {
            Track(contract, package);
            _meta.SetEntityName(package, Loc.GetString("wg-contract-package-name", ("name", Name(package)),
                ("destination", destination)));
        }

        return true;
    }

    /// <summary>Loads a contract's wreck in open space near its contractor, named for the contract.</summary>
    private Entity<MapGridComponent>? LoadWreck(WGContract contract, float min, float max, float clearance)
    {
        if (contract.Wreck is not { } wreck || PickSite(contract.Home, min, max, clearance) is not { } site
            || !_mapLoader.TryLoadGrid(site.MapId, wreck, out var grid, offset: site.Position, rot: _random.NextAngle()))
            return null;

        contract.Site = site;
        contract.WreckGrid = grid.Value.Owner;
        _meta.SetEntityName(grid.Value.Owner, Loc.GetString("wg-contract-wreck-name", ("id", contract.Id)));
        return grid.Value;
    }

    /// <summary>Deletes a wreck loaded for a contract that could not start.</summary>
    private void DropWreck(WGContract contract)
    {
        if (contract.WreckGrid is { } wreck)
            QueueDel(wreck);

        foreach (var twin in contract.ExtraWrecks)
        {
            QueueDel(twin);
        }

        contract.WreckGrid = null;
        contract.ExtraWrecks.Clear();
        contract.Anomalies.Clear();
        contract.Targets.Clear();
    }

    /// <summary>Places hostile mobs on free tiles of a wreck.</summary>
    private void Infest(Entity<MapGridComponent> grid, List<WGContractSpawn> infestation)
    {
        foreach (var spawn in infestation)
        {
            var count = _random.Next(spawn.Count.X, Math.Max(spawn.Count.X, spawn.Count.Y) + 1);
            for (var i = 0; i < count && FreeTile(grid) is { } tile; i++)
            {
                Spawn(spawn.Entity, tile);
            }
        }
    }

    /// <summary>Metres between a towed derelict's hull and its destination station's largest grid, or null if either is gone.</summary>
    public float? TowGap(WGContract contract)
    {
        if (contract.WreckGrid is not { } wreck || TerminatingOrDeleted(wreck) || !TryComp<MapGridComponent>(wreck, out var wreckGrid)
            || contract.Destination is not { } destination || _station.GetLargestGrid(destination) is not { } station
            || !TryComp<MapGridComponent>(station, out var stationGrid)
            || Transform(wreck).MapID != Transform(station).MapID)
            return null;

        var a = _transform.GetWorldMatrix(wreck).TransformBox(wreckGrid.LocalAABB);
        var b = _transform.GetWorldMatrix(station).TransformBox(stationGrid.LocalAABB);
        var dx = Math.Max(0f, Math.Max(a.Left - b.Right, b.Left - a.Right));
        var dy = Math.Max(0f, Math.Max(a.Bottom - b.Top, b.Bottom - a.Top));
        return MathF.Sqrt(dx * dx + dy * dy);
    }

    /// <summary>Records survey anomalies any anomaly scanner has scanned, telling the holder of each new one.</summary>
    private void UpdateSurvey(WGContract contract)
    {
        var scanners = EntityQueryEnumerator<AnomalyScannerComponent>();
        while (scanners.MoveNext(out _, out var scanner))
        {
            if (scanner.ScannedAnomaly is not { } anomaly || !contract.Anomalies.Contains(anomaly) || !contract.Scanned.Add(anomaly))
                continue;

            _dirty = true;
            if (contract.Scanned.Count < contract.Count && contract.User is { } user)
            {
                Tell(new WGContractHolder(user, contract.Character), Loc.GetString("wg-contract-anomaly-surveyed",
                    ("title", Title(contract)), ("done", contract.Scanned.Count), ("count", contract.Count)));
            }
        }
    }

    /// <summary>Checks a live contract's objective and completes it once done.</summary>
    private void CheckObjective(WGContract contract)
    {
        var proto = _proto.Index(contract.Prototype);
        switch (proto.Objective)
        {
            case WGContractCourier:
                if (contract.PendingPickup)
                {
                    if (contract.Origin is not { } origin || TerminatingOrDeleted(origin) || !HasPickupConsole(origin))
                        FallbackPickupFromLostConsole(contract);
                    break;
                }

                foreach (var item in contract.Items)
                {
                    if (TerminatingOrDeleted(item) || !TryComp<WGContractItemComponent>(item, out var comp) || comp.Delivered
                        || !OnStation(item, contract.Destination))
                        continue;

                    comp.Delivered = true;
                    contract.Delivered++;
                    QueueDel(item);
                    _dirty = true;
                    if (contract.Delivered < contract.Count && contract.User is { } user)
                    {
                        Tell(new WGContractHolder(user, contract.Character), Loc.GetString("wg-contract-package-delivered",
                            ("title", Title(contract)), ("done", contract.Delivered), ("count", contract.Count)));
                    }
                }

                if (contract.Delivered >= contract.Count)
                    Complete(contract);
                break;
            case WGContractSupply:
                if (contract.Items.FirstOrDefault() is { Valid: true } crate && Delivers(contract, crate))
                    Complete(contract);
                break;
            case WGContractBounty:
                if (contract.EncounterEntity is not { } encounter || TerminatingOrDeleted(encounter))
                    Void(contract, "wg-contract-reason-target-gone");
                break;
            case WGContractRecovery:
                if (contract.Items.FirstOrDefault() is { Valid: true } recovered && !TerminatingOrDeleted(recovered)
                    && OnStation(recovered, contract.Destination))
                    Complete(contract);
                break;
            case WGContractTow tow:
                if (contract.WreckGrid is not { } towed || TerminatingOrDeleted(towed))
                    Fail(contract, "wg-contract-reason-hull-lost");
                else if (TowGap(contract) is { } gap && gap <= tow.Range)
                {
                    // The contractor takes the hull: gone once no one is aboard.
                    _departures[towed] = _timing.CurTime;
                    Complete(contract);
                }
                break;
            default:
                CheckOperation(contract, proto.Objective);
                break;
            case WGContractSurvey:
                UpdateSurvey(contract);
                if (contract.Scanned.Count >= contract.Count)
                    Complete(contract);
                else if (contract.Anomalies.Any(a => !contract.Scanned.Contains(a) && TerminatingOrDeleted(a)))
                    Fail(contract, "wg-contract-reason-anomaly-collapsed");
                break;
            case WGContractEscort escort:
                if (contract.EncounterEntity is not { } run || TerminatingOrDeleted(run))
                    Void(contract, "wg-contract-reason-target-gone");
                else if (EscortedShip(contract, escort) is not { } ship || TerminatingOrDeleted(ship.Grid))
                    Fail(contract, "wg-contract-reason-escort-lost");
                else if (_encounters.HasFlownOrders(ship)) // Forge-Change: was ship.Flown, never set once raiders were beaten
                    Complete(contract);
                break;
        }
    }

    /// <summary>The ship an escort contract protects, if its encounter is still running.</summary>
    private Encounters.Components.WGEncounterShipState? EscortedShip(WGContract contract, WGContractEscort escort)
    {
        return contract.EncounterEntity is { } encounter && TryComp<Encounters.Components.WGEncounterComponent>(encounter, out var comp)
               && comp.Ships.TryGetValue(escort.Ship, out var ship)
            ? ship
            : null;
    }

    /// <summary>Whether a supply crate is closed on its station with the whole manifest inside.</summary>
    private bool Delivers(WGContract contract, EntityUid crate)
    {
        if (TerminatingOrDeleted(crate) || !TryComp<EntityStorageComponent>(crate, out var storage) || storage.Open
            || !OnStation(crate, contract.Destination))
            return false;

        var have = Packed(contract, crate);
        return contract.Goods.Select((line, i) => have[i] >= line.Count).All(met => met);
    }

    /// <summary>Takes back what a contract put in the world once it ends.</summary>
    private void Cleanup(WGContract contract)
    {
        var proto = _proto.Index(contract.Prototype);
        foreach (var item in contract.Items)
        {
            if (TerminatingOrDeleted(item) || !TryComp<WGContractItemComponent>(item, out var comp))
                continue;

            comp.Delivered = true;
            // An undelivered supply crate is the holder's to keep.
            if (proto.Objective is WGContractSupply && contract.Status != WGContractStatus.Completed)
            {
                RemComp<WGContractItemComponent>(item);
                _meta.SetEntityName(item, Loc.GetString("wg-contract-crate-void-name"));
                continue;
            }

            QueueDel(item);
        }

        contract.PendingPickup = false;
        contract.Items.Clear();
        contract.Anomalies.Clear();
        ClearMarkers(contract);
        foreach (var twin in contract.ExtraWrecks)
        {
            if (!TerminatingOrDeleted(twin) && !PlayerNear(twin, WreckKeepRange))
                QueueDel(twin);
        }

        if (contract.WreckGrid is { } wreck && !TerminatingOrDeleted(wreck) && !PlayerNear(wreck, WreckKeepRange))
            QueueDel(wreck);
    }

    private void OnItemShutdown(Entity<WGContractItemComponent> ent, ref ComponentShutdown args)
    {
        if (ent.Comp.Delivered || !_contracts.TryGetValue(ent.Comp.Contract, out var contract)
            || contract.Status != WGContractStatus.Active)
            return;

        contract.Items.Remove(ent);
        Fail(contract, "wg-contract-reason-lost");
    }

    private void OnItemExamined(Entity<WGContractItemComponent> ent, ref ExaminedEvent args)
    {
        if (!_contracts.TryGetValue(ent.Comp.Contract, out var contract) || contract.Status != WGContractStatus.Active)
            return;

        using (args.PushGroup(nameof(WGContractItemComponent)))
        {
            args.PushMarkup(Loc.GetString("wg-contract-item-examine", ("id", contract.Id), ("title", Title(contract)),
                ("destination", StationName(contract.Destination)), ("holder", contract.Character)));
            if (_proto.Index(contract.Prototype).Objective is not WGContractSupply supply)
                return;

            var have = Packed(contract, ent);
            for (var i = 0; i < contract.Goods.Count; i++)
            {
                var (line, count) = contract.Goods[i];
                args.PushMarkup(Loc.GetString("wg-contract-crate-line", ("name", LineName(contract, supply.Goods[line])), // Forge-Change
                    ("have", Math.Min(have[i], count)), ("count", count), ("done", have[i] >= count)));
            }
        }
    }

    /// <summary>A supply crate closed on its station says what it still lacks, or is taken.</summary>
    private void OnCrateClosed(Entity<WGContractItemComponent> ent, ref StorageAfterCloseEvent args)
    {
        if (!_contracts.TryGetValue(ent.Comp.Contract, out var contract) || contract.Status != WGContractStatus.Active
            || _proto.Index(contract.Prototype).Objective is not WGContractSupply supply
            || !OnStation(ent, contract.Destination))
            return;

        if (Delivers(contract, ent))
        {
            Complete(contract);
            return;
        }

        var have = Packed(contract, ent);
        var missing = contract.Goods
            .Select((line, i) => (line, have: have[i]))
            .Where(entry => entry.have < entry.line.Count)
            .Select(entry => Loc.GetString("wg-contract-crate-missing-line", ("name", LineName(contract, supply.Goods[entry.line.Line])), // Forge-Change
                ("count", entry.line.Count - entry.have)));
        _popup.PopupEntity(Loc.GetString("wg-contract-crate-short", ("missing", string.Join(", ", missing))), ent);
    }

    private void OnEncounterResolved(ref WGEncounterResolvedEvent args)
    {
        var encounter = args.Encounter;
        var contract = _contracts.Values.FirstOrDefault(c => c.EncounterEntity == encounter && c.Status == WGContractStatus.Active);
        if (contract == null)
            return;

        if (_proto.Index(contract.Prototype).Objective is WGContractEscort escort)
        {
            if (args.Resolution == WGEncounterResolution.Ended)
                Void(contract, "wg-contract-reason-target-gone");
            else if (EscortedShip(contract, escort) is { Flown: true } ship && !TerminatingOrDeleted(ship.Grid))
                Complete(contract);
            else if (args.Resolution is WGEncounterResolution.Destroyed or WGEncounterResolution.Expired)
                Fail(contract, "wg-contract-reason-escort-lost");
            return;
        }

        switch (args.Resolution)
        {
            case WGEncounterResolution.Destroyed:
                ClaimantsInterfered(contract, encounter);
                Complete(contract);
                break;
            case WGEncounterResolution.Expired:
            case WGEncounterResolution.Completed:
                Fail(contract, "wg-contract-reason-escaped");
                break;
            default:
                Void(contract, "wg-contract-reason-target-gone");
                break;
        }
    }

    /// <summary>Whether an entity is aboard one of a station's grids, carried or not.</summary>
    private bool OnStation(EntityUid uid, EntityUid? station)
    {
        return station != null && _station.GetOwningStation(uid) == station;
    }

    private bool PlayerNear(EntityUid uid, float range)
    {
        var at = _transform.GetMapCoordinates(uid);
        var players = EntityQueryEnumerator<ActorComponent, TransformComponent>();
        while (players.MoveNext(out var player, out _, out var xform))
        {
            if (xform.MapID == at.MapId && (_transform.GetWorldPosition(xform) - at.Position).Length() <= range)
                return true;
        }

        return false;
    }

    /// <summary>Open space at a distance from a station, clear of grids, stations and gravity wells.</summary>
    private MapCoordinates? PickSite(EntityUid station, float min, float max, float clearance)
    {
        if (_station.GetLargestGrid(station) is not { } grid)
            return null;

        var centre = _transform.GetMapCoordinates(grid);
        for (var attempt = 0; attempt < 40; attempt++)
        {
            var point = centre.Position + _random.NextAngle().ToVec() * _random.NextFloat(min, Math.Max(min, max));
            if (_scheduler.IsClearSpace(centre.MapId, point, SiteClearance, clearance))
                return new MapCoordinates(point, centre.MapId);
        }

        return null;
    }

    /// <summary>A random floor tile of a wreck with nothing solid on it, tables and machines included.</summary>
    private EntityCoordinates? FreeTile(Entity<MapGridComponent> grid)
    {
        var tiles = new List<Vector2i>();
        foreach (var tile in _map.GetAllTiles(grid, grid.Comp))
        {
            if (!_turf.IsSpace(tile) && !_turf.IsTileBlocked(grid, tile.GridIndices, CargoBlockers, grid.Comp))
                tiles.Add(tile.GridIndices);
        }

        return tiles.Count == 0 ? null : _map.GridTileToLocal(grid, grid.Comp, _random.Pick(tiles));
    }
}
