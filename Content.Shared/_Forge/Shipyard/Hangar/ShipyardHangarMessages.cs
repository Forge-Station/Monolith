using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Shipyard.Hangar;

/// <summary>
/// One stored vessel as the shipyard console shows it.
/// </summary>
[Serializable, NetSerializable]
public sealed record ShipyardHangarVesselEntry(
    Guid VesselId,
    string Name,
    string DesignName,
    string CharacterName);

/// <summary>
/// Server -> client: the account hangar of the player looking at the console.
/// </summary>
[Serializable, NetSerializable]
public sealed class ShipyardHangarStateMessage(
    List<ShipyardHangarVesselEntry> vessels,
    int maxSlots,
    bool canExport,
    bool enabled,
    int? storeFee) : BoundUserInterfaceMessage
{
    public readonly List<ShipyardHangarVesselEntry> Vessels = vessels;
    public readonly int MaxSlots = maxSlots;
    public readonly bool CanExport = canExport;
    public readonly bool Enabled = enabled;

    /// <summary>What storing the vessel of the inserted deed costs; null when there is no vessel to store.</summary>
    public readonly int? StoreFee = storeFee;
}

/// <summary>
/// Client -> server: send the hangar state for the current player.
/// </summary>
[Serializable, NetSerializable]
public sealed class ShipyardHangarRefreshMessage : BoundUserInterfaceMessage;

/// <summary>
/// Client -> server: store the vessel of the inserted deed into the hangar.
/// </summary>
[Serializable, NetSerializable]
public sealed class ShipyardHangarStoreMessage : BoundUserInterfaceMessage;

/// <summary>
/// Client -> server: deploy a stored vessel onto the inserted ID card.
/// </summary>
[Serializable, NetSerializable]
public sealed class ShipyardHangarRetrieveMessage(Guid vesselId) : BoundUserInterfaceMessage
{
    public readonly Guid VesselId = vesselId;
}

/// <summary>
/// Client -> server: request the grid file of a stored vessel.
/// </summary>
[Serializable, NetSerializable]
public sealed class ShipyardHangarExportMessage(Guid vesselId) : BoundUserInterfaceMessage
{
    public readonly Guid VesselId = vesselId;
}

/// <summary>
/// Server -> client: deflate-compressed grid YAML of a stored vessel.
/// </summary>
[Serializable, NetSerializable]
public sealed class ShipyardHangarExportDataMessage(string vesselName, byte[] compressedYaml) : BoundUserInterfaceMessage
{
    public readonly string VesselName = vesselName;
    public readonly byte[] CompressedYaml = compressedYaml;
}
