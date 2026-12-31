using Content.Shared._Mono.Company;
using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Company;

/// <summary>
/// A sector goal a company is paid for once per round: hold hexes away from its home, with a beacon, for a while.
/// A hex counts when it was claimed at least <see cref="HoldMinutes"/> ago, nobody has disputed or contested it since,
/// and no home station holds it.
/// </summary>
[Prototype]
public sealed partial class CompanyHexObjectivePrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Name;

    [DataField(required: true)]
    public LocId Purpose;

    /// <summary>Companies the goal is for. Empty means every company that can hold hexes.</summary>
    [DataField]
    public List<ProtoId<CompanyPrototype>> Companies = new();

    /// <summary>How many hexes away from home must be held at the same time.</summary>
    [DataField]
    public int Cells = 1;

    /// <summary>How long each of those hexes must have been held, in minutes.</summary>
    [DataField(required: true)]
    public int HoldMinutes;

    /// <summary>Only hexes whose centre is at least this far from the origin count, in metres. 0 counts every hex.</summary>
    [DataField]
    public float MinDistance;

    /// <summary>
    /// How many waves must have been beaten on each hex, on top of the hold time. Far hexes are besieged by waves
    /// that attack the grid the beacon stands on. 0 asks for no waves.
    /// </summary>
    [DataField]
    public int Waves;

    /// <summary>Credits paid into the company bank, once per round.</summary>
    [DataField(required: true)]
    public int Reward;
}
