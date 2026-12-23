using Content.Shared.Movement.Systems;

namespace Content.Shared._Forge.Protogen;

/// <summary>Slows a Protogen that is overheated or restarting after an EMP. Shared so the client predicts the same speed the server uses.</summary>
public sealed class ProtogenOverheatSpeedSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ProtogenFaceComponent, RefreshMovementSpeedModifiersEvent>(OnRefreshSpeed);
    }

    private void OnRefreshSpeed(Entity<ProtogenFaceComponent> ent, ref RefreshMovementSpeedModifiersEvent args)
    {
        if (ent.Comp.Overheated)
            args.ModifySpeed(ent.Comp.OverheatSpeedModifier, ent.Comp.OverheatSpeedModifier);

        if (ent.Comp.State == ProtogenFaceState.Crash)
            args.ModifySpeed(ent.Comp.CrashSpeedModifier, ent.Comp.CrashSpeedModifier);
    }
}
