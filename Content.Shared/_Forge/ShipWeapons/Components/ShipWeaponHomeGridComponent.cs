namespace Content.Shared._Forge.ShipWeapons.Components;

/// <summary>
/// Marks a mapped ship weapon as bound to the grid it was originally placed on.
/// </summary>
[RegisterComponent]
public sealed partial class ShipWeaponHomeGridComponent : Component
{
    [ViewVariables(VVAccess.ReadWrite)]
    public EntityUid? HomeGrid;

    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public bool LockToHomeGrid = true;

    /// <summary>
    /// The weapon was saved with a ship that is not its home. <see cref="HomeGrid"/> does not survive a save, so this
    /// keeps the weapon from adopting the ship it is loaded with.
    /// </summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public bool Displaced;
}
