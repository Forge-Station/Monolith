using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared._Forge.DroneVaults;

/// <summary>
/// An autonomous drone ship: its map, and how good the loot of a vault it guards is.
/// </summary>
[Prototype("forgeDrone")]
public sealed partial class ForgeDronePrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public ResPath Path;

    [DataField(required: true)]
    public ForgeDroneTier Tier;
}

public enum ForgeDroneTier : byte
{
    T1,
    T12,
    T2,
}
