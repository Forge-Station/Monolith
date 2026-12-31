namespace Content.Server._Forge.Shipyard.Hangar;

/// <summary>
/// A self-built hull kept in a company hangar. It stays company property while it flies: it cannot be
/// sold or moved into a personal hangar. Saved with the grid.
/// </summary>
[RegisterComponent]
public sealed partial class CompanyHangarShipComponent : Component
{
    [DataField]
    public string CompanyId = string.Empty;
}
