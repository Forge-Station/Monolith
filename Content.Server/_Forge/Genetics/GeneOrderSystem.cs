using System.Linq;
using Content.Server._Forge.Genetics.Components;
using Content.Server.Stack;
using Content.Shared._Forge.CCVars;
using Content.Shared._Forge.Genetics;
using Content.Shared.GameTicking;
using Robust.Shared.Configuration;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._Forge.Genetics;

/// <summary>
/// Paid orders for gene cassettes. The list is one for the whole round, so extra consoles bring no extra orders.
/// </summary>
public sealed partial class GeneOrderSystem : EntitySystem
{
    private const int OpenOrders = 3;
    private const int GeneReward = 15000;
    private const int GeneRewardPerLoad = 500;
    private const int TuningReward = 10000;
    private const int HybridReward = 35000;

    /// <summary>
    /// Lighter genes have too little load for a tuning order to make sense.
    /// </summary>
    private const int MinTunedLoad = 10;

    /// <summary>
    /// Every order rolls its pay between these shares of the base reward.
    /// </summary>
    private const float MinRewardRoll = 0.6f;
    private const float MaxRewardRoll = 1.6f;
    private const int RewardStep = 500;

    private const string Cash = "SpaceCash";

    private static readonly TimeSpan RefillDelay = TimeSpan.FromMinutes(10);

    /// <summary>
    /// An order nobody can fill, such as a hybrid of a species missing from the round, gives way to another.
    /// </summary>
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(60);

    [Dependency] private GeneFoundrySystem _foundry = default!;
    [Dependency] private GeneticsSystem _genetics = default!;
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private StackSystem _stack = default!;

    private readonly List<GeneOrder> _orders = new();

    /// <summary>
    /// When each filled order is replaced.
    /// </summary>
    private readonly List<TimeSpan> _refills = new();

    /// <summary>
    /// Genes already sold this round. A plate grows three cassettes, but only one of them is worth money.
    /// </summary>
    private readonly HashSet<string> _sold = new();

