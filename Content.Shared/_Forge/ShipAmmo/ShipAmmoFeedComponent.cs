using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.ShipAmmo;

/// <summary>
/// Feed profile of a ship gun. Added when someone sets a profile. A gun without it feeds
/// <see cref="ShipAmmoFeedMode.WhenEmpty"/> with whatever ammo fits.
/// </summary>
[RegisterComponent]
public sealed partial class ShipAmmoFeedComponent : Component
{
    [DataField]
    public ShipAmmoFeedMode Mode = ShipAmmoFeedMode.WhenEmpty;

    /// <summary>Ammo this gun is fed with. Null lets the loader pick, keeping the type already loaded.</summary>
    [DataField]
    public EntProtoId? PreferredAmmo;
}
