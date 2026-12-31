using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.LivingNpc.Prototypes;

/// <summary>
/// Loc-id catalogs the NPC picks from when speaking.
/// </summary>
[Prototype]
public sealed partial class LivingNpcDialoguePrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField]
    public List<string> Greetings { get; private set; } = new();

    [DataField]
    public List<string> Farewells { get; private set; } = new();

    [DataField]
    public List<string> Idle { get; private set; } = new();

    [DataField]
    public List<string> Work { get; private set; } = new();

    [DataField]
    public List<string> Hunger { get; private set; } = new();

    [DataField]
    public List<string> Fear { get; private set; } = new();

    [DataField]
    public List<string> Anger { get; private set; } = new();

    [DataField]
    public List<string> Thanks { get; private set; } = new();

    [DataField]
    public List<string> Insults { get; private set; } = new();

    [DataField]
    public List<string> Help { get; private set; } = new();

    [DataField]
    public List<string> SmallTalk { get; private set; } = new();

    [DataField]
    public List<string> HowAreYou { get; private set; } = new();

    [DataField]
    public List<string> NpcChat { get; private set; } = new();

    // Arrest lines get the suspect's name and the reason; the sentence also gets the minutes.

    /// <summary>Telling the wanted to stop.</summary>
    [DataField]
    public List<string> ArrestOrder { get; private set; } = new();

    /// <summary>The suspect did not stop.</summary>
    [DataField]
    public List<string> ArrestFlee { get; private set; } = new();

    /// <summary>The suspect hit back.</summary>
    [DataField]
    public List<string> ArrestResist { get; private set; } = new();

    /// <summary>Locking them up.</summary>
    [DataField]
    public List<string> ArrestSentence { get; private set; } = new();

    /// <summary>Answering what the arrest is for.</summary>
    [DataField]
    public List<string> ArrestReason { get; private set; } = new();

    /// <summary>The suspect got away.</summary>
    [DataField]
    public List<string> ArrestLost { get; private set; } = new();

    /// <summary>There is no free cell.</summary>
    [DataField]
    public List<string> ArrestNoCell { get; private set; } = new();

    /// <summary>Whatever else a suspect says during the arrest.</summary>
    [DataField]
    public List<string> ArrestHush { get; private set; } = new();

    /// <summary>Coming for a prisoner whose time is up.</summary>
    [DataField]
    public List<string> Release { get; private set; } = new();

    /// <summary>Parting with a released prisoner at the exit.</summary>
    [DataField]
    public List<string> ReleaseBye { get; private set; } = new();

    /// <summary>Answering their name or something they did not make out. Small talk when empty.</summary>
    [DataField]
    public List<string> Replies { get; private set; } = new();
}
