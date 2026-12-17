namespace Content.Shared._Forge.Pricing;

/// <summary>
/// Indicates how the base price slot of a prototype or entity was resolved.
/// </summary>
public enum DynamicPriceSource : byte
{
    None = 0,
    Recipe = 1,
    StaticFallback = 2,
    ComponentOverride = 3,
    ZeroStaticRespected = 4,
}

/// <summary>
/// Single ingredient contribution inside a resolved recipe price.
/// </summary>
public readonly record struct RecipeIngredientBreakdown(
    string Kind,
    string Id,
    double Quantity,
    double UnitPrice,
    double TotalPrice);

/// <summary>
/// Single economic or runtime modifier applied on top of a resolved base price.
/// </summary>
public readonly record struct PriceModifierEntry(
    string Source,
    double Multiplier,
    double FlatDelta);

/// <summary>
/// Full breakdown of a dynamic price resolution for diagnostics, tests, and market UIs.
/// </summary>
public sealed class DynamicPriceResult
{
    public double BasePrice { get; init; }
    public double FinalPrice { get; init; }
    public DynamicPriceSource Source { get; init; }
    public string? WinningProviderId { get; init; }
    public string? WinningRecipeId { get; init; }
    public IReadOnlyList<RecipeIngredientBreakdown> Ingredients { get; init; } = Array.Empty<RecipeIngredientBreakdown>();
    public IReadOnlyList<PriceModifierEntry> Modifiers { get; init; } = Array.Empty<PriceModifierEntry>();
}
