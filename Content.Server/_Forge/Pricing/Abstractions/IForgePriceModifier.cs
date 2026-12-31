using Content.Shared._Forge.Pricing;
using Robust.Shared.Prototypes;

namespace Content.Server._Forge.Pricing.Abstractions;

/// <summary>
/// Mutable state passed through <see cref="IForgePriceModifier"/> stages.
/// </summary>
public struct DynamicPriceModifierArgs
{
    public EntityPrototype Prototype;
    public EntityUid? Entity;
    public PricingContext Context;
    public DynamicPriceSource Source;
    public string? EconomyCategory;
    public double Price;
    public List<PriceModifierEntry>? Breakdown;

    public void ApplyMultiplier(string source, double multiplier)
    {
        if (!double.IsFinite(multiplier) || Math.Abs(multiplier - 1.0) <= 1e-9)
            return;

        Price *= multiplier;
        Breakdown?.Add(new PriceModifierEntry(source, multiplier, 0.0));
    }

    public void ApplyFlatDelta(string source, double delta)
    {
        if (!double.IsFinite(delta) || Math.Abs(delta) <= 1e-9)
            return;

        Price += delta;
        Breakdown?.Add(new PriceModifierEntry(source, 1.0, delta));
    }
}

/// <summary>
/// Pipeline stage that adjusts resolved item prices (e.g. trade side multipliers, macro-economy trends, tariffs).
/// </summary>
public interface IForgePriceModifier
{
    string ModifierId { get; }

    int Order { get; }

    bool IsContextDependent { get; }

    void Apply(ref DynamicPriceModifierArgs args);
}

/// <summary>
/// Broadcast event raised when resolving raw material or reagent unit prices so future economy systems can adjust them.
/// </summary>
[ByRefEvent]
public record struct ForgeResourcePriceEvent(
    string ResourceKind,
    string ResourceId,
    PricingContext Context,
    double UnitPrice,
    bool Handled = false);

/// <summary>
/// Broadcast event raised at the end of the price modifier pipeline so external economy systems can apply dynamic factors.
/// </summary>
[ByRefEvent]
public record struct ForgePriceModifiersEvent(
    EntityPrototype Prototype,
    EntityUid? Entity,
    PricingContext Context,
    DynamicPriceSource Source,
    string? EconomyCategory,
    double Price,
    List<PriceModifierEntry>? Breakdown = null)
{
    public void ApplyMultiplier(string source, double multiplier)
    {
        if (!double.IsFinite(multiplier) || Math.Abs(multiplier - 1.0) <= 1e-9)
            return;

        Price *= multiplier;
        Breakdown?.Add(new PriceModifierEntry(source, multiplier, 0.0));
    }

    public void ApplyFlatDelta(string source, double delta)
    {
        if (!double.IsFinite(delta) || Math.Abs(delta) <= 1e-9)
            return;

        Price += delta;
        Breakdown?.Add(new PriceModifierEntry(source, 1.0, delta));
    }
}

/// <summary>
/// Raised when dynamic pricing cache is invalidated (e.g., economy epoch bump, CVar or prototype change).
/// </summary>
public sealed class ForgePricingInvalidatedEvent : EntityEventArgs
{
    public EntityUid? GridUid { get; }
    public ulong EconomyEpoch { get; }

    public ForgePricingInvalidatedEvent(EntityUid? gridUid, ulong economyEpoch)
    {
        GridUid = gridUid;
        EconomyEpoch = economyEpoch;
    }
}

/// <summary>
/// Raised when a vending machine inventory changes and open UI prices should be refreshed.
/// </summary>
public sealed class ForgeVendingInventoryChangedEvent : EntityEventArgs
{
    public EntityUid VendingMachine { get; }

    public ForgeVendingInventoryChangedEvent(EntityUid vendingMachine)
    {
        VendingMachine = vendingMachine;
    }
}
