using System.Linq;
using System.Numerics;
using Content.Server._Forge.ShipWorkshop;
using Content.Server._Mono.ShipRepair;
using Content.Server._Mono.Shipyard;
using Content.Shared._Forge.CCVars;
using Content.Shared._Forge.ShipWorkshop;
using Content.Shared._Mono.ShipRepair.Components;
using Content.Shared._NF.Bank;
using Content.Shared._NF.Shipyard;
using Content.Shared._NF.Shipyard.Components;
using Content.Shared._NF.Shipyard.Prototypes;
using Content.Shared.Database;
using Content.Shared.Materials;
using Content.Shared.Mobs.Components;
using Content.Shared.Weapons.Ranged.Components;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server._NF.Shipyard.Systems;

/// <summary>
/// Forge: the ship workshop. A player draws a hull or picks a ready ship's layout, pays its materials, and gets a
/// keel with the layout as its repair snapshot. The crew builds it with repair tools; then it is commissioned.
/// </summary>
public sealed partial class ShipyardSystem
{
    [Dependency] private ShipDesignStorageSystem _designStorage = default!;
    [Dependency] private ShipRepairSystem _workshopRepair = default!;
    [Dependency] private ShipWorkshopMaterialSystem _workshopMaterials = default!;
    [Dependency] private ITileDefinitionManager _workshopTiles = default!;

    /// <summary>Free space kept between a new keel and whatever is around it.</summary>
    private const float WorkshopSpawnGap = 15f;

    private void InitializeWorkshop()
    {
        SubscribeLocalEvent<ShipWorkshopConsoleComponent, ShipWorkshopRefreshMessage>(OnWorkshopRefresh);
        SubscribeLocalEvent<ShipWorkshopConsoleComponent, ShipWorkshopHelpMessage>(OnWorkshopHelp);
        SubscribeLocalEvent<ShipWorkshopConsoleComponent, ShipWorkshopWithdrawMessage>(OnWorkshopWithdraw);
        SubscribeLocalEvent<ShipWorkshopConsoleComponent, ShipWorkshopSaveMessage>(OnWorkshopSave);
        SubscribeLocalEvent<ShipWorkshopConsoleComponent, ShipWorkshopDeleteMessage>(OnWorkshopDelete);
        SubscribeLocalEvent<ShipWorkshopConsoleComponent, ShipWorkshopBuildDesignMessage>(OnWorkshopBuildDesign);
        SubscribeLocalEvent<ShipWorkshopConsoleComponent, ShipWorkshopBuildBlueprintMessage>(OnWorkshopBuildBlueprint);
        SubscribeLocalEvent<ShipWorkshopConsoleComponent, ShipWorkshopCommissionMessage>(OnWorkshopCommission);
        SubscribeLocalEvent<ShipWorkshopConsoleComponent, ShipWorkshopCancelMessage>(OnWorkshopCancel);
        SubscribeLocalEvent<ShipWorkshopConsoleComponent, ShipWorkshopStoreMessage>(OnWorkshopStore);
        SubscribeLocalEvent<ShipWorkshopConsoleComponent, ShipWorkshopRetrieveMessage>(OnWorkshopRetrieve);
        SubscribeLocalEvent<ShipWorkshopMaterialsChangedEvent>(OnWorkshopMaterialsChanged);
    }

    /// <summary>Shows freshly loaded sheets in the windows their owner has open.</summary>
    private void OnWorkshopMaterialsChanged(ref ShipWorkshopMaterialsChangedEvent args)
    {
        if (!_player.TryGetSessionById(args.User, out var session) || session.AttachedEntity is not { } actor)
            return;

        var consoles = EntityQueryEnumerator<ShipWorkshopConsoleComponent>();
        while (consoles.MoveNext(out var console, out _))
        {
            if (_ui.IsUiOpen(console, ShipWorkshopUiKey.Key, actor))
                SendWorkshopState(console, actor);
        }
    }

    #region Designs

