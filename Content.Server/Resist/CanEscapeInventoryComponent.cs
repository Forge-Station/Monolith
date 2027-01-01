using Content.Shared.DoAfter;

namespace Content.Server.Resist;

[RegisterComponent]
public sealed partial class CanEscapeInventoryComponent : Component
{
    /// <summary>
    /// Base doafter length for uncontested breakouts.
    /// </summary>
    [DataField("baseResistTime")]
    public float BaseResistTime = 5f;

    public bool IsEscaping => DoAfter != null;

    // Forge-Change: runtime only. The type has no serializer, and a saved ship carrying a value failed to save.
    public DoAfterId? DoAfter;

    // Frontier
    [DataField]
    public EntityUid? EscapeCancelAction;
}
