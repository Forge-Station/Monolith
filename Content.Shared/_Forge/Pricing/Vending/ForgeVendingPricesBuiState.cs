using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Pricing.Vending;

/// <summary>
/// Server-authoritative item prices pushed to open vending machine UIs.
/// </summary>
[Serializable, NetSerializable]
public sealed class ForgeVendingPricesBuiState : BoundUserInterfaceState
{
    public readonly Dictionary<string, int> Prices;

    public ForgeVendingPricesBuiState(Dictionary<string, int> prices)
    {
        Prices = prices;
    }
}
