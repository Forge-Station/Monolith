using Content.Shared.DoAfter;
using Content.Shared.FixedPoint;
using Robust.Shared.GameStates;

namespace Content.Shared._WF.Xenonids.Construction.RecoveryNode;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class RecoveryNodeComponent : Component
{
    [DataField, AutoNetworkedField]
    public FixedPoint2 HealAmount = 25;

    [DataField, AutoNetworkedField]
    public float HealRange = 1.5F;

    [DataField, AutoNetworkedField]
    public TimeSpan HealCooldown = TimeSpan.FromSeconds(3);

    [DataField, AutoNetworkedField]
    public TimeSpan NextHealAt;

    // Forge-Change: runtime only. The type has no serializer, and a saved ship carrying a value failed to save.
    public DoAfterId? HealDoAfter;
}
