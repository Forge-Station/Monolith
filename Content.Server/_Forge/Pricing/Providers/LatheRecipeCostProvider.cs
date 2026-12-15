using Content.Server._Forge.Pricing.Abstractions;
using Content.Shared._Forge.Pricing;
using Content.Shared.Lathe.Prototypes;
using Content.Shared.Research.Prototypes;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Server._Forge.Pricing.Providers;

/// <summary>
/// Resolves production cost candidates from <see cref="LatheRecipePrototype"/> definitions
/// (materials, nested entity ingredients, and reagents).
/// </summary>
public sealed class LatheRecipeCostProvider : IForgeRecipeCostProvider
{
    private readonly Dictionary<string, List<LatheRecipePrototype>> _recipesByResult = new();

    public string ProviderId => "Lathe";

    public void RebuildIndex(IPrototypeManager protoMan)
    {
        _recipesByResult.Clear();

        foreach (var recipe in protoMan.EnumeratePrototypes<LatheRecipePrototype>())
        {
            if (recipe.Abstract || recipe.Result is not { } resultId)
                continue;

            if (recipe.Materials.Count == 0 && recipe.Entities.Count == 0 && recipe.Reagents.Count == 0)
                continue;

            _recipesByResult.GetOrNew(resultId).Add(recipe);
        }
    }

    public void CollectCandidates(
        EntityPrototype targetPrototype,
        in PricingContext context,
        IForgeRecipeResolver resolver,
        List<RecipeCostCandidate> results)
    {
        if (!_recipesByResult.TryGetValue(targetPrototype.ID, out var recipes))
            return;

        Dictionary<string, double>? embeddedReagents = null;

        foreach (var recipe in recipes)
        {
            if (IsCategoryIgnored(recipe, resolver.IgnoredRecipeCategories))
                continue;

            var breakdown = resolver.IncludeBreakdown ? new List<RecipeIngredientBreakdown>() : null;
            var grossTotal = 0.0;
            var netTotal = 0.0;
            var valid = true;

            foreach (var (matId, amount) in recipe.Materials)
            {
                if (amount <= 0)
                    continue;

                var unit = resolver.GetMaterialUnitPrice(matId, context);
                var lineTotal = amount * unit;
                if (!double.IsFinite(lineTotal) || lineTotal < 0.0)
                {
                    valid = false;
                    break;
                }

                grossTotal += lineTotal;
                netTotal += lineTotal;
                breakdown?.Add(new RecipeIngredientBreakdown("Material", matId, amount, unit, lineTotal));
            }

            if (!valid)
                continue;

            foreach (var (reagentId, amount) in recipe.Reagents)
            {
                var rawAmount = amount.Double();
                if (rawAmount <= 0.0)
                    continue;

                var unit = resolver.GetReagentUnitPrice(reagentId, context);
                var grossLineTotal = rawAmount * unit;
                if (!double.IsFinite(grossLineTotal) || grossLineTotal < 0.0)
                {
                    valid = false;
                    break;
                }

                grossTotal += grossLineTotal;

                var effectiveAmount = rawAmount;
                if (resolver.DeductEmbeddedSolutionReagents)
                {
                    embeddedReagents ??= resolver.GetEmbeddedSolutionReagents(targetPrototype);
                    if (embeddedReagents.TryGetValue(reagentId, out var embeddedAmount))
                        effectiveAmount = Math.Max(0.0, rawAmount - embeddedAmount);
                }

                var netLineTotal = effectiveAmount * unit;
                netTotal += netLineTotal;
                breakdown?.Add(new RecipeIngredientBreakdown("Reagent", reagentId, effectiveAmount, unit, netLineTotal));
            }

            if (!valid)
                continue;

            foreach (var (entProtoId, count) in recipe.Entities)
            {
                if (count <= 0)
                    continue;

                if (!resolver.TryResolveIngredientEntityCost(entProtoId, context, out var unitCost))
                {
                    valid = false;
                    break;
                }

                var lineTotal = count * unitCost;
                if (!double.IsFinite(lineTotal) || lineTotal < 0.0)
                {
                    valid = false;
                    break;
                }

                grossTotal += lineTotal;
                netTotal += lineTotal;
                breakdown?.Add(new RecipeIngredientBreakdown("Entity", entProtoId, count, unitCost, lineTotal));
            }

            if (!valid || grossTotal <= 0.0 || !double.IsFinite(netTotal) || netTotal < 0.0)
                continue;

            results.Add(new RecipeCostCandidate(ProviderId, recipe.ID, netTotal, breakdown));
        }
    }

    private static bool IsCategoryIgnored(
        LatheRecipePrototype recipe,
        IReadOnlySet<ProtoId<LatheCategoryPrototype>> ignoredCategories)
    {
        if (ignoredCategories.Count == 0 || recipe.Categories.Count == 0)
            return false;

        foreach (var category in recipe.Categories)
        {
            if (ignoredCategories.Contains(category))
                return true;
        }

        return false;
    }
}
