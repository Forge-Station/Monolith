using Content.Shared.Item;
using Content.Shared.Lathe.Prototypes;
using Content.Shared.Tag;
using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Pricing.Prototypes;

/// <summary>
/// Whitelist/blacklist filter matching an item prototype by ID, parent hierarchy, components,
/// tags, item size, recipe category, or economy category.
/// </summary>
[DataDefinition]
public sealed partial class DynamicPriceFilter
{
    /// <summary>
    /// Exact entity prototype IDs to match.
    /// </summary>
    [DataField]
    public HashSet<EntProtoId>? Prototypes;

    /// <summary>
    /// Ancestor prototype IDs to match (including abstract bases such as BaseWeaponPistol).
    /// </summary>
    [DataField]
    public HashSet<string>? Parents;

    /// <summary>
    /// Component names (without the "Component" suffix) to match on the entity prototype.
    /// </summary>
    [DataField]
    public List<string>? Components;

    /// <summary>
    /// Tags (from TagComponent) to match on the entity prototype.
    /// </summary>
    [DataField]
    public List<ProtoId<TagPrototype>>? Tags;

    /// <summary>
    /// Item sizes (from ItemComponent.Size) to match on the entity prototype.
    /// </summary>
    [DataField]
    public List<ProtoId<ItemSizePrototype>>? Sizes;

    /// <summary>
    /// Lathe recipe categories of the winning recipe to match.
    /// </summary>
    [DataField]
    public List<ProtoId<LatheCategoryPrototype>>? RecipeCategories;

    /// <summary>
    /// Economy categories (from DynamicPriceComponent.EconomyCategory) to match.
    /// </summary>
    [DataField]
    public HashSet<string>? EconomyCategories;

    /// <summary>
    /// If false (default), matching any non-empty criterion passes the filter (OR).
    /// If true, all specified criteria must match (AND).
    /// </summary>
    [DataField]
    public bool RequireAll;

    public bool HasCriteria()
    {
        return (Prototypes is { Count: > 0 }) ||
               (Parents is { Count: > 0 }) ||
               (Components is { Count: > 0 }) ||
               (Tags is { Count: > 0 }) ||
               (Sizes is { Count: > 0 }) ||
               (RecipeCategories is { Count: > 0 }) ||
               (EconomyCategories is { Count: > 0 });
    }
}

/// <summary>
/// Inline dynamic pricing modifier rule configurable directly inside <see cref="DynamicPricingProfilePrototype.Modifiers"/>.
/// </summary>
[DataDefinition]
public sealed partial class DynamicPriceModifierRule
{
    [DataField]
    public string Id = string.Empty;

    [DataField]
    public bool Enabled = true;

    [DataField]
    public int Order;

    [DataField]
    public DynamicPriceFilter? Whitelist;

    [DataField]
    public DynamicPriceFilter? Blacklist;

    [DataField]
    public HashSet<PricingTradeSide>? Sides;

    [DataField]
    public HashSet<DynamicPriceSource>? Sources;

    [DataField]
    public double Multiplier = 1.0;

    [DataField]
    public double FlatDelta;

    [DataField]
    public double? OverridePrice;

    [DataField]
    public double? MinPrice;

    [DataField]
    public double? MaxPrice;
}

/// <summary>
/// Standalone YAML prototype for configuring dynamic price modifiers targeting a single item or filtered group.
/// </summary>
[Prototype]
public sealed partial class DynamicPriceModifierPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField]
    public bool Enabled = true;

    [DataField]
    public int Order;

    /// <summary>
    /// Optional set of profile IDs this modifier applies to. Null or empty applies to all profiles.
    /// </summary>
    [DataField]
    public HashSet<ProtoId<DynamicPricingProfilePrototype>>? Profiles;

    [DataField]
    public DynamicPriceFilter? Whitelist;

    [DataField]
    public DynamicPriceFilter? Blacklist;

    [DataField]
    public HashSet<PricingTradeSide>? Sides;

    [DataField]
    public HashSet<DynamicPriceSource>? Sources;

    [DataField]
    public double Multiplier = 1.0;

    [DataField]
    public double FlatDelta;

    [DataField]
    public double? OverridePrice;

    [DataField]
    public double? MinPrice;

    [DataField]
    public double? MaxPrice;
}
