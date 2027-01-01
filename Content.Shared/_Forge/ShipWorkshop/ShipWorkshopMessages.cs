using Robust.Shared.Serialization;

namespace Content.Shared._Forge.ShipWorkshop;

[Serializable, NetSerializable]
public enum ShipPartLayer : byte
{
    Floor,
    /// <summary>The one layer where a cell holds several parts, one cable of each voltage.</summary>
    Wiring,
    Pipe,
    Structure,
    /// <summary>Wall fixtures, which share their tile with a wall.</summary>
    Mounted,
}

[Serializable, NetSerializable]
public enum ShipWorkshopUiKey : byte
{
    Key,
}

/// <summary>A part placed in a design. Rotation is in quarter turns counter-clockwise from facing south.</summary>
[Serializable, NetSerializable]
public record struct ShipDesignCell(byte X, byte Y, string Part, byte Rotation);

[Serializable, NetSerializable]
public sealed class ShipDesign
{
    public const int MaxNameLength = 32;

    public string Name { get; set; } = string.Empty;
    public List<ShipDesignCell> Cells { get; set; } = new();
}

/// <summary>A ready ship of the shipyard whose layout can be built in the workshop.</summary>
[Serializable, NetSerializable]
public record struct ShipWorkshopBlueprint(string VesselId, string Name, int Fee);

/// <summary>A player whose workshop projects others can send their sheets to.</summary>
[Serializable, NetSerializable]
public record struct ShipWorkshopBuilder(Guid Id, string Name);

/// <summary>The ship this player has on order. Times are in seconds; a finished one waits while the hangar is full.</summary>
[Serializable, NetSerializable]
public record struct ShipWorkshopSite(string Name, float Remaining, float Total, bool HangarFull);

[Serializable, NetSerializable]
public sealed class ShipWorkshopStateMessage : BoundUserInterfaceMessage
{
    public List<ShipDesign> Designs { get; }
    public List<ShipWorkshopBlueprint> Blueprints { get; }
    public ShipWorkshopSite? Site { get; }
    public int MaxSize { get; }
    public int MaxDesigns { get; }

    /// <summary>Material units this player's projects can spend, this round.</summary>
    public Dictionary<string, int> Materials { get; }

    public List<ShipWorkshopBuilder> Builders { get; }

    /// <summary>Whose project this player's sheets go to, null for their own.</summary>
    public Guid? Helping { get; }

    /// <summary>Whether the console has a material storage in reach.</summary>
    public bool StorageLinked { get; }

    public ShipWorkshopStateMessage(List<ShipDesign> designs, List<ShipWorkshopBlueprint> blueprints,
        ShipWorkshopSite? site, int maxSize, int maxDesigns,
        Dictionary<string, int> materials, List<ShipWorkshopBuilder> builders, Guid? helping,
        bool storageLinked)
    {
        StorageLinked = storageLinked;
        Materials = materials;
        Builders = builders;
        Helping = helping;
        Designs = designs;
        Blueprints = blueprints;
        Site = site;
        MaxSize = maxSize;
        MaxDesigns = maxDesigns;
    }
}

/// <summary>Saves a design to the account, replacing one of the same name.</summary>
[Serializable, NetSerializable]
public sealed class ShipWorkshopSaveMessage(ShipDesign design) : BoundUserInterfaceMessage
{
    public ShipDesign Design { get; } = design;
}

[Serializable, NetSerializable]
public sealed class ShipWorkshopDeleteMessage(string name) : BoundUserInterfaceMessage
{
    public string Name { get; } = name;
}

[Serializable, NetSerializable]
public sealed class ShipWorkshopBuildDesignMessage(ShipDesign design) : BoundUserInterfaceMessage
{
    public ShipDesign Design { get; } = design;
}

[Serializable, NetSerializable]
public sealed class ShipWorkshopBuildBlueprintMessage(string vesselId) : BoundUserInterfaceMessage
{
    public string VesselId { get; } = vesselId;
}

/// <summary>Gives up the ship on order and returns what was paid.</summary>
[Serializable, NetSerializable]
public sealed class ShipWorkshopCancelMessage : BoundUserInterfaceMessage;

[Serializable, NetSerializable]
public sealed class ShipWorkshopHelpMessage(Guid? target) : BoundUserInterfaceMessage
{
    public Guid? Target { get; } = target;
}

/// <summary>Returns the player's unspent materials as sheets.</summary>
[Serializable, NetSerializable]
public sealed class ShipWorkshopWithdrawMessage : BoundUserInterfaceMessage;

[Serializable, NetSerializable]
public sealed class ShipWorkshopRefreshMessage : BoundUserInterfaceMessage;
