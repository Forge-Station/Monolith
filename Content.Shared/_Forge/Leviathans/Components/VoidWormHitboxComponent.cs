using Robust.Shared.GameStates;

namespace Content.Shared._Forge.Leviathans.Components;

/// <summary>
/// Invisible collision proxy for one virtual void-worm body link. No sprite — visuals come from the head overlay.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class VoidWormHitboxComponent : Component
{
    [DataField, AutoNetworkedField]
    public EntityUid Worm;

    [DataField, AutoNetworkedField]
    public int Index;
}
