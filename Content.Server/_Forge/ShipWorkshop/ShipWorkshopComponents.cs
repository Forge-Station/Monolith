using Robust.Shared.Network;

namespace Content.Server._Forge.ShipWorkshop;

/// <summary>
/// Takes building sheets and credits them to whoever put them in. Everybody uses the same storage, each with their own
/// account. Workshop consoles link to the nearest one on their grid.
/// </summary>
[RegisterComponent]
public sealed partial class ForgeWorkshopStorageComponent : Component;

/// <summary>Console that designs hulls, orders ships from the workshop and cancels them.</summary>
[RegisterComponent]
public sealed partial class ShipWorkshopConsoleComponent : Component
{
    /// <summary>How far the console reaches for its material storage, in tiles.</summary>
    [DataField]
    public float StorageRange = 12f;
}

/// <summary>A player's workshop materials changed outside the console window.</summary>
[ByRefEvent]
public readonly record struct ShipWorkshopMaterialsChangedEvent(NetUserId User);

/// <summary>A workshop ship. The hangar keeps it between rounds; it cannot be sold.</summary>
[RegisterComponent]
public sealed partial class ForgeSelfBuiltShipComponent : Component;
