namespace Content.Server._Forge.ShipWorkshop;

/// <summary>Takes building sheets and credits them to whoever put them in.</summary>
[RegisterComponent]
public sealed partial class ForgeWorkshopStorageComponent : Component;

/// <summary>Console that designs hulls, starts their construction and commissions them.</summary>
[RegisterComponent]
public sealed partial class ShipWorkshopConsoleComponent : Component;

/// <summary>A hull under construction: the repair tool builds it up to its snapshot.</summary>
[RegisterComponent]
public sealed partial class ForgeShipConstructionComponent : Component
{
    [DataField]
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
