using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared._Forge.LivingNpc.Components;

/// <summary>
/// Job-style routine: work / rest / social cycles around nearby spots.
/// </summary>
[RegisterComponent, AutoGenerateComponentPause]
public sealed partial class LivingNpcRoutineComponent : Component
{
    [DataField]
    public float SpotRange = 24f;

    /// <summary>How far apart the points of a patrol may be.</summary>
    [DataField]
    public float PatrolRange = 24f;

    [DataField]
    public TimeSpan PatrolDuration = TimeSpan.FromSeconds(25);

    [DataField]
    public TimeSpan WorkDuration = TimeSpan.FromSeconds(25);

    [DataField]
    public TimeSpan RestDuration = TimeSpan.FromSeconds(12);

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer))]
    [AutoPausedField]
    public TimeSpan NextRoutineSwitch;

    [ViewVariables]
    public LivingNpcSpotKind PreferredSpot = LivingNpcSpotKind.Work;

    /// <summary>The marker this part of the day is spent at, if there is one.</summary>
    [ViewVariables]
    public EntityUid? CurrentSpot;

    /// <summary>Patrol points already seen to on this round. Each is visited once before any is repeated.</summary>
    [ViewVariables]
    public HashSet<EntityUid> Patrolled { get; } = new();

    /// <summary>When to walk on from the current patrol point. Zero while on the way to it.</summary>
    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer))]
    [AutoPausedField]
    public TimeSpan NextPatrolPoint;
}
