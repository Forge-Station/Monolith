using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared._Forge.Company;

/// <summary>
/// The drones that besiege a far hex held by a beacon. Each stage is a set of drone ship maps loaded together; the first
/// wave on a hex uses the first stage, and every wave beaten moves it one stage on, up to the last.
/// </summary>
[Prototype]
public sealed partial class CompanyHexWavePrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public List<CompanyHexWaveStage> Stages = new();
}

[DataDefinition]
public sealed partial class CompanyHexWaveStage
{
    /// <summary>Drone ship maps, as the debris spawners load them (a path under SharedMaps), one drone each.</summary>
    [DataField(required: true)]
    public List<ResPath> Drones = new();
}