    private void OnWorkshopRefresh(EntityUid uid, ShipWorkshopConsoleComponent component, ShipWorkshopRefreshMessage args)
    {
        SendWorkshopState(uid, args.Actor);
    }

    private void OnWorkshopHelp(EntityUid uid, ShipWorkshopConsoleComponent component, ShipWorkshopHelpMessage args)
    {
        if (!TryGetWorkshopSession(args.Actor, out var session))
            return;

        _workshopMaterials.SetHelping(session.UserId, args.Target is { } target ? new NetUserId(target) : null);
        SendWorkshopState(uid, args.Actor);
    }

    private void OnWorkshopWithdraw(EntityUid uid, ShipWorkshopConsoleComponent component, ShipWorkshopWithdrawMessage args)
    {
        if (!TryGetWorkshopSession(args.Actor, out var session))
            return;

        if (_workshopMaterials.GetStorage((uid, component)) is not { } storage)
        {
            ConsolePopup(args.Actor, Loc.GetString("ship-workshop-storage-missing"));
            return;
        }

        _workshopMaterials.Withdraw(session.UserId, Transform(storage).Coordinates);
        SendWorkshopState(uid, args.Actor);
    }

    private void OnWorkshopSave(EntityUid uid, ShipWorkshopConsoleComponent component, ShipWorkshopSaveMessage args)
    {
        if (!TryGetWorkshopSession(args.Actor, out var session))
            return;

        // An unfinished drawing may be saved; only its size and parts are checked.
        if (!IsDesignWellFormed(args.Design))
        {
            ConsolePopup(args.Actor, Loc.GetString("ship-workshop-invalid"));
            return;
        }

        var max = _configManager.GetCVar(ForgeCCVars.WorkshopMaxDesigns);
        ConsolePopup(args.Actor, Loc.GetString(_designStorage.TrySave(session.UserId, args.Design, max)
            ? "ship-workshop-saved"
            : "ship-workshop-save-failed", ("max", max)));
        SendWorkshopState(uid, args.Actor);
    }

    private void OnWorkshopDelete(EntityUid uid, ShipWorkshopConsoleComponent component, ShipWorkshopDeleteMessage args)
    {
        if (TryGetWorkshopSession(args.Actor, out var session) && _designStorage.TryDelete(session.UserId, args.Name))
            SendWorkshopState(uid, args.Actor);
    }

    private bool IsDesignWellFormed(ShipDesign design)
    {
        var size = _configManager.GetCVar(ForgeCCVars.WorkshopMaxSize);
        if (string.IsNullOrWhiteSpace(design.Name) ||
            design.Name.Length > ShipDesign.MaxNameLength ||
            design.Cells.Count > size * size * 4)
        {
            return false;
        }

        var slots = new HashSet<(byte, byte, ShipPartLayer, string)>();
        var counts = new Dictionary<string, int>();
        foreach (var cell in design.Cells)
        {
            if (cell.X >= size || cell.Y >= size || cell.Rotation > 3 ||
                !_prototypeManager.TryIndex<ShipPartPrototype>(cell.Part, out var part))
            {
                return false;
            }

            var cable = part.Layer == ShipPartLayer.Wiring ? part.ID : string.Empty;
            if (!slots.Add((cell.X, cell.Y, part.Layer, cable)))
                return false;

            counts[part.ID] = counts.GetValueOrDefault(part.ID) + 1;
            if (part.Max > 0 && counts[part.ID] > part.Max)
                return false;
        }

        return true;
    }

    #endregion

    #region Construction

