using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Pricing.Prototypes;

/// <summary>
/// Configuration profile controlling recipe-based dynamic pricing, exclusions, and trade-side multipliers.
/// </summary>
[Prototype]
public sealed partial class DynamicPricingProfilePrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    /// Base multiplier applied to raw recipe cost.
    /// </summary>
    [DataField]
    public double BaseRecipeMultiplier = 1.0;

    /// <summary>
    /// Multiplier applied when pricing items for purchase (e.g. vending machines).
    /// </summary>
    [DataField]
    public double BuyMultiplier = 1.0;

    /// <summary>
    /// Multiplier applied when pricing items for sale (e.g. cargo pallets).
    /// </summary>
    [DataField]
    public double SellMultiplier = 1.0;

    /// <summary>
    /// Multiplier applied when appraising items neutrally.
    /// </summary>
    [DataField]
    public double AppraiseMultiplier = 1.0;

    /// <summary>
    /// If true, prototypes with explicit StaticPrice price &lt;= 0 keep 0 price unless overridden via DynamicPriceComponent.
    /// </summary>
    [DataField]
    public bool RespectZeroStaticPrice = true;

    /// <summary>
    /// If true, reagents already present in the output prototype's starting solutions are subtracted from recipe reagent cost
    /// so they are not counted twice alongside PricingSystem.GetSolutionsPrice.
    /// </summary>
    [DataField]
    public bool DeductEmbeddedSolutionReagents = true;

    /// <summary>
    /// If true, recipe-derived prices for non-material entities are floored at their PhysicalComposition value.
    /// </summary>
    [DataField]
    public bool EnsureCompositionFloor = true;

    /// <summary>
    /// Minimum price floor applied after multipliers.
    /// </summary>
    [DataField]
    public double MinPrice;

    /// <summary>
    /// Maximum recursion depth when resolving nested entity ingredients in recipes.
    /// </summary>
    [DataField]
    public int MaxRecursionDepth = 8;

    /// <summary>
    /// Optional filter opting matching items out of Auto recipe pricing (falling back to StaticPrice).
    /// Supports prototypes, parents, components, tags, sizes, recipeCategories, economyCategories, and requireAll.
    /// </summary>
    [DataField]
    public DynamicPriceFilter? Blacklist;

    /// <summary>
    /// Optional inline modifier rules evaluated after trade-side multipliers for this profile.
    /// </summary>
    [DataField]
    public List<DynamicPriceModifierRule> Modifiers = new();
}
