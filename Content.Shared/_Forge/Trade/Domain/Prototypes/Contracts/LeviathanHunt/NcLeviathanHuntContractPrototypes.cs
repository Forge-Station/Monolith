using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Trade;

/// <summary>
/// Confirmed-kill contract that binds to a living forge leviathan already in the world
/// (no spawn). Callsign and pinpointer are assigned on take.
/// </summary>
[Prototype]
public sealed partial class NcLeviathanHuntContractPrototype : IPrototype
{
    [DataField("name", required: true)]
    public string Name { get; private set; } = string.Empty;

    [DataField("description")]
    public string Description { get; private set; } = string.Empty;

    [DataField("repeatable")]
    public bool Repeatable { get; private set; } = true;

    [DataField("icon")]
    public string Icon { get; private set; } = string.Empty;

    [DataField("activeTimeLimitSeconds")]
    public int ActiveTimeLimitSeconds { get; private set; } = 60 * 60;

    [DataField("reward", required: true)]
    public List<NcSupplyRewardEntry> Reward { get; private set; } = new();

    [DataField("conditions")]
    public List<ContractConditionDef> Conditions { get; private set; } = new();

    [IdDataField] public string ID { get; private set; } = default!;
}
