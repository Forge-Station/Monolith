using Content.Shared._WF.Wolfmed.Wounds;
using Content.Shared.EntityEffects;
using Content.Shared.FixedPoint;
using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Medicine;

/// <summary>Slowly closes every small wound on the body.</summary>
public sealed partial class ForgeMendMinorWounds : EntityEffect
{
    /// <summary>Severity taken off each wound per metabolism tick, before reagent scaling.</summary>
    [DataField]
    public FixedPoint2 Amount = 0.25f;

    /// <summary>Wounds this severe or worse are left to a medic.</summary>
    [DataField]
    public FixedPoint2 MaxSeverity = 25;

    protected override string? ReagentEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys) =>
        Loc.GetString("reagent-effect-guidebook-forge-mend-minor-wounds",
            ("chance", Probability), ("amount", Amount.Float()), ("max", MaxSeverity.Float()));

    public override void Effect(EntityEffectBaseArgs args)
    {
        var scale = args is EntityEffectReagentArgs reagent ? reagent.Scale : FixedPoint2.New(1);
        args.EntityManager.System<ForgeMedicineSystem>()
            .MendMinorWounds(args.TargetEntity, Amount * scale, MaxSeverity);
    }
}

/// <summary>Holds internal bleeding for a time set by the dose, also after the reagent has left the blood. Cures nothing.</summary>
public sealed partial class ForgeHoldInternalBleeding : EntityEffect
{
    /// <summary>How long one metabolised unit holds the bleed.</summary>
    [DataField]
    public TimeSpan PerUnit = TimeSpan.FromSeconds(30);

    /// <summary>The longest hold any dose gives.</summary>
    [DataField]
    public TimeSpan Maximum = TimeSpan.FromMinutes(10);

    protected override string? ReagentEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys) =>
        Loc.GetString("reagent-effect-guidebook-forge-hold-internal-bleeding",
            ("chance", Probability),
            ("seconds", MathF.Round((float) PerUnit.TotalSeconds)),
            ("minutes", MathF.Round((float) Maximum.TotalMinutes)));

    public override void Effect(EntityEffectBaseArgs args)
    {
        var units = args is EntityEffectReagentArgs reagent ? reagent.Quantity.Float() : 1f;
        args.EntityManager.System<ForgeMedicineSystem>()
            .HoldInternalBleeding(args.TargetEntity, PerUnit * units, Maximum);
    }
}

/// <summary>Fades concussions faster than they do on their own.</summary>
public sealed partial class ForgeEaseConcussion : EntityEffect
{
    /// <summary>Extra seconds of natural recovery per metabolism tick, before reagent scaling.</summary>
    [DataField]
    public float Seconds = 5f;

    protected override string? ReagentEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys) =>
        Loc.GetString("reagent-effect-guidebook-forge-ease-concussion",
            ("chance", Probability), ("factor", Seconds + 1f));

    public override void Effect(EntityEffectBaseArgs args)
    {
        var scale = args is EntityEffectReagentArgs reagent ? reagent.Scale.Float() : 1f;
        args.EntityManager.System<WolfmedConcussionSystem>().Recover(args.TargetEntity, Seconds * scale);
    }
}

/// <summary>Makes surgery on the patient faster and less painful while they lie on an operating table.</summary>
public sealed partial class ForgeStabilizeSurgery : EntityEffect
{
    /// <summary>A rolling refresh: only has to outlast the metabolism tick.</summary>
    [DataField]
    public TimeSpan Duration = TimeSpan.FromSeconds(4);

    [DataField]
    public float Speed = 1.5f;

    [DataField]
    public float Pain = 0.4f;

    protected override string? ReagentEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys) =>
        Loc.GetString("reagent-effect-guidebook-forge-stabilize-surgery",
            ("chance", Probability),
            ("speed", MathF.Round((Speed - 1f) * 100f)),
            ("pain", MathF.Round((1f - Pain) * 100f)));

    public override void Effect(EntityEffectBaseArgs args) =>
        args.EntityManager.System<ForgeMedicineSystem>().Stabilize(args.TargetEntity, Duration, Speed, Pain);
}
