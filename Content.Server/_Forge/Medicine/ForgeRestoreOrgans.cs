using System.Linq;
using Content.Server.Body.Components;
using Content.Shared._Onyx.Body.Systems;
using Content.Shared._Shitmed.Cybernetics;
using Content.Shared._WF.Wolfmed.Body;
using Content.Shared.Body.Systems;
using Content.Shared.EntityEffects;
using Content.Shared.FixedPoint;
using Robust.Shared.Prototypes;

namespace Content.Server._Forge.Medicine;

/// <summary>
/// Restores damaged organs up to a share of their health. A dead organ, the brain and cybernetics stay the surgeon's.
/// </summary>
public sealed partial class ForgeRestoreOrgans : EntityEffect
{
    /// <summary>Health given to each organ per metabolism tick, before reagent scaling.</summary>
    [DataField]
    public FixedPoint2 Amount = 0.1f;

    /// <summary>Share of its health an organ is brought to at most.</summary>
    [DataField]
    public float Limit = 0.5f;

    protected override string? ReagentEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys) =>
        Loc.GetString("reagent-effect-guidebook-forge-restore-organs",
            ("chance", Probability), ("amount", Amount.Float()), ("limit", MathF.Round(Limit * 100f)));

    public override void Effect(EntityEffectBaseArgs args)
    {
        var entities = args.EntityManager;
        var scale = args is EntityEffectReagentArgs reagent ? reagent.Scale : FixedPoint2.New(1);
        var health = entities.System<OrganHealthSystem>();

        foreach (var (uid, _) in entities.System<SharedBodySystem>().GetBodyOrgans(args.TargetEntity).ToArray())
        {
            if (!entities.TryGetComponent(uid, out WolfmedOrganComponent? organ) ||
                entities.HasComponent<BrainComponent>(uid) ||
                entities.HasComponent<CyberneticsComponent>(uid))
                continue;

            var limit = organ.MaxHealth * Limit;
            if (organ.Health > FixedPoint2.Zero && organ.Health < limit)
                health.SetHealth((uid, organ), FixedPoint2.Min(limit, organ.Health + Amount * scale));
        }
    }
}
