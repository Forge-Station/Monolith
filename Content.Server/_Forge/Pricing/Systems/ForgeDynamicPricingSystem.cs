using System.Linq;
using Content.Server._Forge.Pricing.Abstractions;
using Content.Server._Forge.Pricing.Providers;
using Content.Shared._Forge.CCVars;
using Content.Shared._Forge.Pricing;
using Content.Shared._Forge.Pricing.Components;
using Content.Shared._Forge.Pricing.Prototypes;
using Content.Shared.Cargo.Components;
using Content.Shared.Chemistry.Components.SolutionManager;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.GameTicking;
using Content.Shared.Lathe.Prototypes;
using Content.Shared.Materials;
using Content.Shared.Research.Prototypes;
using Content.Shared.Stacks;
using Robust.Shared.Configuration;
using Robust.Shared.Prototypes;

namespace Content.Server._Forge.Pricing.Systems;

/// <summary>
/// Central facade for dynamic recipe-based pricing, resource price resolution, economic modifiers,
/// versioned caching, and price breakdown inspection.
/// </summary>
public sealed partial class ForgeDynamicPricingSystem : EntitySystem
{
    private const string DefaultProfileId = "ForgeDefaultPricingProfile";
    private static readonly IReadOnlySet<ProtoId<LatheCategoryPrototype>> EmptyIgnoredCategories = new HashSet<ProtoId<LatheCategoryPrototype>>();

    [Dependency] private IPrototypeManager _protoMan = default!;
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IComponentFactory _compFactory = default!;
    [Dependency] private SharedSolutionContainerSystem _solutionContainer = default!;

    private readonly List<IForgeResourcePriceProvider> _resourceProviders = new();
    private readonly List<IForgeRecipeCostProvider> _recipeProviders = new();
    private readonly List<IForgePriceModifier> _modifiers = new();
    private readonly Dictionary<PricingCacheKey, DynamicPriceResult> _prototypeCache = new();

    private PrototypeResourcePriceProvider? _defaultResourceProvider;
    private LatheRecipeCostProvider? _defaultRecipeProvider;

    private string _staticPriceCompName = string.Empty;
    private string _stackPriceCompName = string.Empty;
    private string _stackCompName = string.Empty;
    private string _materialCompName = string.Empty;
    private string _physicalCompName = string.Empty;
    private string _dynamicPriceCompName = string.Empty;

    private bool _enabled = true;
    private string _profileId = DefaultProfileId;
    private float _recipeCostMultiplier = 1.0f;
    private ulong _economyEpoch = 1;

    public ulong EconomyEpoch => _economyEpoch;

