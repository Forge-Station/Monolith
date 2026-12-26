using Robust.Shared.Serialization;

namespace Content.Shared._NF.Shipyard.BUI;

[NetSerializable, Serializable]
public sealed class ShipyardConsoleInterfaceState : BoundUserInterfaceState
{
    public int Balance;
    public readonly bool AccessGranted;
    public readonly string? ShipDeedTitle;
    public int ShipSellValue;
    public readonly bool IsTargetIdPresent;
    public readonly byte UiKey;

    public readonly (List<string> available, List<string> unavailable) ShipyardPrototypes;
    public readonly string ShipyardName;
    public readonly bool FreeListings;
    public readonly bool PurchasedWithVoucher; // Forge-change: separate voucher resale UI state from purchase free listings.
    public readonly float SellRate;
    public readonly Dictionary<string, int> Prices; // Forge-Change: current prices that differ from the prototype

    public ShipyardConsoleInterfaceState(
        int balance,
        bool accessGranted,
        string? shipDeedTitle,
        int shipSellValue,
        bool isTargetIdPresent,
        byte uiKey,
        (List<string> available, List<string> unavailable) shipyardPrototypes,
        string shipyardName,
        bool freeListings,
        bool purchasedWithVoucher, // Forge-change
        float sellRate,
        Dictionary<string, int>? prices = null) // Forge-Change
    {
        Balance = balance;
        AccessGranted = accessGranted;
        ShipDeedTitle = shipDeedTitle;
        ShipSellValue = shipSellValue;
        IsTargetIdPresent = isTargetIdPresent;
        UiKey = uiKey;
        ShipyardPrototypes = shipyardPrototypes;
        ShipyardName = shipyardName;
        FreeListings = freeListings;
        PurchasedWithVoucher = purchasedWithVoucher; // Forge-change
        SellRate = sellRate;
        Prices = prices ?? new Dictionary<string, int>(); // Forge-Change
    }

    /// Forge-Change-Start: a price moved while the console was open
    public ShipyardConsoleInterfaceState WithPrices(Dictionary<string, int> prices)
    {
        return new ShipyardConsoleInterfaceState(Balance, AccessGranted, ShipDeedTitle, ShipSellValue, IsTargetIdPresent,
            UiKey, ShipyardPrototypes, ShipyardName, FreeListings, PurchasedWithVoucher, SellRate, prices);
    }
    /// Forge-Change-End
}
