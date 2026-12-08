using Robust.Shared.GameStates;

namespace Content.Shared._WF.BlackFlash;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class BlackFlashArmedComponent : Component
{
    [DataField, AutoNetworkedField]
    public EntityUid User;
}
