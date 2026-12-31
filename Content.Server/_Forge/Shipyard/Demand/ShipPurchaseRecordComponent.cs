namespace Content.Server._Forge.Shipyard.Demand;

/// <summary>
/// What the current owner paid for this hull. Saved with the grid, so a stay in the account hangar keeps it.
/// </summary>
[RegisterComponent, Access(typeof(ShipDemandSystem))]
public sealed partial class ShipPurchaseRecordComponent : Component
{
    [DataField]
    public int PaidPrice;

    /// <summary>Appraisal at the moment of purchase; anything above it was brought aboard later.</summary>
    [DataField]
    public int PurchaseAppraisal;
}