    public override void Initialize()
    {
        base.Initialize();

        _staticPriceCompName = _compFactory.GetComponentName<StaticPriceComponent>();
        _stackPriceCompName = _compFactory.GetComponentName<StackPriceComponent>();
        _stackCompName = _compFactory.GetComponentName<StackComponent>();
        _materialCompName = _compFactory.GetComponentName<MaterialComponent>();
        _physicalCompName = _compFactory.GetComponentName<PhysicalCompositionComponent>();
        _dynamicPriceCompName = _compFactory.GetComponentName<DynamicPriceComponent>();

        _defaultResourceProvider = new PrototypeResourcePriceProvider(_protoMan);
        _resourceProviders.Add(_defaultResourceProvider);

        _defaultRecipeProvider = new LatheRecipeCostProvider();
        _defaultRecipeProvider.RebuildIndex(_protoMan);
        _recipeProviders.Add(_defaultRecipeProvider);

        _cfg.OnValueChanged(ForgeCCVars.DynamicPricingEnabled, OnEnabledChanged, invokeImmediately: true);
        _cfg.OnValueChanged(ForgeCCVars.DynamicPricingProfile, OnProfileChanged, invokeImmediately: true);
        _cfg.OnValueChanged(ForgeCCVars.DynamicPricingRecipeMultiplier, OnMultiplierChanged, invokeImmediately: true);

        SubscribeLocalEvent<PrototypesReloadedEventArgs>(OnPrototypesReloaded);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundRestart);
    }

    public override void Shutdown()
    {
        _cfg.UnsubValueChanged(ForgeCCVars.DynamicPricingEnabled, OnEnabledChanged);
        _cfg.UnsubValueChanged(ForgeCCVars.DynamicPricingProfile, OnProfileChanged);
        _cfg.UnsubValueChanged(ForgeCCVars.DynamicPricingRecipeMultiplier, OnMultiplierChanged);

        base.Shutdown();
    }

    private void OnEnabledChanged(bool value)
    {
        _enabled = value;
        InvalidateEconomyCache();
    }

    private void OnProfileChanged(string value)
    {
        _profileId = value;
        InvalidateEconomyCache();
    }

    private void OnMultiplierChanged(float value)
    {
        _recipeCostMultiplier = float.IsFinite(value) && value >= 0f ? value : 1.0f;
        InvalidateEconomyCache();
    }

    private void OnPrototypesReloaded(PrototypesReloadedEventArgs args)
    {
        if (args.WasModified<LatheRecipePrototype>() ||
            args.WasModified<EntityPrototype>() ||
            args.WasModified<MaterialPrototype>() ||
            args.WasModified<ReagentPrototype>() ||
            args.WasModified<DynamicPricingProfilePrototype>())
        {
            foreach (var provider in _recipeProviders)
            {
                provider.RebuildIndex(_protoMan);
            }

            InvalidateEconomyCache();
        }
    }

    private void OnRoundRestart(RoundRestartCleanupEvent args)
    {
        InvalidateEconomyCache();
    }

    public void RegisterResourceProvider(IForgeResourcePriceProvider provider)
    {
        if (_resourceProviders.Contains(provider))
            return;

        _resourceProviders.Add(provider);
        _resourceProviders.Sort((a, b) => b.Priority.CompareTo(a.Priority));
        InvalidateEconomyCache();
    }

    public bool UnregisterResourceProvider(IForgeResourcePriceProvider provider)
    {
        if (!_resourceProviders.Remove(provider))
            return false;

        InvalidateEconomyCache();
        return true;
    }

    public void RegisterRecipeProvider(IForgeRecipeCostProvider provider)
    {
        if (_recipeProviders.Contains(provider))
            return;

        provider.RebuildIndex(_protoMan);
        _recipeProviders.Add(provider);
        InvalidateEconomyCache();
    }

    public bool UnregisterRecipeProvider(IForgeRecipeCostProvider provider)
    {
        if (!_recipeProviders.Remove(provider))
            return false;

        InvalidateEconomyCache();
        return true;
    }

    public void RegisterPriceModifier(IForgePriceModifier modifier)
    {
        if (_modifiers.Contains(modifier))
            return;

        _modifiers.Add(modifier);
        _modifiers.Sort((a, b) => a.Order.CompareTo(b.Order));
        InvalidateEconomyCache();
    }

    public bool UnregisterPriceModifier(IForgePriceModifier modifier)
    {
        if (!_modifiers.Remove(modifier))
            return false;

        InvalidateEconomyCache();
        return true;
    }

    /// <summary>
    /// Increments the economy epoch, clears cached prototype calculations, and notifies listeners (such as vending UI sync).
    /// </summary>
    public void InvalidateEconomyCache(EntityUid? gridUid = null)
    {
        _economyEpoch++;
        _prototypeCache.Clear();
        RaiseLocalEvent(new ForgePricingInvalidatedEvent(gridUid, _economyEpoch));
    }

    public DynamicPricingProfilePrototype? GetActiveProfile()
    {
        if (!string.IsNullOrEmpty(_profileId) &&
            _protoMan.TryIndex<DynamicPricingProfilePrototype>(_profileId, out var profile))
        {
            return profile;
        }

        if (_protoMan.TryIndex<DynamicPricingProfilePrototype>(DefaultProfileId, out var defaultProfile))
            return defaultProfile;

        return null;
    }

    public double GetMaterialUnitPrice(ProtoId<MaterialPrototype> materialId, in PricingContext context)
    {
        var unitPrice = 0.0;
        foreach (var provider in _resourceProviders)
        {
            if (provider.TryGetMaterialUnitPrice(materialId, context, out var resolved))
            {
                unitPrice = resolved;
                break;
            }
        }

        var ev = new ForgeResourcePriceEvent("Material", materialId, context, unitPrice);
        RaiseLocalEvent(ref ev);
        unitPrice = ev.UnitPrice;

        return double.IsFinite(unitPrice) ? Math.Max(0.0, unitPrice) : 0.0;
    }

    public double GetReagentUnitPrice(ProtoId<ReagentPrototype> reagentId, in PricingContext context)
    {
        var unitPrice = 0.0;
        foreach (var provider in _resourceProviders)
        {
            if (provider.TryGetReagentUnitPrice(reagentId, context, out var resolved))
            {
                unitPrice = resolved;
                break;
            }
        }

        var ev = new ForgeResourcePriceEvent("Reagent", reagentId, context, unitPrice);
        RaiseLocalEvent(ref ev);
        unitPrice = ev.UnitPrice;

        return double.IsFinite(unitPrice) ? Math.Max(0.0, unitPrice) : 0.0;
    }

    /// <summary>
    /// Resolves the base price slot (replacing StaticPrice.Price) for an entity prototype using the cached pipeline.
    /// </summary>
    public double ResolveBasePrice(EntityPrototype prototype, in PricingContext context)
    {
        return ResolvePrototypeCached(prototype, context).FinalPrice;
    }

    /// <summary>
    /// Resolves the base price slot (replacing StaticPrice.Price) for a live entity, including stack scaling and runtime modifiers.
    /// </summary>
    public double ResolveBasePrice(EntityUid uid, in PricingContext context)
    {
        if (!_enabled)
        {
            var disabledPrice = TryComp<StaticPriceComponent>(uid, out var disabledStatic)
                ? disabledStatic.Price
                : 0.0;
            if (TryComp<DynamicPriceModifierComponent>(uid, out var disabledMod))
                disabledPrice = disabledPrice * disabledMod.Multiplier + disabledMod.FlatOffset;
            return ClampPrice(disabledPrice);
        }

        if (HasComp<MaterialComponent>(uid) && HasComp<PhysicalCompositionComponent>(uid))
            return 0.0;

        var meta = MetaData(uid);
        var proto = meta.EntityPrototype;

        double price;
        if (proto != null)
        {
            var resolved = ResolvePrototypeCached(proto, context);
            price = resolved.FinalPrice;

            // If this entity uses DynamicPriceMode.Disabled, honor StaticPrice directly without runtime modifiers.
            if (TryGetPrototypeComponent<DynamicPriceComponent>(proto, _dynamicPriceCompName, out var dynProto) &&
                dynProto.Mode == DynamicPriceMode.Disabled)
            {
                return ClampPrice(TryComp<StaticPriceComponent>(uid, out var sp) ? sp.Price : price);
            }

            if (TryComp<StackComponent>(uid, out var stack) &&
                !HasComp<StackPriceComponent>(uid) &&
                TryGetPrototypeComponent<StackComponent>(proto, _stackCompName, out var protoStack) &&
                protoStack.Count > 0 &&
                stack.Count != protoStack.Count)
            {
                price *= (double) stack.Count / protoStack.Count;
            }
        }
        else
        {
            price = TryComp<StaticPriceComponent>(uid, out var rawStatic) ? rawStatic.Price : 0.0;
        }

        if (TryComp<DynamicPriceModifierComponent>(uid, out var runtimeMod))
            price = price * runtimeMod.Multiplier + runtimeMod.FlatOffset;

        return ClampPrice(price);
    }

    /// <summary>
    /// Produces an uncached, full breakdown of prototype price resolution.
    /// </summary>
    public DynamicPriceResult InspectPrototypePrice(EntityPrototype prototype, in PricingContext context)
    {
        var visiting = new HashSet<string>(StringComparer.Ordinal);
        return ResolvePrototypeInternal(prototype, context, entity: null, visiting, depth: 0, includeBreakdown: true, out _);
    }

    /// <summary>
    /// Produces a full breakdown of live entity price resolution (including stack scaling and DynamicPriceModifierComponent).
    /// </summary>
    public DynamicPriceResult InspectEntityPrice(EntityUid uid, in PricingContext context)
    {
        var proto = MetaData(uid).EntityPrototype;
        if (proto == null)
        {
            var rawStatic = TryComp<StaticPriceComponent>(uid, out var sp) ? sp.Price : 0.0;
            var modList = new List<PriceModifierEntry>();
            var finalNoProto = rawStatic;
            if (TryComp<DynamicPriceModifierComponent>(uid, out var mod))
            {
                if (Math.Abs(mod.Multiplier - 1.0) > 1e-9)
                {
                    finalNoProto *= mod.Multiplier;
                    modList.Add(new PriceModifierEntry("EntityModifier:DynamicPriceModifier", mod.Multiplier, 0.0));
                }

                if (Math.Abs(mod.FlatOffset) > 1e-9)
                {
                    finalNoProto += mod.FlatOffset;
                    modList.Add(new PriceModifierEntry("EntityModifier:DynamicPriceModifierOffset", 1.0, mod.FlatOffset));
                }
            }

            return new DynamicPriceResult
            {
                BasePrice = rawStatic,
                FinalPrice = ClampPrice(finalNoProto),
                Source = rawStatic > 0.0 ? DynamicPriceSource.StaticFallback : DynamicPriceSource.None,
                Modifiers = modList,
            };
        }

        var visiting = new HashSet<string>(StringComparer.Ordinal);
        var baseResult = ResolvePrototypeInternal(proto, context, uid, visiting, depth: 0, includeBreakdown: true, out _);

        if (!_enabled || (HasComp<MaterialComponent>(uid) && HasComp<PhysicalCompositionComponent>(uid)))
            return baseResult;

        if (TryGetPrototypeComponent<DynamicPriceComponent>(proto, _dynamicPriceCompName, out var dynProto) &&
            dynProto.Mode == DynamicPriceMode.Disabled)
        {
            return baseResult;
        }

        var price = baseResult.FinalPrice;
        var modifiers = baseResult.Modifiers.ToList();

        if (TryComp<StackComponent>(uid, out var stack) &&
            !HasComp<StackPriceComponent>(uid) &&
            TryGetPrototypeComponent<StackComponent>(proto, _stackCompName, out var protoStack) &&
            protoStack.Count > 0 &&
            stack.Count != protoStack.Count)
        {
            var factor = (double) stack.Count / protoStack.Count;
            price *= factor;
            modifiers.Add(new PriceModifierEntry("StackScale", factor, 0.0));
        }

        if (TryComp<DynamicPriceModifierComponent>(uid, out var runtimeMod))
        {
            if (Math.Abs(runtimeMod.Multiplier - 1.0) > 1e-9)
            {
                price *= runtimeMod.Multiplier;
                modifiers.Add(new PriceModifierEntry("EntityModifier:DynamicPriceModifier", runtimeMod.Multiplier, 0.0));
            }

            if (Math.Abs(runtimeMod.FlatOffset) > 1e-9)
            {
                price += runtimeMod.FlatOffset;
                modifiers.Add(new PriceModifierEntry("EntityModifier:DynamicPriceModifierOffset", 1.0, runtimeMod.FlatOffset));
            }
        }

        return new DynamicPriceResult
        {
            BasePrice = baseResult.BasePrice,
            FinalPrice = ClampPrice(price),
            Source = baseResult.Source,
            WinningProviderId = baseResult.WinningProviderId,
            WinningRecipeId = baseResult.WinningRecipeId,
            Ingredients = baseResult.Ingredients,
            Modifiers = modifiers,
        };
    }

    private DynamicPriceResult ResolvePrototypeCached(EntityPrototype prototype, in PricingContext context)
    {
        var key = new PricingCacheKey(
            prototype.ID,
            context.Side,
            context.GridUid,
            context.StationUid,
            context.MarketId,
            _economyEpoch);

        if (_prototypeCache.TryGetValue(key, out var cached))
            return cached;

        var visiting = new HashSet<string>(StringComparer.Ordinal);
        var resolved = ResolvePrototypeInternal(prototype, context, entity: null, visiting, depth: 0, includeBreakdown: false, out _);
        _prototypeCache[key] = resolved;
        return resolved;
    }

    private DynamicPriceResult ResolvePrototypeInternal(
        EntityPrototype prototype,
        in PricingContext context,
        EntityUid? entity,
        HashSet<string> visiting,
        int depth,
        bool includeBreakdown,
        out HashSet<string>? blockedByAncestors)
    {
        blockedByAncestors = null;
        var profile = GetActiveProfile();

        TryGetPrototypeComponent<StaticPriceComponent>(prototype, _staticPriceCompName, out var staticComp);
        var rawStaticPrice = staticComp != null && double.IsFinite(staticComp.Price)
            ? Math.Max(0.0, staticComp.Price)
            : 0.0;

        if (!_enabled)
        {
            return new DynamicPriceResult
            {
                BasePrice = rawStaticPrice,
                FinalPrice = rawStaticPrice,
                Source = staticComp != null ? DynamicPriceSource.StaticFallback : DynamicPriceSource.None,
            };
        }

        // Raw material entities are priced by PricingSystem.GetMaterialsPrice to prevent double-counting.
        if (prototype.Components.ContainsKey(_materialCompName) &&
            prototype.Components.ContainsKey(_physicalCompName))
        {
            return new DynamicPriceResult
            {
                BasePrice = 0.0,
                FinalPrice = 0.0,
                Source = DynamicPriceSource.None,
            };
        }

        // Stack-priced non-material entities are priced by PricingSystem.GetStackPrice.
        if (!prototype.Components.ContainsKey(_materialCompName) &&
            prototype.Components.ContainsKey(_stackCompName) &&
            TryGetPrototypeComponent<StackPriceComponent>(prototype, _stackPriceCompName, out var stackPriceComp) &&
            stackPriceComp.Price > 0.0)
        {
            return new DynamicPriceResult
            {
                BasePrice = 0.0,
                FinalPrice = 0.0,
                Source = DynamicPriceSource.None,
            };
        }

        TryGetPrototypeComponent<DynamicPriceComponent>(prototype, _dynamicPriceCompName, out var dynComp);
        var mode = dynComp?.Mode ?? DynamicPriceMode.Auto;

        if (mode == DynamicPriceMode.Disabled)
        {
            return new DynamicPriceResult
            {
                BasePrice = rawStaticPrice,
                FinalPrice = rawStaticPrice,
                Source = staticComp != null ? DynamicPriceSource.StaticFallback : DynamicPriceSource.None,
            };
        }

        var modifierBreakdown = includeBreakdown ? new List<PriceModifierEntry>() : null;
        double baseCost;
        DynamicPriceSource source;
        string? winningProvider = null;
        string? winningRecipe = null;
        IReadOnlyList<RecipeIngredientBreakdown> ingredients = Array.Empty<RecipeIngredientBreakdown>();

        if (mode == DynamicPriceMode.Fixed)
        {
            if (dynComp?.OverridePrice is { } fixedOverride)
            {
                baseCost = Math.Max(0.0, double.IsFinite(fixedOverride) ? fixedOverride : 0.0);
                source = DynamicPriceSource.ComponentOverride;
            }
            else
            {
                baseCost = rawStaticPrice;
                source = staticComp != null ? DynamicPriceSource.StaticFallback : DynamicPriceSource.None;
            }

            return ApplyModifiersAndFinish(
                prototype,
                entity,
                context,
                profile,
                dynComp,
                baseCost,
                source,
                winningProvider,
                winningRecipe,
                ingredients,
                modifierBreakdown);
        }

        var respectZeroStatic = profile?.RespectZeroStaticPrice ?? true;
        if (mode == DynamicPriceMode.Auto)
        {
            if (IsPrototypeExcluded(prototype, profile))
            {
                baseCost = rawStaticPrice;
                source = staticComp != null ? DynamicPriceSource.StaticFallback : DynamicPriceSource.None;

                return ApplyModifiersAndFinish(
                    prototype,
                    entity,
                    context,
                    profile,
                    dynComp,
                    baseCost,
                    source,
                    winningProvider,
                    winningRecipe,
                    ingredients,
                    modifierBreakdown);
            }

            if (respectZeroStatic && staticComp != null && rawStaticPrice <= 0.0)
            {
                return new DynamicPriceResult
                {
                    BasePrice = 0.0,
                    FinalPrice = 0.0,
                    Source = DynamicPriceSource.ZeroStaticRespected,
                };
            }
        }

        var maxDepth = profile?.MaxRecursionDepth ?? 8;
        RecipeCostCandidate? bestCandidate = null;
        HashSet<string>? cycleAncestors = null;
        if (depth <= maxDepth && visiting.Add(prototype.ID))
        {
            try
            {
                var candidates = new List<RecipeCostCandidate>();
                var resolver = new RecipeResolverContext(this, profile, visiting, depth, includeBreakdown);
                foreach (var provider in _recipeProviders)
                {
                    provider.CollectCandidates(prototype, context, resolver, candidates);
                }

                foreach (var candidate in candidates)
                {
                    if (bestCandidate == null || IsBetterCandidate(candidate, bestCandidate.Value))
                        bestCandidate = candidate;
                }

                if (bestCandidate == null && resolver.BlockedByAncestors is { Count: > 0 } blocked)
                {
                    blocked.Remove(prototype.ID);
                    if (blocked.Count > 0)
                        cycleAncestors = blocked;
                }
            }
            finally
            {
                visiting.Remove(prototype.ID);
            }
        }

        blockedByAncestors = cycleAncestors;

        if (bestCandidate is { } winner)
        {
            source = DynamicPriceSource.Recipe;
            winningProvider = winner.ProviderId;
            winningRecipe = winner.RecipeId;
            if (winner.Ingredients != null)
                ingredients = winner.Ingredients;

            var recipeMultiplier =
                Math.Max(0.0, profile?.BaseRecipeMultiplier ?? 1.0) *
                Math.Max(0.0, _recipeCostMultiplier) *
                Math.Max(0.0, dynComp?.CostMultiplier ?? 1.0);

            baseCost = winner.RawCost * recipeMultiplier + (dynComp?.FlatMarkup ?? 0.0);
            baseCost = ClampPrice(baseCost);

            if (Math.Abs(recipeMultiplier - 1.0) > 1e-9)
                modifierBreakdown?.Add(new PriceModifierEntry("RecipeMultiplier", recipeMultiplier, 0.0));

            if (dynComp != null && Math.Abs(dynComp.FlatMarkup) > 1e-9)
                modifierBreakdown?.Add(new PriceModifierEntry("Component:FlatMarkup", 1.0, dynComp.FlatMarkup));

            if ((profile?.EnsureCompositionFloor ?? true) &&
                TryGetPrototypeComponent<PhysicalCompositionComponent>(prototype, _physicalCompName, out var physComp))
            {
                var floor = ComputeCompositionFloor(physComp, context);
                if (floor > baseCost)
                {
                    modifierBreakdown?.Add(new PriceModifierEntry("CompositionFloor", 1.0, floor - baseCost));
                    baseCost = floor;
                }
            }
        }
        else if (dynComp?.OverridePrice is { } fallbackOverride)
        {
            baseCost = ClampPrice(fallbackOverride);
            source = DynamicPriceSource.ComponentOverride;
        }
        else
        {
            baseCost = rawStaticPrice;
            source = staticComp != null ? DynamicPriceSource.StaticFallback : DynamicPriceSource.None;
        }

        return ApplyModifiersAndFinish(
            prototype,
            entity,
            context,
            profile,
            dynComp,
            baseCost,
            source,
            winningProvider,
            winningRecipe,
            ingredients,
            modifierBreakdown);
    }

    private DynamicPriceResult ApplyModifiersAndFinish(
        EntityPrototype prototype,
        EntityUid? entity,
        in PricingContext context,
        DynamicPricingProfilePrototype? profile,
        DynamicPriceComponent? dynComp,
        double baseCost,
        DynamicPriceSource source,
        string? winningProvider,
        string? winningRecipe,
        IReadOnlyList<RecipeIngredientBreakdown> ingredients,
        List<PriceModifierEntry>? modifierBreakdown)
    {
        var modArgs = new DynamicPriceModifierArgs
        {
            Prototype = prototype,
            Entity = entity,
            Context = context,
            Source = source,
            EconomyCategory = dynComp?.EconomyCategory,
            Price = baseCost,
            Breakdown = modifierBreakdown,
        };

        var sideMultiplier = context.Side switch
        {
            PricingTradeSide.Buy => profile?.BuyMultiplier ?? 1.0,
            PricingTradeSide.Sell => profile?.SellMultiplier ?? 1.0,
            _ => profile?.AppraiseMultiplier ?? 1.0,
        };
        modArgs.ApplyMultiplier($"Profile:{context.Side}", sideMultiplier);

        foreach (var modifier in _modifiers)
        {
            modifier.Apply(ref modArgs);
        }

        var ev = new ForgePriceModifiersEvent(
            prototype,
            entity,
            context,
            source,
            modArgs.EconomyCategory,
            modArgs.Price,
            modifierBreakdown);
        RaiseLocalEvent(ref ev);

        var minPrice = profile?.MinPrice ?? 0.0;
        var finalPrice = ClampPrice(ev.Price);
        if (source != DynamicPriceSource.None &&
            source != DynamicPriceSource.ZeroStaticRespected &&
            (baseCost > 0.0 || source == DynamicPriceSource.Recipe || source == DynamicPriceSource.ComponentOverride) &&
            minPrice > 0.0 &&
            finalPrice < minPrice)
        {
            finalPrice = minPrice;
        }

        return new DynamicPriceResult
        {
            BasePrice = baseCost,
            FinalPrice = finalPrice,
            Source = source,
            WinningProviderId = winningProvider,
            WinningRecipeId = winningRecipe,
            Ingredients = ingredients,
            Modifiers = modifierBreakdown ?? (IReadOnlyList<PriceModifierEntry>) Array.Empty<PriceModifierEntry>(),
        };
    }

    private bool IsPrototypeExcluded(EntityPrototype prototype, DynamicPricingProfilePrototype? profile)
    {
        if (profile == null)
            return false;

        if (profile.IgnoredPrototypes.Contains(prototype.ID))
            return true;

        foreach (var compName in profile.IgnoredComponents)
        {
            if (prototype.Components.ContainsKey(compName))
                return true;
        }

        return false;
    }

    private double ComputeCompositionFloor(PhysicalCompositionComponent physComp, in PricingContext context)
    {
        var total = 0.0;
        foreach (var (matId, amount) in physComp.MaterialComposition)
        {
            if (amount > 0)
                total += amount * GetMaterialUnitPrice(matId, context);
        }

        foreach (var (reagentId, amount) in physComp.ChemicalComposition)
        {
            if (amount > 0)
                total += amount.Double() * GetReagentUnitPrice(reagentId, context);
        }

        return ClampPrice(total);
    }

    private bool TryResolveIngredientEntityCostInternal(
        EntProtoId prototypeId,
        in PricingContext context,
        HashSet<string> visiting,
        int depth,
        out double unitCost,
        out HashSet<string>? blockedByAncestors)
    {
        unitCost = 0.0;
        blockedByAncestors = null;

        if (!_protoMan.TryIndex(prototypeId, out var ingProto))
            return false;

        var profile = GetActiveProfile();
        if (visiting.Contains(ingProto.ID))
        {
            Log.Debug($"Dynamic pricing detected cycle on ingredient '{ingProto.ID}' at depth {depth}.");
            blockedByAncestors = new HashSet<string>(StringComparer.Ordinal) { ingProto.ID };
            return false;
        }

        var maxDepth = profile?.MaxRecursionDepth ?? 8;
        if (depth >= maxDepth)
        {
            Log.Debug($"Dynamic pricing stopped ingredient recursion on '{ingProto.ID}' at depth {depth}.");
            return false;
        }

        var price = 0.0;

        if (ingProto.Components.ContainsKey(_materialCompName) &&
            TryGetPrototypeComponent<PhysicalCompositionComponent>(ingProto, _physicalCompName, out var physComp))
        {
            var matPrice = 0.0;
            foreach (var (matId, qty) in physComp.MaterialComposition)
            {
                if (qty > 0)
                    matPrice += qty * GetMaterialUnitPrice(matId, context);
            }

            if (TryGetPrototypeComponent<StackComponent>(ingProto, _stackCompName, out var matStack))
                matPrice *= matStack.Count;

            price += matPrice;
        }

        foreach (var (reagentId, amount) in GetEmbeddedSolutionReagentsInternal(ingProto))
        {
            price += amount * GetReagentUnitPrice(reagentId, context);
        }

        var beforeStack = price;
        if (!ingProto.Components.ContainsKey(_materialCompName) &&
            TryGetPrototypeComponent<StackPriceComponent>(ingProto, _stackPriceCompName, out var stackPrice) &&
            TryGetPrototypeComponent<StackComponent>(ingProto, _stackCompName, out var stack))
        {
            price += stack.Count * stackPrice.Price;
        }

        if (beforeStack.Equals(price))
        {
            var resolved = ResolvePrototypeInternal(ingProto, context, entity: null, visiting, depth + 1, includeBreakdown: false, out var childBlocked);
            if (childBlocked is { Count: > 0 })
            {
                blockedByAncestors = childBlocked;
                return false;
            }

            price += resolved.FinalPrice;
        }

        unitCost = ClampPrice(price);
        return true;
    }

    private Dictionary<string, double> GetEmbeddedSolutionReagentsInternal(EntityPrototype prototype)
    {
        var reagents = new Dictionary<string, double>(StringComparer.Ordinal);
        var seenSolutions = new HashSet<string>(StringComparer.Ordinal);

        foreach (var (solId, solution) in _solutionContainer.EnumerateSolutions(prototype))
        {
            seenSolutions.Add(solId);
            foreach (var (reagent, quantity) in solution.Contents)
            {
                reagents[reagent.Prototype] = reagents.GetValueOrDefault(reagent.Prototype) + quantity.Double();
            }
        }

#pragma warning disable CS0612
        if (prototype.TryComp<SolutionContainerManagerComponent>(out var legacyMgr, _compFactory) &&
            legacyMgr.Solutions != null)
        {
            foreach (var (solId, solution) in legacyMgr.Solutions)
            {
                if (!seenSolutions.Add(solId))
                    continue;

                foreach (var (reagent, quantity) in solution.Contents)
                {
                    reagents[reagent.Prototype] = reagents.GetValueOrDefault(reagent.Prototype) + quantity.Double();
                }
            }
        }
#pragma warning restore CS0612

        return reagents;
    }

    private bool TryGetPrototypeComponent<T>(EntityPrototype prototype, string compName, out T component)
        where T : IComponent
    {
        if (prototype.Components.TryGetValue(compName, out var entry) && entry.Component is T typed)
        {
            component = typed;
            return true;
        }

        component = default!;
        return false;
    }

    private static bool IsBetterCandidate(in RecipeCostCandidate candidate, in RecipeCostCandidate currentBest)
    {
        var cmp = candidate.RawCost.CompareTo(currentBest.RawCost);
        if (cmp != 0)
            return cmp < 0;

        var providerCmp = string.CompareOrdinal(candidate.ProviderId, currentBest.ProviderId);
        if (providerCmp != 0)
            return providerCmp < 0;

        return string.CompareOrdinal(candidate.RecipeId, currentBest.RecipeId) < 0;
    }

    private static double ClampPrice(double value)
    {
        return double.IsFinite(value) ? Math.Max(0.0, value) : 0.0;
    }

    private readonly record struct PricingCacheKey(
        string PrototypeId,
        PricingTradeSide Side,
        EntityUid? GridUid,
        EntityUid? StationUid,
        string? MarketId,
        ulong EconomyEpoch);

    private sealed class RecipeResolverContext : IForgeRecipeResolver
    {
        private readonly ForgeDynamicPricingSystem _owner;
        private readonly DynamicPricingProfilePrototype? _profile;
        private readonly HashSet<string> _visiting;
        private readonly int _depth;

        public RecipeResolverContext(
            ForgeDynamicPricingSystem owner,
            DynamicPricingProfilePrototype? profile,
            HashSet<string> visiting,
            int depth,
            bool includeBreakdown)
        {
            _owner = owner;
            _profile = profile;
            _visiting = visiting;
            _depth = depth;
            IncludeBreakdown = includeBreakdown;
        }

        public bool DeductEmbeddedSolutionReagents => _profile?.DeductEmbeddedSolutionReagents ?? true;

        public IReadOnlySet<ProtoId<LatheCategoryPrototype>> IgnoredRecipeCategories =>
            _profile?.IgnoredRecipeCategories ?? EmptyIgnoredCategories;

        public bool IncludeBreakdown { get; }

        public HashSet<string>? BlockedByAncestors { get; private set; }

        public double GetMaterialUnitPrice(ProtoId<MaterialPrototype> materialId, in PricingContext context)
        {
            return _owner.GetMaterialUnitPrice(materialId, context);
        }

        public double GetReagentUnitPrice(ProtoId<ReagentPrototype> reagentId, in PricingContext context)
        {
            return _owner.GetReagentUnitPrice(reagentId, context);
        }

        public bool TryResolveIngredientEntityCost(EntProtoId prototypeId, in PricingContext context, out double unitCost)
        {
            if (_owner.TryResolveIngredientEntityCostInternal(prototypeId, context, _visiting, _depth, out unitCost, out var blocked))
                return true;

            if (blocked is { Count: > 0 })
            {
                BlockedByAncestors ??= new HashSet<string>(StringComparer.Ordinal);
                BlockedByAncestors.UnionWith(blocked);
            }

            return false;
        }

        public Dictionary<string, double> GetEmbeddedSolutionReagents(EntityPrototype prototype)
        {
            return _owner.GetEmbeddedSolutionReagentsInternal(prototype);
        }
    }
}
