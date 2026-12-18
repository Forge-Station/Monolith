using Content.Shared._Forge.Sponsor; // Forge-Change
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared.Silicons.Borgs;

/// <summary>
///  Information relating to a borg's subtype. Should be purely cosmetic.
/// </summary>
[Prototype]
public sealed partial class BorgSubtypePrototype : IPrototype
{
    [IdDataField]
    public required string ID { get; set; }

    /// <summary>
    /// Prototype to display in the selection menu for the subtype.
    /// </summary>
    [DataField]
    public required EntProtoId DummyPrototype;

    /// <summary>
    /// The sprite path belonging to this particular subtype.
    /// </summary>
    [DataField]
    public required ResPath SpritePath;

    // Forge-Change-Start
    /// <summary>
    /// Optional base name for a static skin's body, mind lights (_e, _e_r) and flash light (_l).
    /// Without an override, the specialization supplies its usual sprite states.
    /// </summary>
    [DataField]
    public string? SpriteStateBase;

    /// <summary>
    /// Minimum account sponsor level required to select this cosmetic.
    /// </summary>
    [DataField]
    public SponsorLevel RequiredSponsorLevel = SponsorLevel.None;

    public bool IsAvailableTo(SponsorLevel sponsorLevel) => sponsorLevel >= RequiredSponsorLevel;
    // Forge-Change-End

    /// <summary>
    /// The parent borg type that the subtype will be shown under in the selection menu.
    /// </summary>
    [DataField]
    public required ProtoId<BorgTypePrototype> ParentBorgType = "generic";
}
