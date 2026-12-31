using Robust.Shared.Prototypes;

namespace Content.Shared.Humanoid.Prototypes;

public sealed partial class SpeciesPrototype
{
    /// <summary>The body is always the species' own biotype: the creator offers no choice and a saved one is ignored.</summary>
    [DataField]
    public bool BiotypeLocked { get; private set; }

    /// <summary>Traits barred to that species are barred to this one too.</summary>
    [DataField]
    public ProtoId<SpeciesPrototype>? TraitsAs { get; private set; }
}
