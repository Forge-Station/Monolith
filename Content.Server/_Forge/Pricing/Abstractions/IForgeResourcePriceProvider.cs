using Content.Shared._Forge.Pricing;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.Materials;
using Robust.Shared.Prototypes;

namespace Content.Server._Forge.Pricing.Abstractions;

/// <summary>
/// Provides base unit prices for raw resources (materials and reagents).
/// Higher priority providers override lower priority ones.
/// </summary>
public interface IForgeResourcePriceProvider
{
    /// <summary>
    /// Higher priority providers are queried first.
    /// </summary>
    int Priority { get; }

    /// <summary>
    /// True if prices depend on PricingContext (GridUid, StationUid, Side, MarketId).
    /// </summary>
    bool IsContextDependent { get; }

    bool TryGetMaterialUnitPrice(ProtoId<MaterialPrototype> materialId, in PricingContext context, out double unitPrice);

    bool TryGetReagentUnitPrice(ProtoId<ReagentPrototype> reagentId, in PricingContext context, out double unitPrice);
}
