using Content.Shared._Forge.Genetics.Components;
using Content.Shared.Standing;

namespace Content.Shared._Forge.Genetics;

/// <summary>
/// The capsule holds a body upright, so it always fits behind the glass.
/// </summary>
public sealed partial class InsideDnaModifierSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<InsideDnaModifierComponent, DownAttemptEvent>(OnDownAttempt);
    }

    private void OnDownAttempt(Entity<InsideDnaModifierComponent> ent, ref DownAttemptEvent args)
    {
        if (ent.Comp.LifeStage < ComponentLifeStage.Stopping)
            args.Cancel();
    }
}
