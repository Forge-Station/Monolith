using Content.Shared.Humanoid;
using Content.Shared.Humanoid.Markings;
using Content.Shared.Humanoid.Prototypes;
using Content.Shared.Polymorph;
using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Genetics;

/// <summary>
/// A human DNA mutation that can be discovered, isolated, and injected.
/// </summary>
[Prototype]
public sealed partial class GenePrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = string.Empty;

    [DataField(required: true)]
    public LocId Name { get; private set; }

    [DataField]
    public LocId Description { get; private set; } = string.Empty;

    [DataField]
    public GeneQuality Quality { get; private set; } = GeneQuality.Neutral;

    /// <summary>
    /// Instability added while this gene is active. Too much instability causes collapse (extra disabilities / cellular damage).
    /// </summary>
    [DataField]
    public int Instability { get; private set; }

    /// <summary>
    /// Relative chance this gene appears from irradiation.
    /// </summary>
    [DataField]
    public float Weight { get; private set; } = 1f;

    /// <summary>
    /// Only one copy; activating again is a no-op.
    /// </summary>
    [DataField]
    public bool Unique { get; private set; } = true;

    [DataField]
    public HashSet<ProtoId<GenePrototype>> Conflicts { get; private set; } = new();

    /// <summary>
    /// The branch this gene is always found on. Its primer aims mutagen at it.
    /// Only the recipe changes from round to round.
    /// </summary>
    [DataField]
    public GeneBranch Branch { get; private set; } = GeneBranch.Physical;

    /// <summary>
    /// Optional entity transformations applied when this gene expresses. One is picked per shift.
    /// </summary>
    [DataField]
    public List<ProtoId<PolymorphPrototype>> PolymorphPool { get; private set; } = new();

    /// <summary>
    /// Optional forced markings (tails, horns, wings). One is picked per shift.
    /// </summary>
    [DataField]
    public List<ProtoId<MarkingPrototype>> MarkingPool { get; private set; } = new();

    /// <summary>
    /// Has no effect any more: every gene lives on <see cref="Branch"/>. Kept so existing prototypes still load.
    /// </summary>
    [DataField]
    public bool LockBranch { get; private set; }

    /// <summary>
    /// Rewrite the whole body into this species when the gene expresses.
    /// </summary>
    [DataField]
    public ProtoId<SpeciesPrototype>? SpeciesTarget { get; private set; }

    /// <summary>
    /// Rewrite the whole body into a round-start species picked for this shift.
    /// </summary>
    [DataField]
    public bool SpeciesForm { get; private set; }

    /// <summary>
    /// Replace one body region (head, chest, arm, or leg) with another species' sprites, picked for this shift.
    /// </summary>
    [DataField]
    public bool ReplaceLimb { get; private set; }

    /// <summary>
    /// Redraws the whole body with these layers. Every other layer of the species, hair included, is hidden.
    /// </summary>
    [DataField]
    public Dictionary<HumanoidVisualLayers, ProtoId<HumanoidSpeciesSpriteLayer>> BodySprites { get; private set; } = new();

    /// <summary>
    /// What <see cref="BodySprites"/> puts on the layers it hides.
    /// </summary>
    [DataField]
    public ProtoId<HumanoidSpeciesSpriteLayer> HiddenSprite { get; private set; } = "GeneFleshEmpty";

    /// <summary>
    /// How many leading branch blocks must match the round recipe to assemble this gene.
    /// </summary>
    [DataField]
    public int SequenceLength { get; private set; } = 4;

    /// <summary>
    /// This mutation is not written on a branch. It appears when the codes of <see cref="Parents"/> are crossed.
    /// </summary>
    [DataField]
    public bool Complex { get; private set; }

    /// <summary>
    /// The two entity prototypes whose codon lines splice into this mutation.
    /// </summary>
    [DataField]
    public List<EntProtoId> Parents { get; private set; } = new();

    [DataField]
    public Color OverlayColor { get; private set; } = Color.Transparent;

    /// <summary>
    /// Paints the owner's screen. Only vision defects should set this.
    /// A body rewrite or a useful gene must not cloud sight.
    /// </summary>
    [DataField]
    public bool ScreenTint { get; private set; }

    [DataField]
    public Color GlowColor { get; private set; } = Color.Transparent;

    [DataField]
    public float GlowEnergy { get; private set; }

    [DataField]
    public float VisualScale { get; private set; } = 1f;

    [DataField]
    public bool VisualFlicker { get; private set; }

    /// <summary>
    /// Components copied onto the mob when the gene becomes active.
    /// Server-only so client prototype load does not require server components.
    /// </summary>
    [DataField(serverOnly: true)]
    public ComponentRegistry? Components;
}