    private void OnWorkshopBuildDesign(EntityUid uid, ShipWorkshopConsoleComponent component, ShipWorkshopBuildDesignMessage args)
    {
        if (!TryGetWorkshopSession(args.Actor, out var session))
            return;

        if (!IsDesignWellFormed(args.Design))
        {
            ConsolePopup(args.Actor, Loc.GetString("ship-workshop-invalid"));
            return;
        }

        var tiles = new Dictionary<Vector2i, int>();
        var entities = new List<ShipLayoutEntity>();
        foreach (var cell in args.Design.Cells)
        {
            var part = _prototypeManager.Index<ShipPartPrototype>(cell.Part);
            var indices = new Vector2i(cell.X, cell.Y);
            if (part.Tile != null)
                tiles[indices] = _workshopTiles[part.Tile].TileId;
            else if (part.Entity is { } entity)
                entities.Add(new ShipLayoutEntity(entity, new Vector2(cell.X + 0.5f, cell.Y + 0.5f), Angle.FromDegrees(cell.Rotation * 90)));
        }

        // Every entity needs floor under it, and a hull in pieces would split apart.
        if (tiles.Count == 0 ||
            entities.Any(e => !tiles.ContainsKey(new Vector2i((int) e.Position.X, (int) e.Position.Y))))
        {
            ConsolePopup(args.Actor, Loc.GetString("ship-workshop-no-floor"));
            return;
        }

        if (!IsHullConnected(tiles))
        {
            ConsolePopup(args.Actor, Loc.GetString("ship-workshop-disconnected"));
            return;
        }

        StartConstruction(uid, args.Actor, session, args.Design.Name, tiles, entities, 0);
    }

    private void OnWorkshopBuildBlueprint(EntityUid uid, ShipWorkshopConsoleComponent component, ShipWorkshopBuildBlueprintMessage args)
    {
        if (!TryGetWorkshopSession(args.Actor, out var session) ||
            !_prototypeManager.TryIndex<VesselPrototype>(args.VesselId, out var vessel) ||
            !IsBlueprintVessel(vessel))
        {
            return;
        }

        if (!TryAddShuttle(vessel.ShuttlePath, out var template))
        {
            ConsolePopup(args.Actor, Loc.GetString("ship-workshop-blueprint-failed"));
            return;
        }

        var tiles = new Dictionary<Vector2i, int>();
        var entities = new List<ShipLayoutEntity>();
        _workshopRepair.GenerateRepairData(template.Value);
        _workshopRepair.GetLayout(template.Value, tiles, entities);
        QueueDel(template.Value);

        // Weapons are bought on their own, never through a blueprint.
        entities.RemoveAll(e => !_prototypeManager.TryIndex(e.Proto, out var proto) ||
                                proto.TryGetComponent<GunComponent>(out _, EntityManager.ComponentFactory));

        if (tiles.Count == 0)
        {
            ConsolePopup(args.Actor, Loc.GetString("ship-workshop-blueprint-failed"));
            return;
        }

        StartConstruction(uid, args.Actor, session, vessel.Name, tiles, entities, GetBlueprintFee(vessel));
    }

    private void StartConstruction(
        EntityUid console,
        EntityUid player,
        ICommonSession session,
        string name,
        Dictionary<Vector2i, int> tiles,
        List<ShipLayoutEntity> entities,
        int fee)
    {
        if (TryGetConstruction(session.UserId, out _))
        {
            ConsolePopup(player, Loc.GetString("ship-workshop-already-building"));
            return;
        }

        if (!HasWorkshopStorage(console))
        {
            ConsolePopup(player, Loc.GetString("ship-workshop-storage-missing"));
            return;
        }

        var bill = GetLayoutBill(tiles, entities);
        var balance = _workshopMaterials.GetBalance(session.UserId);
        var missing = bill
            .Select(pair => (pair.Key, Lack: pair.Value - balance.GetValueOrDefault(pair.Key)))
            .Where(pair => pair.Lack > 0)
            .Select(pair => $"{Loc.GetString(_prototypeManager.Index<MaterialPrototype>(pair.Key).Name)}: {(pair.Lack + 99) / 100}")
            .ToList();

        if (missing.Count > 0)
        {
            ConsolePopup(player, Loc.GetString("ship-workshop-no-materials", ("materials", string.Join(", ", missing))));
            return;
        }

        if (!TryFindKeelPosition(console, tiles, out var mapId, out var position))
        {
            ConsolePopup(player, Loc.GetString("ship-workshop-no-space"));
            return;
        }

        if (fee > 0 && (!_bank.TryGetBalance(player, out var money) || money < fee || !_bank.TryBankWithdraw(player, fee)))
        {
            ConsolePopup(player, Loc.GetString("ship-workshop-no-funds", ("cost", BankSystemExtensions.ToSpesoString(fee))));
            return;
        }

        if (!_workshopMaterials.TryTake(session.UserId, bill))
        {
            RefundHangarFee(player, fee);
            return;
        }

        // The keel is the one tile the crew builds outward from: the closest to the middle of the hull.
        var center = tiles.Keys.Aggregate(Vector2.Zero, (sum, tile) => sum + tile) / tiles.Count;
        var keel = tiles.Keys.MinBy(tile => (tile - center).LengthSquared());

        var grid = CreateHull(mapId, position, session.UserId, name, tiles, entities, new[] { keel }, fee, bill);

        _adminLogger.Add(LogType.ShipYardUsage, LogImpact.Low,
            $"{ToPrettyString(player):actor} started building {name} ({ToPrettyString(grid.Owner)}) via {ToPrettyString(console)}");

        EntityManager.System<ShipyardDirectionSystem>().SendShipDirectionMessage(player, grid.Owner);
        ConsolePopup(player, Loc.GetString("ship-workshop-started", ("name", name)));
        SendWorkshopState(console, player);
    }

