namespace Content.Shared._Forge.Pricing;

/// <summary>
/// Trade direction / appraisal mode for a price query.
/// </summary>
public enum PricingTradeSide : byte
{
    Appraise = 0,
    Sell = 1,
    Buy = 2,
}

/// <summary>
/// Context passed through the dynamic pricing pipeline so future economy systems can adjust prices by location,
/// trade side, vendor/pallet entity, or market identifier.
/// </summary>
public readonly record struct PricingContext(
    PricingTradeSide Side,
    EntityUid? GridUid = null,
    EntityUid? StationUid = null,
    EntityUid? SourceUid = null,
    string? MarketId = null)
{
    public static PricingContext Appraise => new(PricingTradeSide.Appraise);

    public static PricingContext ForSell(
        EntityUid? gridUid = null,
        EntityUid? stationUid = null,
        EntityUid? sourceUid = null,
        string? marketId = null)
    {
        return new PricingContext(PricingTradeSide.Sell, gridUid, stationUid, sourceUid, marketId);
    }

    public static PricingContext ForBuy(
        EntityUid? gridUid = null,
        EntityUid? stationUid = null,
        EntityUid? sourceUid = null,
        string? marketId = null)
    {
        return new PricingContext(PricingTradeSide.Buy, gridUid, stationUid, sourceUid, marketId);
    }
}
