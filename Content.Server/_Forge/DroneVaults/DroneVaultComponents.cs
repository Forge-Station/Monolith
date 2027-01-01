using Content.Shared._Forge.DroneVaults;
using Robust.Shared.Prototypes;

namespace Content.Server._Forge.DroneVaults;

/// <summary>
/// Loads a vault with drones guarding it, or only the drones if it lists no vaults, then deletes itself.
/// </summary>
[RegisterComponent]
public sealed partial class DroneVaultSpawnerComponent : Component
{
    /// <summary>
    /// Vaults to pick one from, by weight.
    /// </summary>
    [DataField]
    public Dictionary<ProtoId<ForgeDroneVaultPrototype>, float> Vaults = new();

    /// <summary>
    /// Drones to pick from, by weight.
    /// </summary>
    [DataField]
    public Dictionary<ProtoId<ForgeDronePrototype>, float> Drones = new();

    [DataField]
    public int DroneCount = 1;

    /// <summary>
    /// How far out drones without a vault are placed, spread evenly around the spawner, in metres.
    /// </summary>
    [DataField]
    public float Distance;

    /// <summary>
    /// The guards and the vault's own guns only attack targets this close to the vault, in metres.
    /// </summary>
    [DataField]
    public float GuardRadius = 2000f;
}

/// <summary>
/// On a vault grid: how far its defences reach, and the guards still to be loaded.
/// </summary>
[RegisterComponent]
public sealed partial class DroneVaultComponent : Component
{
    [ViewVariables(VVAccess.ReadWrite)]
    public float GuardRadius = 2000f;

    /// <summary>
    /// Ships that shot at the vault or its guards, and until when they are hunted beyond the guard radius.
    /// </summary>
    [ViewVariables]
    public Dictionary<EntityUid, TimeSpan> Attackers = new();

    [ViewVariables]
    public Queue<ProtoId<ForgeDronePrototype>> PendingGuards = new();

    [ViewVariables]
    public TimeSpan NextGuard;

    /// <summary>
    /// Bearing from the vault the next guard is placed on.
    /// </summary>
    [ViewVariables]
    public Angle NextBearing;

    /// <summary>
    /// Angle between neighbouring guards.
    /// </summary>
    [ViewVariables]
    public Angle BearingStep;
}

/// <summary>
/// On every drone and vault grid: their homing missiles do not go for each other.
/// </summary>
[RegisterComponent]
public sealed partial class ForgeDroneGridComponent : Component;

/// <summary>
/// On a drone grid that guards a vault.
/// </summary>
[RegisterComponent]
public sealed partial class DroneVaultGuardComponent : Component
{
    [ViewVariables]
    public EntityUid Vault;
}

/// <summary>
/// A free spot in a vault map that gets the vault's loot, as good as its guards.
/// </summary>
[RegisterComponent]
public sealed partial class DroneVaultLootMarkerComponent : Component;
