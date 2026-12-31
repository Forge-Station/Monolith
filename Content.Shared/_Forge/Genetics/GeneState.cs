using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Genetics;

/// <summary>
/// Runtime state of a single gene on a genome.
/// Completion is the SS13-style structural enzyme fill (0-100).
/// </summary>
[DataDefinition]
[Serializable, NetSerializable]
public sealed partial class GeneState
{
    [DataField]
    public bool Active;

    [DataField]
    public bool Identified;

    [DataField]
    public int Completion;

    /// <summary>
    /// Component registrations this gene actually added, so removal does not strip traits the mob already had.
    /// </summary>
    [DataField]
    public List<string> AppliedComponents = new();

    /// <summary>
    /// Keys this gene merged into a shared damage-protection buff.
    /// </summary>
    [DataField]
    public List<string> ProtectionKeys = new();

    /// <summary>
    /// This gene added its own cough source on a shared cough component.
    /// </summary>
    [DataField]
    public bool StackedCough;

    /// <summary>
    /// This gene added its own factor on a shared damage-coefficient component.
    /// </summary>
    [DataField]
    public bool StackedDamage;

    /// <summary>
    /// Instability forced this gene on without writing its recipe. It can be stripped without reassembling.
    /// </summary>
    [DataField]
    public bool Forced;

    /// <summary>
    /// The species rewrite stuck. Clones keep the lock because the genome copies this flag.
    /// </summary>
    [DataField]
    public bool SpeciesLocked;

    [DataField]
    public int SequenceLength = 4;

    /// <summary>
    /// Extra instability from the plasmid promoter that delivered this gene.
    /// </summary>
    [DataField]
    public int InstabilityBonus;
}
