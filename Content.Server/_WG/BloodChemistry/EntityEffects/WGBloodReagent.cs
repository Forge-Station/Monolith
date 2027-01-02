using Content.Server.Body.Components;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.EntityEffects;
using JetBrains.Annotations;
using Robust.Shared.Prototypes;

namespace Content.Server._WG.BloodChemistry.EntityEffects;

/// <summary>
/// Passes when the target body's blood is, or with <see cref="ShouldHave"/> false is not, a given reagent. Follows the
/// blood itself, so a heart that isn't the body's own doesn't change the answer.
/// </summary>
[UsedImplicitly]
public sealed partial class WGBloodReagent : EntityEffectCondition
{
    /// <summary>The blood the condition looks for.</summary>
    [DataField(required: true)]
    public ProtoId<ReagentPrototype> Reagent;

    /// <summary>Whether the condition passes when the body runs on that blood, or when it doesn't.</summary>
    [DataField]
    public bool ShouldHave = true;

    public override bool Condition(EntityEffectBaseArgs args)
    {
        var blood = args.EntityManager.GetComponentOrNull<BloodstreamComponent>(args.TargetEntity)?.BloodReagent;
        return (blood?.Id == Reagent.Id) == ShouldHave;
    }

    public override string GuidebookExplanation(IPrototypeManager prototype)
    {
        return Loc.GetString("wg-reagent-effect-condition-guidebook-blood-reagent",
            ("name", prototype.Index(Reagent).LocalizedName),
            ("shouldhave", ShouldHave));
    }
}
