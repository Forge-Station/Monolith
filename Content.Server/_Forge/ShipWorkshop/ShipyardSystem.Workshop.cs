using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Numerics;
using Content.Server._Forge.Shipyard.Hangar;
using Content.Server._Forge.ShipWorkshop;
using Content.Server._Mono.ShipRepair;
using Content.Server.Chat.Managers;
using Content.Shared._Forge.CCVars;
using Content.Shared._Forge.ShipWorkshop;
using Content.Shared._Mono.ShipRepair.Components;
using Content.Shared._NF.Bank;
using Content.Shared._NF.Shipyard;
using Content.Shared._NF.Shipyard.Components;
using Content.Shared._NF.Shipyard.Prototypes;
using Content.Shared.Database;
using Content.Shared.Materials;
using Content.Shared.Weapons.Ranged.Components;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server._NF.Shipyard.Systems;

/// <summary>
/// Forge: the ship workshop. A player draws a hull or picks a ready ship's layout and pays its materials. The workshop
/// builds it on its own over time, and the finished ship waits in the account hangar of the shipyard consoles.
/// </summary>
public sealed partial class ShipyardSystem
{
    [Dependency] private ShipDesignStorageSystem _designStorage = default!;
    [Dependency] private ShipRepairSystem _workshopRepair = default!;
    [Dependency] private ShipWorkshopMaterialSystem _workshopMaterials = default!;
    [Dependency] private ITileDefinitionManager _workshopTiles = default!;
    [Dependency] private IChatManager _workshopChat = default!;

    /// <summary>How often finished orders are looked for.</summary>
    private static readonly TimeSpan WorkshopCheckInterval = TimeSpan.FromSeconds(2);

    /// <summary>When each known order is ready, in UTC. An order of an earlier server run joins once its owner opens a console.</summary>
    private readonly Dictionary<NetUserId, DateTime> _workshopOrders = new();

    private TimeSpan _workshopNextCheck;

    private void InitializeWorkshop()
    {
        SubscribeLocalEvent<ShipWorkshopConsoleComponent, ShipWorkshopRefreshMessage>(OnWorkshopRefresh);
        SubscribeLocalEvent<ShipWorkshopConsoleComponent, ShipWorkshopHelpMessage>(OnWorkshopHelp);
        SubscribeLocalEvent<ShipWorkshopConsoleComponent, ShipWorkshopWithdrawMessage>(OnWorkshopWithdraw);
        SubscribeLocalEvent<ShipWorkshopConsoleComponent, ShipWorkshopSaveMessage>(OnWorkshopSave);
        SubscribeLocalEvent<ShipWorkshopConsoleComponent, ShipWorkshopDeleteMessage>(OnWorkshopDelete);
        SubscribeLocalEvent<ShipWorkshopConsoleComponent, ShipWorkshopBuildDesignMessage>(OnWorkshopBuildDesign);
        SubscribeLocalEvent<ShipWorkshopConsoleComponent, ShipWorkshopBuildBlueprintMessage>(OnWorkshopBuildBlueprint);
        SubscribeLocalEvent<ShipWorkshopConsoleComponent, ShipWorkshopCancelMessage>(OnWorkshopCancel);
        SubscribeLocalEvent<ShipWorkshopMaterialsChangedEvent>(OnWorkshopMaterialsChanged);
    }

    /// <summary>Shows freshly loaded sheets in the windows their owner has open.</summary>
    private void OnWorkshopMaterialsChanged(ref ShipWorkshopMaterialsChangedEvent args)
    {
        UpdateWorkshopWindows(args.User);
    }

