using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared._Forge.DroneVaults;

/// <summary>
/// A vault that drones guard: its map, and what lies in its loot spots.
/// </summary>
[Prototype("forgeDroneVault")]
public sealed partial class ForgeDroneVaultPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public ResPath Path;

    [DataField(required: true)]
    public LocId Name;

    /// <summary>
    /// What a loot spot gets, by the tier of the guard it is filled for.
    /// </summary>
    [DataField(required: true)]
    public Dictionary<ForgeDroneTier, EntProtoId> Loot = new();
}
