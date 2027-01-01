using System.Linq;
using Content.Server.Materials;
using Content.Server.Popups;
using Content.Shared.Examine;
using Content.Shared.GameTicking;
using Content.Shared.Interaction;
using Content.Shared.Materials;
using Content.Shared.Stacks;
using Robust.Server.Player;
using Robust.Shared.Map;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;

namespace Content.Server._Forge.ShipWorkshop;

/// <summary>
/// Building materials of the ship workshop. Sheets put into a workshop storage are credited to the player who put
/// them in, or to the builder that player chose to help. Balances last for the round.
/// </summary>
public sealed partial class ShipWorkshopMaterialSystem : EntitySystem
{
    [Dependency] private IPlayerManager _players = default!;
    [Dependency] private MaterialStorageSystem _materials = default!;
    [Dependency] private PopupSystem _popup = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    private readonly Dictionary<NetUserId, Dictionary<string, int>> _balances = new();
    private readonly Dictionary<NetUserId, NetUserId> _helping = new();

    /// <summary>Players who used a workshop this round, by character name: who can be helped.</summary>
    private readonly Dictionary<NetUserId, string> _builders = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ForgeWorkshopStorageComponent, InteractUsingEvent>(OnStorageInteractUsing);
        SubscribeLocalEvent<ForgeWorkshopStorageComponent, ExaminedEvent>(OnStorageExamined);
        SubscribeLocalEvent<ShipWorkshopConsoleComponent, InteractUsingEvent>(OnConsoleInteractUsing);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ =>
        {
            _balances.Clear();
            _helping.Clear();
            _builders.Clear();
        });
    }

    /// <summary>The material storage a console works with: the nearest one in reach on the same grid.</summary>
    public EntityUid? GetStorage(Entity<ShipWorkshopConsoleComponent> console)
    {
        var xform = Transform(console);
        if (xform.GridUid is not { } grid)
            return null;

        var from = _transform.GetWorldPosition(xform);
        EntityUid? nearest = null;
        var best = console.Comp.StorageRange;
        var query = EntityQueryEnumerator<ForgeWorkshopStorageComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out var storageXform))
        {
            if (storageXform.GridUid != grid || TerminatingOrDeleted(uid))
                continue;

            var distance = (_transform.GetWorldPosition(storageXform) - from).Length();
            if (distance > best)
                continue;

            best = distance;
            nearest = uid;
        }

        return nearest;
    }

    public void Register(NetUserId user, string characterName)
    {
        _builders[user] = characterName;
    }

    public IEnumerable<(NetUserId User, string Name)> GetBuilders(NetUserId except)
    {
        return _builders.Where(pair => pair.Key != except).Select(pair => (pair.Key, pair.Value));
    }

    public NetUserId? GetHelping(NetUserId user)
    {
        return _helping.TryGetValue(user, out var target) ? target : null;
    }

    public void SetHelping(NetUserId user, NetUserId? target)
    {
        if (target is { } builder && builder != user && _builders.ContainsKey(builder))
            _helping[user] = builder;
        else
            _helping.Remove(user);
    }

    public Dictionary<string, int> GetBalance(NetUserId user)
    {
        return _balances.TryGetValue(user, out var balance) ? new(balance) : new();
    }

    public void Add(NetUserId user, Dictionary<string, int> materials)
    {
        if (!_balances.TryGetValue(user, out var balance))
            _balances[user] = balance = new();

        foreach (var (material, amount) in materials)
            balance[material] = balance.GetValueOrDefault(material) + amount;
    }

    public bool TryTake(NetUserId user, Dictionary<string, int> materials)
    {
        var balance = GetBalance(user);
        if (materials.Any(pair => balance.GetValueOrDefault(pair.Key) < pair.Value))
            return false;

        foreach (var (material, amount) in materials)
            balance[material] -= amount;

        _balances[user] = balance;
        return true;
    }

    /// <summary>Gives a player's whole balance back as sheets. What does not make a whole sheet stays.</summary>
    public void Withdraw(NetUserId user, EntityCoordinates coordinates)
    {
        if (!_balances.Remove(user, out var balance))
            return;

        foreach (var (material, amount) in balance)
        {
            if (amount <= 0)
                continue;

            _materials.SpawnMultipleFromMaterial(amount, material, coordinates, out var rest);
            if (rest > 0)
                Add(user, new Dictionary<string, int> { [material] = rest });
        }
    }

    private void OnStorageInteractUsing(Entity<ForgeWorkshopStorageComponent> ent, ref InteractUsingEvent args)
    {
        args.Handled = args.Handled || TryDeposit(ent, args.User, args.Used);
    }

    /// <summary>Sheets put into the console go to its storage: that is where players look for a slot first.</summary>
    private void OnConsoleInteractUsing(Entity<ShipWorkshopConsoleComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled || !HasComp<MaterialComponent>(args.Used))
            return;

        args.Handled = true;
        if (GetStorage(ent) is { } storage)
            TryDeposit(storage, args.User, args.Used);
        else
            _popup.PopupEntity(Loc.GetString("ship-workshop-storage-missing"), ent, args.User);
    }

    private void OnStorageExamined(Entity<ForgeWorkshopStorageComponent> ent, ref ExaminedEvent args)
    {
        if (!args.IsInDetailsRange || !_players.TryGetSessionByEntity(args.Examiner, out var session))
            return;

        var sheets = GetBalance(session.UserId)
            .Where(pair => pair.Value > 0)
            .Select(pair => $"{MaterialName(pair.Key)}: {pair.Value / 100}")
            .ToList();

        args.PushMarkup(sheets.Count == 0
            ? Loc.GetString("ship-workshop-storage-examine-empty")
            : Loc.GetString("ship-workshop-storage-examine", ("materials", string.Join(", ", sheets))));
    }

    private string MaterialName(string id)
    {
        return _prototypes.TryIndex<MaterialPrototype>(id, out var material) ? Loc.GetString(material.Name) : id;
    }

    /// <summary>Credits a stack of sheets to the player, or to the builder they are helping.</summary>
    private bool TryDeposit(EntityUid storage, EntityUid user, EntityUid used)
    {
        if (!HasComp<MaterialComponent>(used) ||
            !TryComp<PhysicalCompositionComponent>(used, out var composition) ||
            !_players.TryGetSessionByEntity(user, out var session))
        {
            return false;
        }

        var count = TryComp<StackComponent>(used, out var stack) ? stack.Count : 1;
        var materials = composition.MaterialComposition.ToDictionary(pair => pair.Key.ToString(), pair => pair.Value * count);
        var target = GetHelping(session.UserId) ?? session.UserId;

        Add(target, materials);
        QueueDel(used);

        var ev = new ShipWorkshopMaterialsChangedEvent(target);
        RaiseLocalEvent(ref ev);

        var message = target == session.UserId
            ? Loc.GetString("ship-workshop-storage-added", ("count", count))
            : Loc.GetString("ship-workshop-storage-added-for", ("count", count), ("name", _builders.GetValueOrDefault(target, "?")));
        _popup.PopupEntity(message, storage, user);
        return true;
    }
}
