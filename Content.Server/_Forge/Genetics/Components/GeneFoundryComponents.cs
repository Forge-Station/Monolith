using Content.Shared._Forge.Genetics;
using Content.Shared.FixedPoint;
using Robust.Shared.Containers;

namespace Content.Server._Forge.Genetics.Components;

/// <summary>
/// One amplified gene inside a sample vial or a plasmid. Letters stay hidden until a sequencer reads it.
/// </summary>
[DataDefinition]
public sealed partial class GeneFragment
{
    [DataField]
    public string GeneId = string.Empty;

    [DataField]
    public GeneBranch Branch = GeneBranch.Physical;

    [DataField]
    public int Offset;

    [DataField]
    public int Copies = 1;

    [DataField]
    public List<string> Sequence = new();

    /// <summary>
    /// What the console printed. A dirty read stores the lie so a second look does not reshuffle it.
    /// </summary>
    [DataField]
    public List<string> Shown = new();

    /// <summary>
    /// Cold passes with leach that worked. Each one cuts the load of the finished gene.
    /// </summary>
    [DataField]
    public int Tuning;
}

/// <summary>
/// A tube of DNA. An empty plasmid is the same tube with <see cref="Plasmid"/> set and no fragments yet.
/// Its contents are not data fields on purpose: recipes last one round,
/// so whatever is saved with a ship comes back empty.
/// </summary>
[RegisterComponent]
public sealed partial class GeneSampleComponent : Component
{
    /// <summary>
    /// Solution of the printed tube and the carrier.
    /// </summary>
    public const string SolutionName = "sample";

    /// <summary>
    /// Solution of an ordinary vial.
    /// </summary>
    public const string VialSolutionName = "beaker";

    [DataField]
    public string Solution = SolutionName;

    /// <summary>
    /// Blood was drawn into an ordinary vial. Once the glass is emptied it turns back into a plain vial.
    /// </summary>
    [DataField]
    public bool Drawn;

    [ViewVariables]
    public string Donor = string.Empty;

    /// <summary>
    /// Entity prototype this tube was drawn from. Crossing matches this, not the character's name.
    /// </summary>
    [ViewVariables]
    public string SourcePrototype = string.Empty;

    /// <summary>
    /// The entity's own three-codon line, copied at sampling. PCR can dirty the fragment without changing this.
    /// </summary>
    [ViewVariables]
    public List<string> EntityCode = new();

    [ViewVariables]
    public float Purity = 1f;

    [DataField]
    public bool Plasmid;

    /// <summary>
    /// Codon the last restriction enzyme left hanging. Empty until a cut lands.
    /// </summary>
    [ViewVariables]
    public string StickyEnd = string.Empty;

    /// <summary>
    /// Extra instability applied when a cassette grown from this construct actually expresses.
    /// </summary>
    [ViewVariables]
    public int PromoterBonus;

    [ViewVariables]
    public List<GeneFragment> Fragments = new();
}

[RegisterComponent]
public sealed partial class GeneSamplerComponent : Component
{
    public const string VialSlot = "vial";

    [DataField]
    public float Delay = 4f;

    /// <summary>
    /// How much blood one draw takes.
    /// </summary>
    [DataField]
    public FixedPoint2 Amount = FixedPoint2.New(10);
}

[RegisterComponent]
public sealed partial class PcrCyclerComponent : Component
{
    public const string SolutionName = "pcr";
    public const string SlotId = "pcr_vial";

    /// <summary>
    /// 0 cool, 1 warm, 2 hot. The warm step is the one that proofreads.
    /// </summary>
    [DataField]
    public int TemperatureSetting = 1;

    [DataField]
    public TimeSpan NextCycle;

    public ContainerSlot? Slot;
}

/// <summary>
/// Its contents are not data fields on purpose: recipes last one round,
/// so whatever is saved with a ship comes back empty.
/// </summary>
[RegisterComponent]
public sealed partial class CulturePlateComponent : Component
{
    [ViewVariables]
    public bool IsCulturing;

    [ViewVariables]
    public TimeSpan FinishAt;

    [DataField]
    public float Duration = 90f;

    [ViewVariables]
    public float Purity = 1f;

    [ViewVariables]
    public string Donor = string.Empty;

    [ViewVariables]
    public int PromoterBonus;

    [ViewVariables]
    public List<GeneFragment> Fragments = new();
}

/// <summary>
/// A finished dose. Injecting writes this sequence, not the round's canonical recipe.
/// Its contents are not data fields on purpose: recipes last one round,
/// so whatever is saved with a ship comes back empty.
/// </summary>
[RegisterComponent]
public sealed partial class GeneCassetteComponent : Component
{
    [ViewVariables]
    public string GeneId = string.Empty;

    [ViewVariables]
    public List<string> Sequence = new();

    [ViewVariables]
    public int InstabilityBonus;

    /// <summary>
    /// Load the tuning took off the gene itself.
    /// </summary>
    [ViewVariables]
    public int LoadCut;

    [DataField]
    public bool Used;

    /// <summary>
    /// Spent, or loaded from a save without its contents.
    /// </summary>
    [ViewVariables]
    public bool Empty => Used || Sequence.Count == 0;

    [DataField]
    public float Delay = 2.5f;
}