    /// <summary>A still hull with the layout as its snapshot and only <paramref name="laid"/> of its tiles.</summary>
    private Entity<MapGridComponent> CreateHull(
        MapId mapId,
        Vector2 position,
        NetUserId user,
        string name,
        Dictionary<Vector2i, int> tiles,
        List<ShipLayoutEntity> entities,
        IEnumerable<Vector2i> laid,
        int fee,
        Dictionary<string, int> bill)
    {
        var grid = _map.CreateGridEntity(mapId);
        _transform.SetWorldPosition(grid.Owner, position);
        // All at once: laid one by one, tiles not yet joined would split off.
        _map.SetTiles(grid.Owner, grid.Comp, laid.Select(t => (t, new Tile(tiles[t]))).ToList());
        _workshopRepair.SetLayout(grid.Owner, tiles, entities);
        _shuttle.Disable(grid.Owner);
        _metaData.SetEntityName(grid.Owner, name);

        var construction = EnsureComp<ForgeShipConstructionComponent>(grid.Owner);
        construction.Builder = user.UserId;
        construction.Name = name;
        construction.Fee = fee;
        construction.Bill = bill;
        return grid;
    }

    /// <summary>Material units a layout costs: the price of its part, or a price by repair effort for the rest.</summary>
    private Dictionary<string, int> GetLayoutBill(Dictionary<Vector2i, int> tiles, List<ShipLayoutEntity> entities)
    {
        var byTile = new Dictionary<int, ShipPartPrototype>();
        var byEntity = new Dictionary<EntProtoId, ShipPartPrototype>();
        foreach (var part in _prototypeManager.EnumeratePrototypes<ShipPartPrototype>())
        {
            if (part.Tile != null)
                byTile[_workshopTiles[part.Tile].TileId] = part;
            else if (part.Entity is { } entity)
                byEntity[entity] = part;
        }

        var bill = new Dictionary<string, int>();

        void Add(string material, int amount) => bill[material] = bill.GetValueOrDefault(material) + amount;

        foreach (var tile in tiles.Values)
        {
            if (byTile.TryGetValue(tile, out var part))
            {
                foreach (var (material, amount) in part.Materials)
                    Add(material, amount);
            }
            else
            {
                Add("Steel", 75);
            }
        }

        foreach (var entity in entities)
        {
            if (byEntity.TryGetValue(entity.Proto, out var part))
            {
                foreach (var (material, amount) in part.Materials)
                    Add(material, amount);
            }
            else if (_prototypeManager.TryIndex(entity.Proto, out var proto) &&
                     proto.TryGetComponent<ShipRepairableComponent>(out var repairable, EntityManager.ComponentFactory))
            {
                Add("Steel", 50 * Math.Max(1, repairable.RepairCost));
            }
        }

        return bill;
    }

