namespace Content.Server._Forge.Shipyard.Hangar;

/// <summary>
/// People restored from the account hangar who have not been put on this ship's allow list yet, because their
/// character is not in the round. Lives on the grid; round state, never saved with it.
/// </summary>
[RegisterComponent]
public sealed partial class ForgeHangarTrustedComponent : Component
{
    [ViewVariables]
    public List<HangarTrustedPerson> Pending = new();
}
