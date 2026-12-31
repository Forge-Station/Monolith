using Content.Shared.Salvage.Expeditions;

namespace Content.Server._WF.PlanetExpeditions;

/// <summary>On a station with an expedition console: which site each offered mission points at, and the mission underway.</summary>
[RegisterComponent, UnsavedComponent]
public sealed partial class WFPlanetExpeditionComponent : Component
{
    /// <summary>The site behind each offer, by the offer's mission index.</summary>
    [ViewVariables]
    public readonly Dictionary<ushort, WFPlanetExpeditionOffer> Offers = new();

    [ViewVariables]
    public WFPlanetExpeditionActive? Active;
}

/// <summary>A site on a ground, by its index in the ground's record.</summary>
public sealed record WFPlanetExpeditionOffer(EntityUid Ground, int SiteIndex);

/// <summary>A claimed site mission: what must be cleared, and by when once the crew has reached it.</summary>
public sealed class WFPlanetExpeditionActive
{
    public EntityUid Ground;
    public int SiteIndex = -1;
    public SalvageMissionParams Params = default!;
    public SalvageMission Mission = default!;

    /// <summary>The structures or creature the crew must destroy; the mission completes when none is left.</summary>
    public List<EntityUid> Objectives = new();

    /// <summary>The hostiles spawned with them, removed if the mission ends unfinished.</summary>
    public List<EntityUid> Hostiles = new();

    /// <summary>Whether the crew has reached the site; the clock runs from then, to <see cref="EndTime"/>.</summary>
    public bool Arrived;

    /// <summary>When the mission fails if nobody has reached the site.</summary>
    public TimeSpan ArriveBy;

    public TimeSpan EndTime;
    public bool WarnedTravel;
    public bool WarnedMinutes;
    public bool WarnedSeconds;

    /// <summary>Extra hostiles and structures on the outermost worlds. One everywhere else.</summary>
    public float Scale = 1f;

    /// <summary>True until the spawned world's POI network is ready and the site is armed.</summary>
    public bool PendingArm;

    /// <summary>Sector body spawned for this claim; deleted when the mission ends.</summary>
    public EntityUid Body;

    /// <summary>Planet network spawned for this claim; deleted when the mission ends.</summary>
    public EntityUid Network;

    // Forge-Change-Start
    /// <summary>
    /// True when <see cref="Body"/> and <see cref="Network"/> were spawned for this claim. A sector world the claim
    /// only borrowed outlives the mission.
    /// </summary>
    public bool OwnsWorld;
    // Forge-Change-End
}

/// <summary>
/// On a faction crew's station. Its expedition console draws the far worlds; a station without this draws the near ones.
/// </summary>
[RegisterComponent, UnsavedComponent]
public sealed partial class WFExpeditionFactionBoardComponent : Component
{
}
