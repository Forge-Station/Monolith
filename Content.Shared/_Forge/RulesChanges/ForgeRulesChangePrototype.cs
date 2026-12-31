using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.RulesChanges;

/// <summary>
/// One announced change to the server rules. Players are shown every entry newer than the last one they read.
/// </summary>
[Prototype("forgeRulesChange")]
public sealed partial class ForgeRulesChangePrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>Must be higher than every earlier entry's, or players who read those won't see this one.</summary>
    [DataField(required: true)]
    public int Version { get; private set; }

    /// <summary>Date of the change as shown to players, for example "16.12.2026".</summary>
    [DataField(required: true)]
    public string Date { get; private set; } = string.Empty;

    /// <summary>What changed. Markup is allowed.</summary>
    [DataField(required: true)]
    public LocId Text { get; private set; }
}