    private void UpdateWorkshopWindows(NetUserId user)
    {
        if (!_player.TryGetSessionById(user, out var session) || session.AttachedEntity is not { } actor)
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
        if (!_configManager.GetCVar(ForgeCCVars.HangarEnabled))
        {
            ConsolePopup(player, Loc.GetString("ship-workshop-no-hangar"));
            return;
        }

        if (GetWorkshopOrder(session.UserId) != null)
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

        var seconds = GetBuildSeconds(tiles.Count + entities.Count);
        var order = new StoredBuild
        {
            Name = name,
            CharacterName = Name(player),
            Fee = fee,
            Bill = bill,
            BuildSeconds = seconds,
            ReadyAt = DateTime.UtcNow.AddSeconds(seconds),
            Tiles = tiles.Select(pair => new StoredBuildTile
            {
                X = pair.Key.X,
                Y = pair.Key.Y,
                Tile = _workshopTiles[pair.Value].ID,
            }).ToList(),
            Entities = entities.Select(entity => new StoredBuildEntity
            {
                Proto = entity.Proto.Id,
                X = entity.Position.X,
                Y = entity.Position.Y,
                Rotation = entity.Rotation.Theta,
            }).ToList(),
        };

        if (!_designStorage.TryStoreBuild(session.UserId, order))
        {
            _workshopMaterials.Add(session.UserId, bill);
            RefundHangarFee(player, fee);
            ConsolePopup(player, Loc.GetString("ship-workshop-blueprint-failed"));
            return;
        }

        _workshopOrders[session.UserId] = order.ReadyAt.Value;

        _adminLogger.Add(LogType.ShipYardUsage, LogImpact.Low,
            $"{ToPrettyString(player):actor} ordered the ship {name} via {ToPrettyString(console)}, ready in {seconds:F0} s");

        ConsolePopup(player, Loc.GetString("ship-workshop-started",
            ("name", name),
            ("minutes", (int) Math.Ceiling(seconds / 60))));
        SendWorkshopState(console, player);
    }

    /// <summary>How long the workshop builds a layout of this many tiles and entities.</summary>
    public float GetBuildSeconds(int parts)
    {
        var min = Math.Max(0f, _configManager.GetCVar(ForgeCCVars.WorkshopBuildTimeMin));
        var max = Math.Max(min, _configManager.GetCVar(ForgeCCVars.WorkshopBuildTimeMax));
        return Math.Clamp(parts * _configManager.GetCVar(ForgeCCVars.WorkshopBuildTimePerPart), min, max);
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

    #endregion

    #region Orders

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_timing.RealTime < _workshopNextCheck)
            return;