    private bool _started;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnCleanup);
    }

    private void OnCleanup(RoundRestartCleanupEvent args)
    {
        _orders.Clear();
        _refills.Clear();
        _sold.Clear();
        _started = false;
    }

    public IReadOnlyList<GeneOrder> GetOrders()
    {
        if (_cfg.GetCVar(ForgeCCVars.GeneOrderRewardScale) <= 0f)
            return Array.Empty<GeneOrder>();

        if (!_started)
        {
            _started = true;
            for (var i = 0; i < OpenOrders; i++)
                AddOrder();
        }

        var due = _refills.RemoveAll(time => time <= _timing.CurTime)
                  + _orders.RemoveAll(order => order.Expires <= _timing.CurTime);
        for (var i = 0; i < due; i++)
            AddOrder();

        return _orders;
    }

    public List<GeneticsConsoleOrderEntry> DescribeOrders()
    {
        var list = new List<GeneticsConsoleOrderEntry>();
        foreach (var order in GetOrders())
        {
            list.Add(new GeneticsConsoleOrderEntry
            {
                Title = Title(order),
                Source = Source(order),
                Kind = order.Kind,
                Reward = Reward(order),
                MinutesLeft = (int) Math.Ceiling((order.Expires - _timing.CurTime).TotalMinutes),
            });
        }

        return list;
    }

    /// <summary>
    /// The gene an order asks for, with the load limit of a tuned one.
    /// </summary>
    public string Title(GeneOrder order)
    {
        var name = Loc.GetString(_prototypes.Index<GenePrototype>(order.GeneId).Name);
        return order.Kind switch
        {
            GeneOrderKind.Hybrid => Loc.GetString("genetics-order-hybrid", ("gene", name)),
            GeneOrderKind.Load => Loc.GetString("genetics-order-load", ("gene", name), ("load", order.MaxLoad)),
            _ => Loc.GetString("genetics-order-gene", ("gene", name)),
        };
    }

    /// <summary>
    /// Where to look for the ordered gene: its branch, or the pair a hybrid is crossed from.
    /// </summary>
    public string Source(GeneOrder order)
    {
        return order.Kind == GeneOrderKind.Hybrid
            ? _genetics.CrossParents(_prototypes.Index<GenePrototype>(order.GeneId))
            : Loc.GetString($"genetics-branch-{_genetics.GetRoundBranch(order.GeneId).ToString().ToLowerInvariant()}");
    }

    /// <summary>
    /// Whether this is a whole cassette of the ordered gene, tuned as far as the order wants.
    /// </summary>
    public bool Fits(GeneOrder order, EntityUid uid)
    {
        return TryComp<GeneCassetteComponent>(uid, out var cassette)
               && !cassette.Empty
               && cassette.GeneId == order.GeneId
               && _genetics.GetRecipe(order.GeneId).SequenceEqual(cassette.Sequence)
               && !TooHeavy(order, cassette, out _);
    }

    /// <summary>
    /// The promoter is left out: its strength is luck, not work.
    /// </summary>
    private bool TooHeavy(GeneOrder order, GeneCassetteComponent cassette, out int load)
    {
        load = _prototypes.Index<GenePrototype>(order.GeneId).Instability - cassette.LoadCut;
        return order.Kind == GeneOrderKind.Load && load > order.MaxLoad;
    }

    /// <summary>
    /// Takes a cassette for the order that asks for its gene and drops the money by the console.
    /// </summary>
    /// <returns>True if the cassette was sold and is gone.</returns>
    public bool TrySell(EntityUid console, Entity<GeneCassetteComponent> cassette, out string message)
    {
        if (cassette.Comp.Empty)
        {
            message = Loc.GetString("genetics-cassette-used");
            return false;
        }

        var geneId = cassette.Comp.GeneId;
        if (_sold.Contains(geneId))
        {
            message = Loc.GetString("genetics-order-sold");
            return false;
        }

        if (!_prototypes.HasIndex<GenePrototype>(geneId)
            || !_genetics.IsGeneInRound(geneId)
            || !_genetics.GetRecipe(geneId).SequenceEqual(cassette.Comp.Sequence))
        {
            message = Loc.GetString("genetics-order-broken");
            return false;
        }

        var order = GetOrders().FirstOrDefault(entry => entry.GeneId == geneId);
        if (order == null)
        {
            message = Loc.GetString("genetics-order-none");
            return false;
        }

        if (TooHeavy(order, cassette.Comp, out var load))
        {
            message = Loc.GetString("genetics-order-heavy", ("load", load), ("max", order.MaxLoad));
            return false;
        }

        var reward = Reward(order);
        _orders.Remove(order);
        _refills.Add(_timing.CurTime + RefillDelay);
        _sold.Add(geneId);

        QueueDel(cassette);
        _stack.SpawnMultiple(Cash, reward, Transform(console).Coordinates);
        message = Loc.GetString("genetics-order-done", ("reward", reward));
        return true;
    }

    private int Reward(GeneOrder order)
    {
        return Math.Max(1, (int) MathF.Round(order.Reward * _cfg.GetCVar(ForgeCCVars.GeneOrderRewardScale)));
    }

    /// <summary>
    /// Rolled once when the order appears, so the price does not move while someone works on it.
    /// </summary>
    private int RollReward(int reward)
    {
        var rolled = reward * _random.NextFloat(MinRewardRoll, MaxRewardRoll);
        return (int) MathF.Round(rolled / RewardStep) * RewardStep;
    }

    /// <summary>
    /// Adds an order of a kind the list is missing, for a random gene nobody has sold or ordered yet.
    /// </summary>
    private void AddOrder()
    {
        var kinds = Enum.GetValues<GeneOrderKind>().Where(kind => _orders.All(order => order.Kind != kind)).ToList();
        if (RollOrder(kinds.Count > 0 ? _random.Pick(kinds) : GeneOrderKind.Gene) is { } order)
            _orders.Add(order);
        else
            _refills.Add(_timing.CurTime + RefillDelay);
    }

    /// <summary>
    /// An order for a random gene of this kind, not yet on any list. Null if there is none left.
    /// </summary>
    public GeneOrder? RollOrder(GeneOrderKind kind)
    {
        var genes = _prototypes.EnumeratePrototypes<GenePrototype>()
            .Where(gene => gene.Quality == GeneQuality.Good
                           && gene.Complex == (kind == GeneOrderKind.Hybrid)
                           && (kind != GeneOrderKind.Load || gene.Instability >= MinTunedLoad)
                           && !_sold.Contains(gene.ID)
                           && _orders.All(order => order.GeneId != gene.ID)
                           && _genetics.IsGeneInRound(gene.ID))
            .ToList();

        if (genes.Count == 0)
            return null;

        var pick = _random.Pick(genes);
        var reward = (kind == GeneOrderKind.Hybrid ? HybridReward : GeneReward) + pick.Instability * GeneRewardPerLoad;
        var maxLoad = 0;
        if (kind == GeneOrderKind.Load)
        {
            var passes = _random.Next(1, 3);
            maxLoad = pick.Instability - _foundry.LoadCut(pick.ID, passes);
            reward += passes * TuningReward;
        }

        return new GeneOrder(kind, pick.ID, RollReward(reward), maxLoad, _timing.CurTime + Lifetime);
    }
}

public sealed class GeneOrder(GeneOrderKind kind, string geneId, int reward, int maxLoad, TimeSpan expires)
{
    public readonly GeneOrderKind Kind = kind;
    public readonly string GeneId = geneId;
    public readonly int Reward = reward;

    /// <summary>
    /// The heaviest gene a <see cref="GeneOrderKind.Load"/> order accepts.
    /// </summary>
    public readonly int MaxLoad = maxLoad;
    public readonly TimeSpan Expires = expires;
}
