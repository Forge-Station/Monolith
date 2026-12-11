using Robust.Shared.GameStates;

namespace Content.Shared._Forge.Weapons;

/// <summary>
/// Scales hitscan beam damage dealt to ships: hull/armor entities on a shuttle grid
/// (<c>HitscanBasicDamageSystem</c>) and the shield pool (<c>ShipShieldsSystem</c>).
/// Targets off shuttle grids (asteroid rock, ore) take full damage, so mining is unaffected.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class HitscanShipDamageMultiplierComponent : Component
{
    [DataField]
    public float Multiplier = 0.3f;
}
