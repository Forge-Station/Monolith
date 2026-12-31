using Robust.Shared.GameStates;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared._Forge.Medicine;

/// <summary>Internal bleeds of this body lose no blood until the time given. The wounds stay as they are.</summary>
[RegisterComponent, AutoGenerateComponentPause]
public sealed partial class ForgeInternalBleedHoldComponent : Component
{
    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoPausedField]
    public TimeSpan Until;
}

/// <summary>Surgery on this body goes faster and hurts less until the time given, while it lies on an operating table.</summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState, AutoGenerateComponentPause]
public sealed partial class ForgeSurgeryStabilizedComponent : Component
{
    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoNetworkedField, AutoPausedField]
    public TimeSpan Until;

    /// <summary>Speed of the surgery steps.</summary>
    [DataField, AutoNetworkedField]
    public float Speed = 1f;

    /// <summary>Share of new pain the patient still feels.</summary>
    [DataField, AutoNetworkedField]
    public float Pain = 1f;
}
