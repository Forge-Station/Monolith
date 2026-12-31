using Content.Server._Forge.Pricing.Abstractions;
using Content.Shared._Forge.Pricing;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.Materials;
using Robust.Shared.Prototypes;

namespace Content.Server._Forge.Pricing.Providers;

/// <summary>
/// Default resource price provider reading static prototype unit prices for materials and reagents.
/// </summary>
public sealed class PrototypeResourcePriceProvider : IForgeResourcePriceProvider
{
    private readonly IPrototypeManager _protoMan;

    public PrototypeResourcePriceProvider(IPrototypeManager protoMan)
    {
        _protoMan = protoMan;
    }

    public int Priority => 0;

    public bool IsContextDependent => false;

    public bool TryGetMaterialUnitPrice(ProtoId<MaterialPrototype> materialId, in PricingContext context, out double unitPrice)
    {
        if (_protoMan.TryIndex(materialId, out var material))
        {
            unitPrice = double.IsFinite(material.Price) ? Math.Max(0.0, material.Price) : 0.0;
            return true;
        }

        unitPrice = 0.0;
        return false;
    }

    public bool TryGetReagentUnitPrice(ProtoId<ReagentPrototype> reagentId, in PricingContext context, out double unitPrice)
    {
        if (_protoMan.TryIndex(reagentId, out var reagent))
        {
            unitPrice = double.IsFinite(reagent.PricePerUnit) ? Math.Max(0.0, reagent.PricePerUnit) : 0.0;
            return true;
        }

        unitPrice = 0.0;
        return false;
    }
}