    private static bool IsHullConnected(Dictionary<Vector2i, int> tiles)
    {
        var seen = new HashSet<Vector2i>();
        var open = new Stack<Vector2i>();
        open.Push(tiles.Keys.First());
        while (open.TryPop(out var tile))
        {
            if (!tiles.ContainsKey(tile) || !seen.Add(tile))
                continue;

            open.Push(tile + Vector2i.Up);
            open.Push(tile + Vector2i.Down);
            open.Push(tile + Vector2i.Left);
            open.Push(tile + Vector2i.Right);
        }

        return seen.Count == tiles.Count;
    }

    /// <summary>A free spot beside the console's grid for the whole finished hull.</summary>
    private bool TryFindKeelPosition(EntityUid console, Dictionary<Vector2i, int> tiles, out MapId mapId, out Vector2 position)
    {
        position = default;
        var xform = Transform(console);
        mapId = xform.MapID;
        if (xform.GridUid is not { } stationGrid || !TryComp<MapGridComponent>(stationGrid, out var station))
            return false;

        var around = _transform.GetWorldMatrix(stationGrid).TransformBox(station.LocalAABB);
        var min = new Vector2(tiles.Keys.Min(t => t.X), tiles.Keys.Min(t => t.Y));
        var max = new Vector2(tiles.Keys.Max(t => t.X), tiles.Keys.Max(t => t.Y)) + Vector2.One;
        var size = max - min;

        var grids = new List<Entity<MapGridComponent>>();
        for (var ring = 1; ring <= 6; ring++)
        {
            var gap = WorkshopSpawnGap * ring;
            var corners = new[]
            {
                new Vector2(around.Right + gap, around.Center.Y - size.Y / 2),
                new Vector2(around.Center.X - size.X / 2, around.Top + gap),
                new Vector2(around.Left - gap - size.X, around.Center.Y - size.Y / 2),
                new Vector2(around.Center.X - size.X / 2, around.Bottom - gap - size.Y),
            };

            foreach (var corner in corners)
            {
                grids.Clear();
                var box = new Box2(corner, corner + size).Enlarged(3f);
                _map.FindGridsIntersecting(mapId, box, ref grids, true, false);
                if (grids.Count > 0)
                    continue;

                position = corner - min;
                return true;
            }
        }

        return false;
    }

    #endregion

    #region Commissioning

    private void OnWorkshopCommission(EntityUid uid, ShipWorkshopConsoleComponent component, ShipWorkshopCommissionMessage args)
    {
        var player = args.Actor;
        if (!TryGetWorkshopSession(player, out var session) ||
            !TryGetConstruction(session.UserId, out var site))
        {
            return;
        }

        var (built, total) = GetConstructionProgress(site);
        if (!IsBuiltEnough(built, total))
        {
            ConsolePopup(player, Loc.GetString("ship-workshop-unfinished"));
            return;
        }

        var name = args.Name.Trim();
        if (name.Length == 0 || name.Length > ShipDesign.MaxNameLength)
            name = site.Comp.Name;

        if (!_idSystem.TryFindIdCard(player, out var card))
        {
            ConsolePopup(player, Loc.GetString("shipyard-console-no-idcard"));
            return;
        }

        if (TryGetDeedShip(card, out _))
        {
            ConsolePopup(player, Loc.GetString("shipyard-hangar-active-vessel"));
            return;
        }

        // A deed whose ship is gone would block the new one.
        if (HasComp<ShuttleDeedComponent>(card))
            RemComp<ShuttleDeedComponent>(card);

        _shuttle.Enable(site);
        if (!TryAssignDeed(site, card, session, null, name))
        {
            _shuttle.Disable(site);
            ConsolePopup(player, Loc.GetString("ship-workshop-blueprint-failed"));
            return;
        }

        RemComp<ForgeShipConstructionComponent>(site);
        EnsureComp<ForgeSelfBuiltShipComponent>(site);

        _adminLogger.Add(LogType.ShipYardUsage, LogImpact.Low,
            $"{ToPrettyString(player):actor} commissioned self-built ship {name} ({ToPrettyString(site)})");

        ConsolePopup(player, Loc.GetString("ship-workshop-commissioned", ("name", name)));
        SendWorkshopState(uid, player);
    }