        _workshopNextCheck = _timing.RealTime + WorkshopCheckInterval;
        foreach (var (user, readyAt) in _workshopOrders.ToArray())
        {
            if (readyAt <= DateTime.UtcNow)
                TryDeliverWorkshopOrder(user);
        }
    }

    /// <summary>The account's order, if it has one that is not in the hangar yet.</summary>
    private StoredBuild? GetWorkshopOrder(NetUserId user)
    {
        if (_designStorage.GetBuild(user) is not { } order)
        {
            _workshopOrders.Remove(user);
            return null;
        }

        // A hull put away unfinished back when crews built by hand. It is paid for, so the workshop finishes it.
        if (order.ReadyAt == null)
        {
            order.BuildSeconds = GetBuildSeconds(order.Tiles.Count + order.Entities.Count);
            order.ReadyAt = DateTime.UtcNow.AddSeconds(order.BuildSeconds);
            _designStorage.TryStoreBuild(user, order, overwrite: true);
        }

        _workshopOrders[user] = order.ReadyAt.Value;
        return order;
    }

    private bool IsHangarFull(NetUserId user)
    {
        return _hangarStorage.GetVessels(user).Count >= GetHangarMaxSlots(user);
    }

    /// <summary>Moves a finished order into the account hangar. It waits while the hangar has no free slot.</summary>
    public bool TryDeliverWorkshopOrder(NetUserId user)
    {
        if (!_configManager.GetCVar(ForgeCCVars.HangarEnabled) ||
            IsHangarFull(user) ||
            GetWorkshopOrder(user) is not { } order ||
            order.ReadyAt > DateTime.UtcNow)
        {
            return false;
        }

        if (!TryBuildShip(order, out var gridYaml))
        {
            // Not tried again until the owner looks at a console, where the order can be cancelled.
            _workshopOrders.Remove(user);
            Log.Error($"The workshop could not build {order.Name} of {user}.");
            return false;
        }

        // The order goes first: left behind, it would be delivered again and again.
        if (!_designStorage.RemoveBuild(user))
        {
            _workshopOrders.Remove(user);
            return false;
        }

        var entry = new HangarVesselEntry
        {
            Id = Guid.NewGuid(),
            Name = order.Name,
            CharacterName = order.CharacterName,
            StoredAt = DateTime.UtcNow,
        };

        _workshopOrders.Remove(user);
        if (!_hangarStorage.TryStore(user, entry, gridYaml))
        {
            _designStorage.TryStoreBuild(user, order);
            return false;
        }

        _adminLogger.Add(LogType.ShipYardUsage, LogImpact.Low,
            $"The workshop finished {order.Name} of {user}, hangar vessel {entry.Id}");

        if (_player.TryGetSessionById(user, out var session))
            _workshopChat.DispatchServerMessage(session, Loc.GetString("ship-workshop-ready", ("name", order.Name)));

        UpdateWorkshopWindows(user);
        return true;
    }

    /// <summary>Puts the whole ship together on the shipyard's staging map and saves it as the hangar keeps ships.</summary>
    private bool TryBuildShip(StoredBuild order, [NotNullWhen(true)] out string? gridYaml)
    {
        gridYaml = null;
        SetupShipyardIfNeeded();
        if (ShipyardMap == null)
            return false;

        // A tile or entity removed from the game since the order drops out of the plan.
        var tiles = new List<(Vector2i, Tile)>();
        foreach (var tile in order.Tiles)
        {
            if (_workshopTiles.TryGetDefinition(tile.Tile, out var definition))
                tiles.Add((new Vector2i(tile.X, tile.Y), new Tile(definition.TileId)));
        }

        if (tiles.Count == 0)
            return false;

        var grid = _map.CreateGridEntity(ShipyardMap.Value);
        _transform.SetWorldPosition(grid.Owner, new Vector2(500f + _shuttleIndex, 1f));
        // All at once: laid one by one, tiles not yet joined would split off.
        _map.SetTiles(grid.Owner, grid.Comp, tiles);
        _shuttleIndex += grid.Comp.LocalAABB.Width + ShuttleSpawnBuffer;
        _metaData.SetEntityName(grid.Owner, order.Name);

        foreach (var entity in order.Entities)
        {
            if (!_prototypeManager.HasIndex<EntityPrototype>(entity.Proto))
                continue;

            var spawned = SpawnAtPosition(entity.Proto, new EntityCoordinates(grid.Owner, new Vector2(entity.X, entity.Y)));
            _transform.SetLocalRotation(spawned, new Angle(entity.Rotation));
        }

        _shuttle.Enable(grid.Owner);
        EnsureComp<ForgeSelfBuiltShipComponent>(grid.Owner);

        var saved = TrySaveShip(grid.Owner, out gridYaml);
        QueueDel(grid.Owner);
        return saved;
    }

    /// <summary>Gives up an order that is not in the hangar yet: everything paid comes back.</summary>
    private void OnWorkshopCancel(EntityUid uid, ShipWorkshopConsoleComponent component, ShipWorkshopCancelMessage args)
    {
        var player = args.Actor;
        if (!TryGetWorkshopSession(player, out var session) ||
            GetWorkshopOrder(session.UserId) is not { } order ||
            !_designStorage.RemoveBuild(session.UserId))
        {
            return;
        }

        _workshopOrders.Remove(session.UserId);
        _workshopMaterials.Add(session.UserId, order.Bill);
        RefundHangarFee(player, order.Fee);

        _adminLogger.Add(LogType.ShipYardUsage, LogImpact.Low,
            $"{ToPrettyString(player):actor} cancelled the workshop order of {order.Name}");

        ConsolePopup(player, Loc.GetString("ship-workshop-cancelled", ("name", order.Name)));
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
        if (GetWorkshopOrder(session.UserId) is { ReadyAt: { } readyAt } order)
        {
            var remaining = (float) Math.Max(0, (readyAt - DateTime.UtcNow).TotalSeconds);
            site = new ShipWorkshopSite(order.Name, remaining, order.BuildSeconds, IsHangarFull(session.UserId));
        }

        _ui.ServerSendUiMessage(console,
            ShipWorkshopUiKey.Key,
            new ShipWorkshopStateMessage(
                _designStorage.GetDesigns(session.UserId),
                blueprints,
                site,
                _configManager.GetCVar(ForgeCCVars.WorkshopMaxSize),
                _configManager.GetCVar(ForgeCCVars.WorkshopMaxDesigns),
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
