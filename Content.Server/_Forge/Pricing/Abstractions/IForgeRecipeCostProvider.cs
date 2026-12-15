using Content.Shared._Forge.Pricing;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.Lathe.Prototypes;
using Content.Shared.Materials;
using Robust.Shared.Prototypes;

namespace Content.Server._Forge.Pricing.Abstractions;

/// <summary>
/// Candidate recipe cost returned by an <see cref="IForgeRecipeCostProvider"/>.
/// </summary>
public readonly record struct RecipeCostCandidate(
    string ProviderId,
    string RecipeId,
    double RawCost,
    List<RecipeIngredientBreakdown>? Ingredients);

/// <summary>
/// Callback surface provided to <see cref="IForgeRecipeCostProvider"/> implementations for resolving
/// ingredient costs and embedded solutions without duplicating cycle/recursion guards.
/// </summary>
public interface IForgeRecipeResolver
{
    bool DeductEmbeddedSolutionReagents { get; }

    IReadOnlySet<ProtoId<LatheCategoryPrototype>> IgnoredRecipeCategories { get; }

    bool IncludeBreakdown { get; }

    double GetMaterialUnitPrice(ProtoId<MaterialPrototype> materialId, in PricingContext context);

    double GetReagentUnitPrice(ProtoId<ReagentPrototype> reagentId, in PricingContext context);

    bool TryResolveIngredientEntityCost(EntProtoId prototypeId, in PricingContext context, out double unitCost);

    Dictionary<string, double> GetEmbeddedSolutionReagents(EntityPrototype prototype);
}

/// <summary>
/// Produces candidate recipe costs for a target entity prototype (e.g. Lathe, Food/Assembler, Construction).
/// </summary>
public interface IForgeRecipeCostProvider
{
    string ProviderId { get; }

    void RebuildIndex(IPrototypeManager protoMan);

    void CollectCandidates(
        EntityPrototype targetPrototype,
        in PricingContext context,
        IForgeRecipeResolver resolver,
        List<RecipeCostCandidate> results);
}
