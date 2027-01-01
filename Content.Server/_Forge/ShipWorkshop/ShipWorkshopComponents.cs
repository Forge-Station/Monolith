using Robust.Shared.Network;

namespace Content.Server._Forge.ShipWorkshop;

/// <summary>
/// Takes building sheets and credits them to whoever put them in. Everybody uses the same storage, each with their own
/// account. Workshop consoles link to the nearest one on their grid.
/// </summary>
[RegisterComponent]
public sealed partial class ForgeWorkshopStorageComponent : Component;

/// <summary>Console that designs hulls, starts their construction and commissions them.</summary>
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

/// <summary>A hull under construction: the repair tool builds it up to its snapshot.</summary>
[RegisterComponent]
public sealed partial class ForgeShipConstructionComponent : Component
{
    // Forge-Change: runtime only. The type has no serializer, and a saved ship carrying a value failed to save.
    public Guid Builder;

    [DataField]
    public string Name = string.Empty;

    /// <summary>What was paid, returned if the keel is scrapped before anything is built.</summary>
    [DataField]
    public int Fee;

    [DataField]
    public Dictionary<string, int> Bill = new();
}

/// <summary>A commissioned workshop hull. The hangar keeps it between rounds; it cannot be sold.</summary>
[RegisterComponent]
public sealed partial class ForgeSelfBuiltShipComponent : Component;
