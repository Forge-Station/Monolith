using System.Linq;
using Content.Server.Medical.Components;
using Content.Server.Nutrition.Components;
using Content.Server.Nutrition.EntitySystems;
using Content.Shared._Forge.LivingNpc.Components;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.DoAfter;
using Content.Shared.Interaction;
using Content.Shared.Medical;
using Content.Shared.Mobs.Components;
using Content.Shared.Nutrition.Components;
using Content.Shared.Nutrition.EntitySystems;
using Content.Shared.Nutrition.Prototypes;
using Robust.Shared.Prototypes;

namespace Content.Server._Forge.LivingNpc;

/// <summary>What living NPCs do with things: eating, drinking and patching people up.</summary>
public sealed partial class LivingNpcItemSystem : EntitySystem
{
    [Dependency] private FoodSystem _food = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private LivingNpcGearSystem _gear = default!;
    [Dependency] private LivingNpcMemorySystem _memory = default!;
    [Dependency] private OpenableSystem _openable = default!;
    [Dependency] private SatiationSystem _satiation = default!;
    [Dependency] private SharedInteractionSystem _interaction = default!;
    [Dependency] private SharedSolutionContainerSystem _solutions = default!;

    private const string DrinkGroup = "Drinks";

    private static readonly SatiationValue Peckish = "Peckish";
    private static readonly SatiationValue Starving = "Starving";
    private static readonly SatiationValue Thirsty = "Thirsty";
    private static readonly SatiationValue Parched = "Parched";

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<LivingNpcComponent, HealingDoAfterEvent>(OnTreated);
    }

    private void OnTreated(Entity<LivingNpcComponent> ent, ref HealingDoAfterEvent args)
    {
        if (!args.Cancelled && args.User != ent.Owner && TryComp<LivingNpcMemoryComponent>(ent, out var memory))
            _memory.NoteHelp(memory, args.User);
    }

    /// <summary>In the middle of a bite, a sip or a bandage.</summary>
    public bool IsBusy(EntityUid uid)
    {
        return HasComp<ActiveDoAfterComponent>(uid);
    }

    /// <summary>How badly they want food and drink: 0 not at all, 1 a little, 2 desperately.</summary>
    public (int Hunger, int Thirst) GetNeeds(EntityUid uid)
    {
        if (!TryComp<SatiationComponent>(uid, out var satiation))
            return (0, 0);

        return (Level((uid, satiation), SatiationSystem.Hunger, Peckish, Starving),
            Level((uid, satiation), SatiationSystem.Thirst, Thirsty, Parched));
    }

    private int Level(
        Entity<SatiationComponent> ent,
        ProtoId<SatiationTypePrototype> type,
        SatiationValue mild,
        SatiationValue severe)
    {
        if (_satiation.IsValueInRange(ent, type, below: severe))
            return 2;

        return _satiation.IsValueInRange(ent, type, below: mild) ? 1 : 0;
    }

    public bool IsEdible(EntityUid uid, EntityUid item)
    {
        return TryComp<FoodComponent>(item, out var food)
               && !HasComp<MobStateComponent>(item)
               && _food.GetUsesRemaining(item, food) > 0
               && _food.IsDigestibleBy(uid, item, food);
    }

    /// <summary>Beakers and buckets count as drinks too, so everything inside has to be an actual beverage.</summary>
    public bool IsDrinkable(EntityUid item)
    {
        if (!TryComp<DrinkComponent>(item, out var drink)
            || !_solutions.TryGetSolution(item, drink.Solution, out _, out var solution)
            || solution.Volume <= 0)
            return false;

        foreach (var quantity in solution.Contents)
        {
            if (!_prototypes.TryIndex<ReagentPrototype>(quantity.Reagent.Prototype, out var reagent)
                || reagent.Group != DrinkGroup)
                return false;
        }

        return true;
    }

    /// <summary>Starts eating or drinking something within reach.</summary>
    public bool TryConsume(EntityUid uid, EntityUid item)
    {
        if (_openable.IsClosed(item) && !_openable.TryOpen(item, user: uid))
            return false;

        if (TryComp<FoodComponent>(item, out var food))
            return _food.TryFeed(uid, uid, item, food).Success;

        return UseOn(uid, item, uid);
    }

    /// <summary>Starts treating a patient within reach with the first carried item that fits their wounds.</summary>
    public bool TryTreat(EntityUid uid, EntityUid patient)
    {
        foreach (var item in _gear.GetCarried(uid).ToList())
        {
            if (HasComp<HealingComponent>(item) && UseOn(uid, item, patient))
                return true;
        }

        return false;
    }

    /// <summary>Clicks the target with the item and says whether that began an action.</summary>
    private bool UseOn(EntityUid uid, EntityUid item, EntityUid target)
    {
        _interaction.InteractDoAfter(uid, item, target, Transform(target).Coordinates, true);
        return IsBusy(uid);
    }
}
