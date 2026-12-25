using Content.Shared._Forge.LivingNpc.Prototypes;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared._Forge.LivingNpc.Components;

/// <summary>
/// Forge living-NPC brain. Independent from HTN: personality, mood, and a utility intent loop.
/// </summary>
[RegisterComponent, AutoGenerateComponentPause]
public sealed partial class LivingNpcComponent : Component
{
    [DataField]
    public ProtoId<LivingNpcPersonalityPrototype>? PersonalityId;

    [DataField]
    public ProtoId<LivingNpcDialoguePrototype> DialogueId = "LivingNpcDialogueCivilian";

    [DataField]
    public LivingNpcPersonality Personality { get; set; } = new();

    [DataField]
    public LivingNpcMood Mood { get; set; } = new();

    [DataField]
    public string? JobTitle;

    /// <summary>
    /// NPCs with the same group prefer chatting with each other.
    /// </summary>
    [DataField]
    public string? Group;

    [DataField]
    public float VisionRange = 8f;

    [DataField]
    public float HearRange = 8f;

    [DataField]
    public float HomeRadius = 14f;

    [DataField]
    public float WanderRange = 6f;

    [DataField]
    public float ThinkInterval = 0.45f;

    [DataField]
    public float ThinkJitter = 0.2f;

    /// <summary>
    /// If false, this person will never choose to fight — they flee or freeze instead.
    /// </summary>
    [DataField]
    public bool WillFight;

    /// <summary>
    /// Treats the hurt with the medicine they carry. Others only stand by those in crit and call for help.
    /// </summary>
    [DataField]
    public bool CanTreat;

    /// <summary>
    /// Damage from which a conscious person is worth treating.
    /// </summary>
    [DataField]
    public float TreatThreshold = 10f;

    [DataField]
    public bool Enabled = true;

    [ViewVariables]
    public LivingNpcIntent CurrentIntent = LivingNpcIntent.Idle;

    [ViewVariables]
    public EntityUid? CurrentTarget;

    [ViewVariables]
    public EntityCoordinates? Destination;

    [ViewVariables]
    public EntityCoordinates Home;

    [ViewVariables]
    public bool HomeSet;

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer))]
    [AutoPausedField]
    public TimeSpan NextThink;

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer))]
    [AutoPausedField]
    public TimeSpan IntentStartedAt;

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer))]
    [AutoPausedField]
    public TimeSpan NextUtterance;

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer))]
    [AutoPausedField]
    public TimeSpan NextEmote;

    /// <summary>When to pick the next place to stroll to.</summary>
    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer))]
    [AutoPausedField]
    public TimeSpan NextWander;

    /// <summary>Something they could not reach or use, left alone until <see cref="AvoidUntil"/>.</summary>
    [ViewVariables]
    public EntityUid? AvoidTarget;

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer))]
    [AutoPausedField]
    public TimeSpan AvoidUntil;

    [ViewVariables]
    public string? QueuedSpeech;

    [ViewVariables]
    public EntityUid? ConversationPartner;

    [ViewVariables]
    public int FailedMoves;

    [ViewVariables]
    public bool Asleep;
}
