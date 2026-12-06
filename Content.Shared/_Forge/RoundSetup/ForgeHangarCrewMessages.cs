using Content.Shared._Forge.Shipyard.Hangar;
using Robust.Shared.Serialization;

namespace Content.Shared._Forge.RoundSetup;

/// <summary>Client asks for the vessels in its account hangar, for the Crew Setup hangar page.</summary>
[Serializable, NetSerializable]
public sealed class ForgeHangarCrewListRequestEvent : EntityEventArgs;

/// <summary>The requester's stored vessels. <see cref="Enabled"/> is false when the hangar is switched off.</summary>
[Serializable, NetSerializable]
public sealed class ForgeHangarCrewListEvent(List<ShipyardHangarVesselEntry> vessels, bool enabled) : EntityEventArgs
{
    public readonly List<ShipyardHangarVesselEntry> Vessels = vessels;
    public readonly bool Enabled = enabled;
}

/// <summary>Creates a ship crew that launches the requester's stored vessel instead of buying a new one.</summary>
[Serializable, NetSerializable]
public sealed class ForgeHangarCrewCreateEvent(Guid vessel, string title, string description) : EntityEventArgs
{
    public readonly Guid Vessel = vessel;
    public readonly string Title = title;
    public readonly string Description = description;
}

/// <summary>
/// Asks for the grid of a stored vessel to preview: either one of the requester's own (<see cref="Vessel"/>),
/// or the one a hangar crew the requester belongs to is launching (<see cref="LobbyId"/>).
/// </summary>
[Serializable, NetSerializable]
public sealed class ForgeHangarPreviewRequestEvent(Guid? vessel, int lobbyId) : EntityEventArgs
{
    public readonly Guid? Vessel = vessel;
    public readonly int LobbyId = lobbyId;
}

/// <summary>Deflate-compressed grid YAML answering a <see cref="ForgeHangarPreviewRequestEvent"/>.</summary>
[Serializable, NetSerializable]
public sealed class ForgeHangarPreviewEvent(Guid vessel, int lobbyId, string name, byte[] compressedYaml) : EntityEventArgs
{
    public readonly Guid Vessel = vessel;
    public readonly int LobbyId = lobbyId;
    public readonly string Name = name;
    public readonly byte[] CompressedYaml = compressedYaml;
}
