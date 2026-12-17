namespace Content.Shared._Forge.Pricing.Components;

/// <summary>
/// Controls how dynamic recipe pricing treats an entity prototype.
/// </summary>
public enum DynamicPriceMode : byte
{
    /// <summary>
    /// Prefer recipe cost over StaticPrice, respecting profile exclusions and zero StaticPrice.
    /// </summary>
    Auto = 0,

    /// <summary>
    /// Always prefer recipe cost even if StaticPrice is zero or profile exclusions would normally apply.
    /// </summary>
    ForceRecipe = 1,

    /// <summary>
    /// Use a fixed price (OverridePrice if set, otherwise StaticPrice), ignoring recipes.
    /// </summary>
    Fixed = 2,

    /// <summary>
    /// Opt out of dynamic pricing completely and return StaticPrice as-is.
    /// </summary>
    Disabled = 3,
}

/// <summary>
/// Optional per-prototype configuration for dynamic recipe pricing and future economy categorization.
/// </summary>
[RegisterComponent]
public sealed partial class DynamicPriceComponent : Component
{
    [DataField]
    public DynamicPriceMode Mode = DynamicPriceMode.Auto;

    /// <summary>
    /// Fixed base price override (used when Mode is Fixed, or as fallback when ForceRecipe has no recipe).
    /// </summary>
    [DataField]
    public double? OverridePrice;

    /// <summary>
    /// Multiplier applied to the resolved recipe cost before global economy modifiers.
    /// </summary>
    [DataField]
    public double CostMultiplier = 1.0;

    /// <summary>
    /// Flat markup added to the resolved recipe cost before global economy modifiers.
    /// </summary>
    [DataField]
    public double FlatMarkup;

    /// <summary>
    /// Optional market/economy group tag for future macro-economy modifiers.
    /// </summary>
    [DataField]
    public string? EconomyCategory;
}
