using Content.Shared._WF.Shuttles; // WOLFGATE(Shuttles)
using Content.Shared.Shuttles.Systems;
using Content.Shared.Shuttles.UI.MapObjects;
using Content.Shared.Timing;
using Content.Shared.Timing.Components;
using Content.Shared.Timing.Systems;
using Robust.Shared.Serialization;

namespace Content.Shared.Shuttles.BUIStates;

/// <summary>
/// Handles BUI data for Map screen.
/// </summary>
[Serializable, NetSerializable]
public sealed class ShuttleMapInterfaceState
{
    /// <summary>
    /// The current FTL state.
    /// </summary>
    public readonly FTLState FTLState;

    /// <summary>
    /// When the current FTL state starts and ends.
    /// </summary>
    public StartEndTime FTLTime;

    public List<ShuttleBeaconObject> Destinations;

    public List<ShuttleExclusionObject> Exclusions;

    public StartEndTime BioScanTime; // Forge-Change - BioScan
    public ShuttleBioScanStatus BioScanStatus; // Forge-Change - BioScan
    public bool BioScanAvailable; // Forge-Change - BioScan
    public StartEndTime CloakingTimeActive; // Forge-Change - Cloaking
    public StartEndTime CloakingTimeCooldown; // Forge-Change - Cloaking
    public ShuttleCloakingStatus CloakingStatus; // Forge-Change - Cloaking
    public ShuttleConsoleMapScreenMode MapScreenMapScreenMode; // Forge-Change - Cloaking

    /// <summary>
    /// Whether the ship has an FTL drive that can jump.
    /// </summary>
    public readonly WFFtlDriveStatus FtlDrive; // WOLFGATE(Shuttles): the FTL page warns before a jump is tried

    public ShuttleMapInterfaceState(
        FTLState ftlState,
        StartEndTime ftlTime,
        List<ShuttleBeaconObject> destinations,
        List<ShuttleExclusionObject> exclusions,
        WFFtlDriveStatus ftlDrive, // WOLFGATE(Shuttles): the drive status is a required argument
        StartEndTime bioScanTime, // Forge-Change - BioScan
        ShuttleBioScanStatus bioScanStatus, // Forge-Change - BioScan
        bool bioScanAvailable, // Forge-Change - BioScan
        StartEndTime cloakingTimeActive, // Forge-Change - Cloaking
        StartEndTime cloakingTimeCooldown, // Forge-Change - Cloaking
        ShuttleCloakingStatus cloakingStatus, // Forge-Change - Cloaking
        ShuttleConsoleMapScreenMode mapScreenMapScreenMode) // Forge-Change - Cloaking
    {
        FTLState = ftlState;
        FTLTime = ftlTime;
        Destinations = destinations;
        Exclusions = exclusions;
        BioScanTime = bioScanTime; // Forge-Change - BioScan
        BioScanStatus = bioScanStatus; // Forge-Change - BioScan
        BioScanAvailable = bioScanAvailable; // Forge-Change - BioScan
        CloakingTimeActive = cloakingTimeActive; // Forge-Change - Cloaking
        CloakingTimeCooldown = cloakingTimeCooldown; // Forge-Change - Cloaking
        CloakingStatus = cloakingStatus; // Forge-Change - Cloaking
        MapScreenMapScreenMode = mapScreenMapScreenMode; // Forge-Change - Cloaking
        FtlDrive = ftlDrive; // WOLFGATE(Shuttles)
    }
}

// Forge-Change-start - BioScan
[Serializable, NetSerializable]
public enum ShuttleBioScanStatus : byte
{
    None,
    InProgress,
    Clean,
    ThreatDetected,
    InvalidTarget,
    TargetTooFar,
    TargetMoving,
    NoAccess,
}
// Forge-Change-end - BioScan

// Forge-Change-start - Cloaking
[Serializable, NetSerializable]
public enum ShuttleCloakingStatus : byte
{
    None,
    Ready,
    Active,
    Cooldown,
}

[Serializable, NetSerializable]
public enum ShuttleConsoleMapScreenMode : byte
{
    BioScan,
    Cloaking,
}
// Forge-Change-end - Cloaking
