using Content.Shared._Forge.Genetics;
using Content.Shared.EntityEffects;
using Robust.Shared.Prototypes;

namespace Content.Server._Forge.Genetics.Effects;

/// <summary>
/// Branch primer. Arms the write head on one branch and rewinds it to the first slot.
/// </summary>
public sealed partial class GenomeSelectBranch : EntityEffect
{
    [DataField(required: true)]
    public GeneBranch Branch = GeneBranch.Physical;

    public override void Effect(EntityEffectBaseArgs args)
    {
        args.EntityManager.System<GeneticsSystem>().TrySelectEditBranch(args.TargetEntity, Branch);
    }

    protected override string? ReagentEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys)
    {
        var branch = Loc.GetString($"genetics-branch-{Branch.ToString().ToLowerInvariant()}");
        return Loc.GetString("reagent-effect-guidebook-genome-primer", ("chance", Probability), ("branch", branch));
    }
}

/// <summary>
/// One unit writes this codon into the next slot of the primed branch.
/// </summary>
public sealed partial class GenomeWriteCodon : EntityEffect
{
    [DataField(required: true)]
    public string Codon = "AA";

    public override void Effect(EntityEffectBaseArgs args)
    {
        args.EntityManager.System<GeneticsSystem>().TryWriteCodon(args.TargetEntity, Codon);
    }

    protected override string? ReagentEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys)
        => Loc.GetString("reagent-effect-guidebook-genome-write", ("chance", Probability), ("codon", Codon));
}

/// <summary>
/// Unstable mutagen in the bloodstream. Each metabolism tick nicks codons and may express a finished gene.
/// </summary>
public sealed partial class GenomeMutate : EntityEffect
{
    public override void Effect(EntityEffectBaseArgs args)
    {
        args.EntityManager.System<GeneticsSystem>().MutateRandom(args.TargetEntity, 12, activateOnComplete: true);
    }

    protected override string? ReagentEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys)
        => Loc.GetString("reagent-effect-guidebook-genome-mutate", ("chance", Probability));
}

/// <summary>
/// Polymerase. Extends a strand whose leading codons already match. A large dose skips proofreading and mutates instead.
/// </summary>
public sealed partial class GenomeExtendPrimer : EntityEffect
{
    [DataField]
    public int MinPrimer = 2;

    public override void Effect(EntityEffectBaseArgs args)
    {
        args.EntityManager.System<GeneticsSystem>().TryExtendPrimer(args.TargetEntity, MinPrimer);
    }

    protected override string? ReagentEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys)
        => Loc.GetString("reagent-effect-guidebook-genome-polymerase", ("chance", Probability), ("primer", MinPrimer));
}

/// <summary>
/// Restriction enzyme. Cuts one codon that currently matches a gene.
/// </summary>
public sealed partial class GenomeRestrict : EntityEffect
{
    public override void Effect(EntityEffectBaseArgs args)
    {
        args.EntityManager.System<GeneticsSystem>().TryRestrictCut(args.TargetEntity);
    }

    protected override string? ReagentEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys)
        => Loc.GetString("reagent-effect-guidebook-genome-restrict", ("chance", Probability));
}

/// <summary>
/// Ligase. Expresses one gene whose recipe is already assembled.
/// </summary>
public sealed partial class GenomeLigate : EntityEffect
{
    public override void Effect(EntityEffectBaseArgs args)
    {
        args.EntityManager.System<GeneticsSystem>().TryLigate(args.TargetEntity);
    }

    protected override string? ReagentEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys)
        => Loc.GetString("reagent-effect-guidebook-genome-ligase", ("chance", Probability));
}

/// <summary>
/// Nuclease. Strips one active gene, preferring a collapse disability or another harmful gene.
/// </summary>
public sealed partial class GenomeDigest : EntityEffect
{
    public override void Effect(EntityEffectBaseArgs args)
    {
        args.EntityManager.System<GeneticsSystem>().TryDigestOne(args.TargetEntity);
    }

    protected override string? ReagentEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys)
        => Loc.GetString("reagent-effect-guidebook-genome-nuclease", ("chance", Probability));
}
