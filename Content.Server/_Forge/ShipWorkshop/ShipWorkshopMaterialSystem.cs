using System.Linq;
using Content.Server.Materials;
using Content.Server.Popups;
using Content.Shared.GameTicking;
using Content.Shared.Interaction;
using Content.Shared.Materials;
using Content.Shared.Stacks;
using Robust.Server.Player;
using Robust.Shared.Map;
using Robust.Shared.Network;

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

    private readonly Dictionary<NetUserId, Dictionary<string, int>> _balances = new();
    private readonly Dictionary<NetUserId, NetUserId> _helping = new();

    /// <summary>Players who used a workshop this round, by character name: who can be helped.</summary>
    private readonly Dictionary<NetUserId, string> _builders = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ForgeWorkshopStorageComponent, InteractUsingEvent>(OnInteractUsing);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ =>
        {
            _balances.Clear();
            _helping.Clear();
            _builders.Clear();
        });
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

    /// <summary>Gives a player's whole balance back as sheets.</summary>
    public void Withdraw(NetUserId user, EntityCoordinates coordinates)
    {
        if (!_balances.Remove(user, out var balance))
            return;

        foreach (var (material, amount) in balance)
        {
            if (amount > 0)
                _materials.SpawnMultipleFromMaterial(amount, material, coordinates);
        }
    }

    private void OnInteractUsing(Entity<ForgeWorkshopStorageComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled ||
            !HasComp<MaterialComponent>(args.Used) ||
            !TryComp<PhysicalCompositionComponent>(args.Used, out var composition) ||
            !_players.TryGetSessionByEntity(args.User, out var session))
        {
            return;
        }

        var count = TryComp<StackComponent>(args.Used, out var stack) ? stack.Count : 1;
        var materials = composition.MaterialComposition.ToDictionary(pair => pair.Key.ToString(), pair => pair.Value * count);
        var target = GetHelping(session.UserId) ?? session.UserId;

        args.Handled = true;
        Add(target, materials);
        QueueDel(args.Used);

        var message = target == session.UserId
            ? Loc.GetString("ship-workshop-storage-added", ("count", count))
            : Loc.GetString("ship-workshop-storage-added-for", ("count", count), ("name", _builders.GetValueOrDefault(target, "?")));
        _popup.PopupEntity(message, ent, args.User);
    }
}