    private void OnWorkshopCancel(EntityUid uid, ShipWorkshopConsoleComponent component, ShipWorkshopCancelMessage args)
    {
        var player = args.Actor;
        if (!TryGetWorkshopSession(player, out var session) ||
            !TryGetConstruction(session.UserId, out var site))
        {
            return;
        }

        var organic = FoundOrganics(site, GetEntityQuery<MobStateComponent>(), GetEntityQuery<TransformComponent>());
        if (organic != null)
        {
            ConsolePopup(player, Loc.GetString("shipyard-console-sale-organic-aboard", ("name", organic)));
            return;
        }

        // Everything comes back only while there is nothing but the keel.
        if (GetConstructionProgress(site).Built <= 1)
        {
            _workshopMaterials.Add(session.UserId, site.Comp.Bill);
            RefundHangarFee(player, site.Comp.Fee);
        }

        _adminLogger.Add(LogType.ShipYardUsage, LogImpact.Low,
            $"{ToPrettyString(player):actor} scrapped the unfinished ship {ToPrettyString(site)}");

        // The state is sent before the deletion lands, so the component goes first.
        var hull = site.Owner;
        RemComp<ForgeShipConstructionComponent>(hull);
        QueueDel(hull);
        SendWorkshopState(uid, player);
    }

    private bool TryGetConstruction(NetUserId user, out Entity<ForgeShipConstructionComponent> site)
    {
        var query = EntityQueryEnumerator<ForgeShipConstructionComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (comp.Builder != user.UserId || TerminatingOrDeleted(uid))
                continue;

            site = (uid, comp);
            return true;
        }

