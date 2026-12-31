using Content.Shared.StationRecords;
using Robust.Shared.Map;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared._Forge.LivingNpc.Components;

/// <summary>
/// A living NPC that upholds the law: stops the wanted, takes them to a cell and sets the timer.
/// </summary>
[RegisterComponent, AutoGenerateComponentPause]
public sealed partial class LivingNpcSecurityComponent : Component
{
    /// <summary>How long an offender sits.</summary>
    [DataField]
    public TimeSpan Sentence = TimeSpan.FromMinutes(5);

    /// <summary>Added to the sentence of whoever fought the arrest.</summary>
    [DataField]
    public TimeSpan ResistPenalty = TimeSpan.FromMinutes(3);

    /// <summary>How long an ordered person has to understand that they are meant.</summary>
    [DataField]
    public TimeSpan OrderGrace = TimeSpan.FromSeconds(2.5);

    /// <summary>How long the officer tries to cuff someone who keeps dodging before the stun gun comes out.</summary>
    [DataField]
    public TimeSpan OrderPatience = TimeSpan.FromSeconds(15);

    /// <summary>Backing off this far after the order counts as running.</summary>
    [DataField]
    public float FleeDistance = 2.5f;

    /// <summary>How long a suspect out of sight is still pursued.</summary>
    [DataField]
    public TimeSpan PursuitTime = TimeSpan.FromSeconds(15);

    /// <summary>How far away a cell may be.</summary>
    [DataField]
    public float CellRange = 120f;

    /// <summary>How long the officer tries to walk back out of the cell before going about other things.</summary>
    [DataField]
    public TimeSpan LeaveTime = TimeSpan.FromSeconds(30);

    /// <summary>
    /// How long a prisoner is held down from the moment the cuffs start to come off, so that the officer gets out first.
    /// Renewed once they are off.
    /// </summary>
    [DataField]
    public TimeSpan ReleaseStun = TimeSpan.FromSeconds(7);

    /// <summary>How long the officer waits for the cell to shut before taking the cuffs off anyway.</summary>
    [DataField]
    public TimeSpan ShutPatience = TimeSpan.FromSeconds(6);

    /// <summary>How long seeing off a released prisoner may take.</summary>
    [DataField]
    public TimeSpan ReleaseTime = TimeSpan.FromMinutes(3);

    [ViewVariables]
    public EntityUid? Suspect;

    /// <summary>A prisoner whose time is up, to be walked from the cell to the exit.</summary>
    [ViewVariables]
    public EntityUid? Releasing;

    /// <summary>Where the released prisoner is walked to.</summary>
    [ViewVariables]
    public EntityCoordinates? ReleaseAt;

    /// <summary>The officer came and told them that they are free.</summary>
    [ViewVariables]
    public bool ReleaseTold;

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer))]
    [AutoPausedField]
    public TimeSpan ReleaseBy;

    /// <summary>When to take the released prisoner by the arm again if they pulled free.</summary>
    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer))]
    [AutoPausedField]
    public TimeSpan NextGrab;

    /// <summary>Busy with an arrest or a release.</summary>
    public bool OnDuty => Suspect != null || Releasing != null;

    /// <summary>What the suspect is arrested for, as told to them.</summary>
    [ViewVariables]
    public string Reason = string.Empty;

    [ViewVariables]
    public StationRecordKey? Record;

    /// <summary>The suspect ran: words are over, the stun gun is out.</summary>
    [ViewVariables]
    public bool Fled;

    /// <summary>The suspect hit back: live rounds until they go down.</summary>
    [ViewVariables]
    public bool Lethal;

    /// <summary>The suspect fought at some point of this arrest.</summary>
    [ViewVariables]
    public bool Resisted;

    [ViewVariables]
    public EntityUid? Cell;

    /// <summary>Where the officer took the suspect in tow, and returns to once the cell is shut.</summary>
    [ViewVariables]
    public EntityCoordinates? TakenAt;

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer))]
    [AutoPausedField]
    public TimeSpan JailedAt;

    /// <summary>The prisoner is in and the cuffs are off: the officer is on the way out until this time.</summary>
    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer))]
    [AutoPausedField]
    public TimeSpan? LeaveBy;

    /// <summary>How often the way to the current cell was lost.</summary>
    [ViewVariables]
    public int LostWay;

    /// <summary>Cells found unreachable during this arrest.</summary>
    [ViewVariables]
    public HashSet<EntityUid> BlockedCells { get; } = new();

    /// <summary>The closest the suspect has been since the order.</summary>
    [ViewVariables]
    public float ClosestDistance;

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer))]
    [AutoPausedField]
    public TimeSpan OrderedAt;

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer))]
    [AutoPausedField]
    public TimeSpan LastSeen;
}
