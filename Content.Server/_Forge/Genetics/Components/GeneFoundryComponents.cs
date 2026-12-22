using Content.Shared._Forge.Genetics;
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
}

/// <summary>
/// A tube of DNA. An empty plasmid is the same tube with <see cref="Plasmid"/> set and no fragments yet.
/// </summary>
[RegisterComponent]
public sealed partial class GeneSampleComponent : Component
{
    public const string SolutionName = "sample";

    [DataField]
    public string Donor = string.Empty;

    /// <summary>
    /// Entity prototype this tube was drawn from. Crossing matches this, not the character's name.
    /// </summary>
    [DataField]
    public string SourcePrototype = string.Empty;

    /// <summary>
    /// The entity's own three-codon line, copied at sampling. PCR can dirty the fragment without changing this.
    /// </summary>
    [DataField]
    public List<string> EntityCode = new();

    [DataField]
    public float Purity = 1f;

    [DataField]
    public bool Plasmid;

    /// <summary>
    /// Codon the last restriction enzyme left hanging. Empty until a cut lands.
    /// </summary>
    [DataField]
    public string StickyEnd = string.Empty;

    /// <summary>
    /// Extra instability applied when a cassette grown from this construct actually expresses.
    /// </summary>
    [DataField]
    public int PromoterBonus;

    [DataField]
    public List<GeneFragment> Fragments = new();
}

[RegisterComponent]
public sealed partial class GeneSamplerComponent : Component
{
    [DataField]
    public float Delay = 4f;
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

[RegisterComponent]
public sealed partial class CulturePlateComponent : Component
{
    [DataField]
    public bool IsCulturing;

    [DataField]
    public TimeSpan FinishAt;

    [DataField]
    public float Duration = 90f;

    [DataField]
    public float Purity = 1f;

    [DataField]
    public string Donor = string.Empty;

    [DataField]
    public int PromoterBonus;

    [DataField]
    public List<GeneFragment> Fragments = new();
}

/// <summary>
/// A finished dose. Injecting writes this sequence, not the round's canonical recipe.
/// </summary>
[RegisterComponent]
public sealed partial class GeneCassetteComponent : Component
{
    [DataField]
    public string GeneId = string.Empty;

    [DataField]
    public List<string> Sequence = new();

    [DataField]
    public int InstabilityBonus;

    [DataField]
    public bool Used;

    [DataField]
    public float Delay = 2.5f;
}