        site = default;
        return false;
    }

    /// <summary>How much of the snapshot stands on the hull, counting work done by hand too.</summary>
    private (int Built, int Total) GetConstructionProgress(EntityUid hull)
    {
        var tiles = new Dictionary<Vector2i, int>();
        var entities = new List<ShipLayoutEntity>();
        _workshopRepair.GetLayout(hull, tiles, entities);

        if (!TryComp<MapGridComponent>(hull, out var grid))
            return (0, tiles.Count + entities.Count);

        var built = tiles.Count(pair => _map.GetTileRef(hull, grid, pair.Key).Tile.TypeId == pair.Value);

        built += GetStandingEntities((hull, grid), entities).Count(standing => standing);
        return (built, tiles.Count + entities.Count);
    }

    /// <summary>For every entity of the layout, whether one like it is anchored on its tile.</summary>
    private bool[] GetStandingEntities(Entity<MapGridComponent> hull, List<ShipLayoutEntity> entities)
    {
        var standing = new Dictionary<(string, Vector2i), int>();
        var children = Transform(hull).ChildEnumerator;
        while (children.MoveNext(out var child))
        {
            var childXform = Transform(child);
            if (!childXform.Anchored || MetaData(child).EntityPrototype is not { } proto)
                continue;

            var key = (proto.ID, _map.LocalToTile(hull.Owner, hull.Comp, childXform.Coordinates));
            standing[key] = standing.GetValueOrDefault(key) + 1;
        }

        var result = new bool[entities.Count];
        for (var i = 0; i < entities.Count; i++)
        {
            var key = (entities[i].Proto.Id, TileAt(entities[i].Position));
            if (standing.GetValueOrDefault(key) <= 0)
                continue;

            standing[key]--;
            result[i] = true;
        }

        return result;
    }

    private static Vector2i TileAt(Vector2 position)
    {
        return new Vector2i((int) MathF.Floor(position.X), (int) MathF.Floor(position.Y));
    }

    private bool IsBuiltEnough(int built, int total)
    {
        return total > 0 && built >= total * _configManager.GetCVar(ForgeCCVars.WorkshopCommissionFraction);
    }

    #endregion

    #region Hangar

    /// <summary>
    /// Keeps the unfinished hull as its plan and what of it stands. Nothing else aboard is kept, so the free
    /// storage cannot carry goods between rounds.
    /// </summary>
    private void OnWorkshopStore(EntityUid uid, ShipWorkshopConsoleComponent component, ShipWorkshopStoreMessage args)
    {
        var player = args.Actor;
        if (!TryGetWorkshopSession(player, out var session) ||
            !TryGetConstruction(session.UserId, out var site) ||
            !TryComp<MapGridComponent>(site, out var grid))
        {
            return;
        }

        var organic = FoundOrganics(site, GetEntityQuery<MobStateComponent>(), GetEntityQuery<TransformComponent>());
        if (organic != null)
        {
            ConsolePopup(player, Loc.GetString("shipyard-console-sale-organic-aboard", ("name", organic)));
            return;
        }

        var tiles = new Dictionary<Vector2i, int>();
        var entities = new List<ShipLayoutEntity>();
        _workshopRepair.GetLayout(site, tiles, entities);
        var standing = GetStandingEntities((site.Owner, grid), entities);

        var build = new StoredBuild
        {
            Name = site.Comp.Name,
            Fee = site.Comp.Fee,
            Bill = site.Comp.Bill,
            Tiles = tiles.Select(pair => new StoredBuildTile
            {
                X = pair.Key.X,
                Y = pair.Key.Y,
                Tile = _workshopTiles[pair.Value].ID,
                Built = !_map.GetTileRef(site, grid, pair.Key).Tile.IsEmpty,
            }).ToList(),
            Entities = entities.Select((entity, i) => new StoredBuildEntity
            {
                Proto = entity.Proto.Id,
                X = entity.Position.X,
                Y = entity.Position.Y,
                Rotation = entity.Rotation.Theta,
                Built = standing[i],
            }).ToList(),
        };

        if (!_designStorage.TryStoreBuild(session.UserId, build))
        {
            ConsolePopup(player, Loc.GetString("ship-workshop-store-failed"));
            return;
        }

        _adminLogger.Add(LogType.ShipYardUsage, LogImpact.Low,
            $"{ToPrettyString(player):actor} put the unfinished ship {ToPrettyString(site)} into the hangar");

        var hull = site.Owner;
        RemComp<ForgeShipConstructionComponent>(hull);
        QueueDel(hull);
        ConsolePopup(player, Loc.GetString("ship-workshop-stored", ("name", build.Name)));
        SendWorkshopState(uid, player);
    }

    private void OnWorkshopRetrieve(EntityUid uid, ShipWorkshopConsoleComponent component, ShipWorkshopRetrieveMessage args)
    {
        var player = args.Actor;
        if (!TryGetWorkshopSession(player, out var session) ||
            _designStorage.GetBuild(session.UserId) is not { } build)
        {
            return;
        }

        if (TryGetConstruction(session.UserId, out _))
        {
            ConsolePopup(player, Loc.GetString("ship-workshop-already-building"));
            return;
        }

        // A tile or entity removed from the game since then drops out of the plan.
        var tiles = new Dictionary<Vector2i, int>();
        var laid = new List<Vector2i>();
        foreach (var tile in build.Tiles)
        {
            if (!_workshopTiles.TryGetDefinition(tile.Tile, out var definition))
                continue;

            var indices = new Vector2i(tile.X, tile.Y);
            tiles[indices] = definition.TileId;
            if (tile.Built)
                laid.Add(indices);
        }

        if (tiles.Count == 0)
        {
            ConsolePopup(player, Loc.GetString("ship-workshop-blueprint-failed"));
            return;
        }

        if (laid.Count == 0)
            laid.Add(tiles.Keys.First());

        if (!TryFindKeelPosition(uid, tiles, out var mapId, out var position))
        {
            ConsolePopup(player, Loc.GetString("ship-workshop-no-space"));
            return;
        }

        var kept = build.Entities.Where(e => _prototypeManager.HasIndex<EntityPrototype>(e.Proto)).ToList();
        var entities = kept
            .Select(e => new ShipLayoutEntity(e.Proto, new Vector2(e.X, e.Y), new Angle(e.Rotation)))
            .ToList();

        var grid = CreateHull(mapId, position, session.UserId, build.Name, tiles, entities, laid, build.Fee, build.Bill);
        foreach (var entity in kept.Where(e => e.Built))
        {
            var at = new Vector2(entity.X, entity.Y);
            var spawned = SpawnAtPosition(entity.Proto, new EntityCoordinates(grid.Owner, at));
            _transform.SetLocalRotation(spawned, new Angle(entity.Rotation));
        }

        _designStorage.RemoveBuild(session.UserId);

        _adminLogger.Add(LogType.ShipYardUsage, LogImpact.Low,
            $"{ToPrettyString(player):actor} took the unfinished ship {ToPrettyString(grid.Owner)} out of the hangar");

        EntityManager.System<ShipyardDirectionSystem>().SendShipDirectionMessage(player, grid.Owner);
        ConsolePopup(player, Loc.GetString("ship-workshop-retrieved", ("name", build.Name)));
        SendWorkshopState(uid, player);
    }

    #endregion

    #region State

    private bool TryGetWorkshopSession(EntityUid actor, out ICommonSession session)
    {
        session = default!;
        if (!_configManager.GetCVar(ForgeCCVars.WorkshopEnabled) || !TryGetHangarSession(actor, out var found))
            return false;

        session = found;
        return true;
    }

    private bool HasWorkshopStorage(EntityUid console)
    {
        return TryComp<ShipWorkshopConsoleComponent>(console, out var component) &&
               _workshopMaterials.GetStorage((console, component)) != null;
    }

    private bool IsBlueprintVessel(VesselPrototype vessel)
    {
        return vessel.Purchasable &&
               !vessel.SelfBuild &&
               vessel.Group == ShipyardConsoleUiKey.Shipyard &&
               string.IsNullOrEmpty(vessel.Access);
    }

    private int GetBlueprintFee(VesselPrototype vessel)
    {
        var fraction = Math.Max(0f, _configManager.GetCVar(ForgeCCVars.WorkshopBlueprintFee));
        return (int) Math.Min(int.MaxValue, Math.Ceiling(vessel.Price * (double) fraction));
    }

    private void SendWorkshopState(EntityUid console, EntityUid actor)
    {
        if (!TryGetWorkshopSession(actor, out var session))
            return;

        if (session.AttachedEntity is { } body)
            _workshopMaterials.Register(session.UserId, Name(body));

        var helping = _workshopMaterials.GetHelping(session.UserId);
        var blueprints = _prototypeManager.EnumeratePrototypes<VesselPrototype>()
            .Where(IsBlueprintVessel)
            .OrderBy(v => v.Price)
            .Select(v => new ShipWorkshopBlueprint(v.ID, v.Name, GetBlueprintFee(v)))
            .ToList();

        ShipWorkshopSite? site = null;
        if (TryGetConstruction(session.UserId, out var construction))
        {
            var (built, total) = GetConstructionProgress(construction);
            site = new ShipWorkshopSite(construction.Comp.Name, built, total, IsBuiltEnough(built, total));
        }

        _ui.ServerSendUiMessage(console,
            ShipWorkshopUiKey.Key,
            new ShipWorkshopStateMessage(
                _designStorage.GetDesigns(session.UserId),
                blueprints,
                site,
                _configManager.GetCVar(ForgeCCVars.WorkshopMaxSize),
                _configManager.GetCVar(ForgeCCVars.WorkshopMaxDesigns),
                _designStorage.GetBuild(session.UserId)?.Name,
                _workshopMaterials.GetBalance(session.UserId),
                _workshopMaterials.GetBuilders(session.UserId)
                    .Select(b => new ShipWorkshopBuilder(b.User.UserId, b.Name))
                    .ToList(),
                helping?.UserId,
                HasWorkshopStorage(console)),
            actor);
    }

    #endregion
}
