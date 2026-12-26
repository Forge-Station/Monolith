using Content.Server.Administration;
using Content.Server.Body.Systems;
using Content.Server.Cargo.Components;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Administration;
using Content.Shared.Body.Components;
using Content.Shared.Cargo.Components;
using Content.Shared.Chemistry.Components.SolutionManager;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.Materials;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Stacks;
using Robust.Shared.Console;
using Robust.Shared.Containers;
using Robust.Shared.Map.Components;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Content.Server.Materials.Components; // Frontier
using Content.Server._Mono.VendingMachine; // Mono
using Content.Server._Forge.Pricing.Systems; // Forge-Change
using Content.Server.Station.Systems; // Forge-Change
using Content.Shared._Forge.Pricing; // Forge-Change
using System.Linq;
using Content.Shared.Research.Prototypes;

namespace Content.Server.Cargo.Systems;

/// <summary>
/// This handles calculating the price of items, and implements two basic methods of pricing materials.
/// </summary>
public sealed partial class PricingSystem : EntitySystem
{
    [Dependency] private IConsoleHost _consoleHost = default!;
    [Dependency] private IPrototypeManager _prototypeManager = default!;
    [Dependency] private BodySystem _bodySystem = default!;
    [Dependency] private MobStateSystem _mobStateSystem = default!;
    [Dependency] private SharedSolutionContainerSystem _solutionContainerSystem = default!;
    [Dependency] private VendingMachinePurchaseSystem _vendingPurchase = default!; // Mono
    [Dependency] private ForgeDynamicPricingSystem _dynamicPricing = default!; // Forge-Change
    [Dependency] private ServerStationSystem _station = default!; // Forge-Change

    /// <inheritdoc/>
    public override void Initialize()
    {
        SubscribeLocalEvent<MobPriceComponent, PriceCalculationEvent>(CalculateMobPrice);

        _consoleHost.RegisterCommand("appraisegrid",
            "Calculates the total value of the given grids.",
            "appraisegrid <grid Ids>", AppraiseGridCommand);
    }

    [AdminCommand(AdminFlags.Debug)]
    private void AppraiseGridCommand(IConsoleShell shell, string argstr, string[] args)
    {
        if (args.Length == 0)
        {
            shell.WriteError("Not enough arguments.");
            return;
        }

        foreach (var gid in args)
        {
            if (!EntityManager.TryParseNetEntity(gid, out var gridId) || !gridId.Value.IsValid())
            {
                shell.WriteError($"Invalid grid ID \"{gid}\".");
                continue;
            }

            if (!TryComp(gridId, out MapGridComponent? mapGrid))
            {
                shell.WriteError($"Grid \"{gridId}\" doesn't exist.");
                continue;
            }

            List<(double, EntityUid)> mostValuable = new();

            var value = AppraiseGrid(gridId.Value, null, (uid, price) =>
            {
                mostValuable.Add((price, uid));
                mostValuable.Sort((i1, i2) => i2.Item1.CompareTo(i1.Item1));
                if (mostValuable.Count > 5)
                    mostValuable.Pop();
            });

            shell.WriteLine($"Grid {gid} appraised to {value} spesos.");
            shell.WriteLine($"The top most valuable items were:");
            foreach (var (price, ent) in mostValuable)
            {
                shell.WriteLine($"- {ToPrettyString(ent)} @ {price} spesos");
            }
        }
    }

    private void CalculateMobPrice(EntityUid uid, MobPriceComponent component, ref PriceCalculationEvent args)
    {
        // TODO: Estimated pricing.
        if (args.Handled)
            return;

        if (!TryComp<BodyComponent>(uid, out var body) || !TryComp<MobStateComponent>(uid, out var state))
        {
            Log.Error($"Tried to get the mob price of {ToPrettyString(uid)}, which has no {nameof(BodyComponent)} and no {nameof(MobStateComponent)}.");
            return;
        }

        // TODO: Better handling of missing.
        var partList = _bodySystem.GetBodyChildren(uid, body).ToList();
        var totalPartsPresent = partList.Sum(_ => 1);
        var totalParts = partList.Count;

        var partRatio = totalPartsPresent / (double) totalParts;
        var partPenalty = component.Price * (1 - partRatio) * component.MissingBodyPartPenalty;

        args.Price += (component.Price - partPenalty) * (_mobStateSystem.IsAlive(uid, state) ? 1.0 : component.DeathPenalty) * (HasComp<LabGrownComponent>(uid) ? 1.0 : component.LabGrownPenalty); // Frontier - LabGrown
    }

    private double GetSolutionPrice(EntityUid entity)
    {
        return GetSolutionPrice(entity, PricingContext.Appraise);
    }

    // Forge-Change-Start: route resource pricing through ForgeDynamicPricingSystem
    private double GetSolutionPrice(EntityUid entity, in PricingContext context)
    {
        var price = 0.0;

        foreach (var (_, soln) in _solutionContainerSystem.EnumerateSolutions(entity))
        {
            var solution = soln.Comp.Solution;
            foreach (var (reagent, quantity) in solution.Contents)
            {
                if (!_prototypeManager.HasIndex<ReagentPrototype>(reagent.Prototype))
                    continue;

                // TODO check ReagentData for price information?
                price += (float) quantity * _dynamicPricing.GetReagentUnitPrice(reagent.Prototype, context);
            }
        }

        return price;
    }

    private double GetMaterialPrice(PhysicalCompositionComponent component)
    {
        return GetMaterialPrice(component, PricingContext.Appraise);
    }

    private double GetMaterialPrice(PhysicalCompositionComponent component, in PricingContext context)
    {
        double price = 0;
        foreach (var (id, quantity) in component.MaterialComposition)
        {
            price += _dynamicPricing.GetMaterialUnitPrice(id, context) * quantity;
        }
        return price;
    }
    // Forge-Change-End

    public double GetLatheRecipePrice(LatheRecipePrototype recipe)
    {
        var price = 0.0;

        if (recipe.Result is { } result)
        {
            price += GetEstimatedPrice(_prototypeManager.Index(result));
        }

        if (recipe.ResultReagents is { } resultReagents)
        {
            foreach (var (reagent, amount) in resultReagents)
            {
                price += (_dynamicPricing.GetReagentUnitPrice(reagent, PricingContext.Appraise) * amount.Double()); // Forge-Change
            }
        }

        return price;
    }

    /// <summary>
    /// Get a rough price for an entityprototype. Does not consider contained entities.
    /// </summary>
    public double GetEstimatedPrice(EntityPrototype prototype)
    {
        return GetEstimatedPrice(prototype, PricingContext.Appraise);
    }

    // Forge-Change-Start: context-aware prototype estimation
    /// <summary>
    /// Get a rough price for an entityprototype within an explicit <see cref="PricingContext"/>.
    /// </summary>
    public double GetEstimatedPrice(EntityPrototype prototype, in PricingContext context)
    {
        var ev = new EstimatedPriceCalculationEvent()
        {
            Prototype = prototype,
        };

        RaiseLocalEvent(ref ev);

        if (ev.Handled)
            return ev.Price;

        var price = ev.Price;
        price += GetMaterialsPrice(prototype, context);
        price += GetSolutionsPrice(prototype, context);
        // Can't use static price with stackprice
        var oldPrice = price;
        price += GetStackPrice(prototype);

        if (oldPrice.Equals(price))
        {
            price += GetStaticPrice(prototype, context);
        }

        // TODO: Proper container support.

        return price;
    }
    // Forge-Change-End

    /// <summary>
    /// Add a hardcoded price for an item to set how much it will cost to buy it from a vending machine, while allowing staticPrice to set its sell price.
    /// </summary>
    public double GetEstimatedVendPrice(EntityPrototype prototype)
    {
        var ev = new EstimatedPriceCalculationEvent()
        {
            Prototype = prototype,
        };

        RaiseLocalEvent(ref ev);

        if (ev.Handled)
            return ev.Price;

        var price = ev.Price;
        price += GetVendPrice(prototype);

        // TODO: Proper container support.

        return price;
    }

    /// <summary>
    /// Appraises an entity, returning it's price.
    /// </summary>
    /// <param name="uid">The entity to appraise.</param>
    /// <returns>The price of the entity.</returns>
    /// <remarks>
    /// This fires off an event to calculate the price.
    /// Calculating the price of an entity that somehow contains itself will likely hang.
    /// </remarks>
    public double GetPrice(EntityUid uid, bool includeContents = true)
    {
        return GetPrice(uid, includeContents, PricingContext.Appraise);
    }

    // Forge-Change-Start: context-aware entity pricing
    public double GetPrice(EntityUid uid, bool includeContents, in PricingContext context)
    {
        var ev = new PriceCalculationEvent();
        ev.Price = 0; // Structs doesnt initialize doubles when called by constructor.
        RaiseLocalEvent(uid, ref ev);

        if (ev.Handled)
            return ev.Price;

        var price = ev.Price;
        //TODO: Add an OpaqueToAppraisal component or similar for blocking the recursive descent into containers, or preventing material pricing.
        // DO NOT FORGET TO UPDATE ESTIMATED PRICING
        price += GetMaterialsPrice(uid, context);
        price += GetSolutionsPrice(uid, context);

        // Can't use static price with stackprice
        var oldPrice = price;
        price += GetStackPrice(uid);

        if (oldPrice.Equals(price))
        {
            price += GetStaticPrice(uid, context);
        }

        if (includeContents && TryComp<ContainerManagerComponent>(uid, out var containers))
        {
            foreach (var container in containers.Containers.Values)
            {
                foreach (var ent in container.ContainedEntities)
                {
                    price += GetPrice(ent, true, context);
                }
            }
        }

        return price;
    }
    // Forge-Change-End

    /// <summary>
    /// Mono: Appraises an entity with vending machine discounts applied if applicable.
    /// This method should be used by cargo systems when selling items.
    /// </summary>
    /// <param name="uid">The entity to appraise</param>
    /// <param name="currentGrid">The grid where the entity is being sold</param>
    /// <param name="includeContents">Whether to include contained entities</param>
    /// <returns>The price with vending machine discount applied if applicable</returns>
    public double GetPriceWithVendingDiscount(EntityUid uid, EntityUid currentGrid, bool includeContents = true)
    {
        var context = PricingContext.ForSell(currentGrid, _station.GetOwningStation(currentGrid)); // Forge-Change
        return GetPriceWithVendingDiscount(uid, currentGrid, includeContents, context); // Forge-Change
    }

    // Forge-Change-Start: context-aware sell pricing with vending discount
    private double GetPriceWithVendingDiscount(EntityUid uid, EntityUid currentGrid, bool includeContents, in PricingContext context)
    {
        var ev = new PriceCalculationEvent();
        ev.Price = 0;
        RaiseLocalEvent(uid, ref ev);

        if (ev.Handled)
            return ev.Price;

        var price = ev.Price;
        price += GetMaterialsPrice(uid, context);
        price += GetSolutionsPrice(uid, context);

        // Can't use static price with stackprice
        var oldPrice = price;
        price += GetStackPrice(uid);

        if (oldPrice.Equals(price))
        {
            // Use the vending machine discount version of static price
            price += GetStaticPriceWithVendingDiscount(uid, currentGrid, context);
        }

        if (includeContents && TryComp<ContainerManagerComponent>(uid, out var containers))
        {
            foreach (var container in containers.Containers.Values)
            {
                foreach (var ent in container.ContainedEntities)
                {
                    price += GetPriceWithVendingDiscount(ent, currentGrid, true, context);
                }
            }
        }

        return price;
    }
    // Forge-Change-End

    // Begin Frontier - GetPrice variant that uses predicate
    /// <summary>
    /// Appraises an entity, returning its price. Respects predicate - an entity that is excluded will be removed from the
    /// </summary>
    /// <param name="uid">The entity to appraise.</param>
    /// <param name="includeContents">Whether to examine its contents.</param>
    /// <param name="predicate">An optional predicate that controls whether or not the entity or its children are counted toward the total.</param>
    /// <returns>The price of the entity.</returns>
    public double GetPriceConditional(EntityUid uid, bool includeContents = true, Func<EntityUid, bool>? predicate = null)
    {
        if (predicate is not null && !predicate(uid))
            return 0.0;

        var price = GetPrice(uid, false);

        if (includeContents && TryComp<ContainerManagerComponent>(uid, out var containers))
        {
            foreach (var container in containers.Containers.Values)
            {
                foreach (var ent in container.ContainedEntities)
                {
                    price += GetPriceConditional(ent, true, predicate);
                }
            }
        }
        return price;
    }
    // End Frontier - GetPrice variant that uses predicate

    private double GetMaterialsPrice(EntityUid uid)
    {
        return GetMaterialsPrice(uid, PricingContext.Appraise);
    }

    // Forge-Change-Start: context-aware material & solution pricing
    private double GetMaterialsPrice(EntityUid uid, in PricingContext context)
    {
        double price = 0;

        if (HasComp<MaterialComponent>(uid) &&
            TryComp<PhysicalCompositionComponent>(uid, out var composition))
        {
            var matPrice = GetMaterialPrice(composition, context);
            if (TryComp<StackComponent>(uid, out var stack))
                matPrice *= stack.Count;

            price += matPrice;
        }

        return price;
    }

    private double GetMaterialsPrice(EntityPrototype prototype)
    {
        return GetMaterialsPrice(prototype, PricingContext.Appraise);
    }

    private double GetMaterialsPrice(EntityPrototype prototype, in PricingContext context)
    {
        double price = 0;

        if (prototype.Components.ContainsKey(Factory.GetComponentName<MaterialComponent>()) &&
            prototype.Components.TryGetValue(Factory.GetComponentName<PhysicalCompositionComponent>(), out var composition))
        {
            var compositionComp = (PhysicalCompositionComponent) composition.Component;
            var matPrice = GetMaterialPrice(compositionComp, context);

            if (prototype.Components.TryGetValue(Factory.GetComponentName<StackComponent>(), out var stackProto))
            {
                matPrice *= ((StackComponent) stackProto.Component).Count;
            }

            price += matPrice;
        }

        return price;
    }

    private double GetSolutionsPrice(EntityUid uid)
    {
        return GetSolutionsPrice(uid, PricingContext.Appraise);
    }

    private double GetSolutionsPrice(EntityUid uid, in PricingContext context)
    {
        var price = 0.0;

        var meta = MetaData(uid);
        if (meta.EntityLifeStage < EntityLifeStage.MapInitialized)
            return GetSolutionsPrice(meta.EntityPrototype, context);

        foreach (var (_, soln) in _solutionContainerSystem.EnumerateSolutions(uid))
        {
            var solution = soln.Comp.Solution;
            foreach (var (reagent, quantity) in solution.Contents)
            {
                if (!_prototypeManager.HasIndex<ReagentPrototype>(reagent.Prototype))
                    continue;

                // TODO check ReagentData for price information?
                price += (float) quantity * _dynamicPricing.GetReagentUnitPrice(reagent.Prototype, context);
            }
        }

        return price;
    }

    private double GetSolutionsPrice(EntityPrototype? prototype)
    {
        return GetSolutionsPrice(prototype, PricingContext.Appraise);
    }

    private double GetSolutionsPrice(EntityPrototype? prototype, in PricingContext context)
    {
        var price = 0.0;

        if (prototype == null)
            return price;

        var seenSolutions = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (solId, solution) in _solutionContainerSystem.EnumerateSolutions(prototype))
        {
            seenSolutions.Add(solId);
            foreach (var (reagent, quantity) in solution.Contents)
            {
                if (!_prototypeManager.HasIndex<ReagentPrototype>(reagent.Prototype))
                    continue;

                // TODO check ReagentData for price information?
                price += (float) quantity * _dynamicPricing.GetReagentUnitPrice(reagent.Prototype, context);
            }
        }

#pragma warning disable CS0612
        if (prototype.TryComp<SolutionContainerManagerComponent>(out var legacyMgr, Factory) &&
            legacyMgr.Solutions != null)
        {
            foreach (var (solId, solution) in legacyMgr.Solutions)
            {
                if (!seenSolutions.Add(solId))
                    continue;

                foreach (var (reagent, quantity) in solution.Contents)
                {
                    if (!_prototypeManager.HasIndex<ReagentPrototype>(reagent.Prototype))
                        continue;

                    price += (float) quantity * _dynamicPricing.GetReagentUnitPrice(reagent.Prototype, context);
                }
            }
        }
#pragma warning restore CS0612

        return price;
    }
    // Forge-Change-End

    private double GetStackPrice(EntityUid uid)
    {
        var price = 0.0;

        if (TryComp<StackPriceComponent>(uid, out var stackPrice) &&
            TryComp<StackComponent>(uid, out var stack) &&
            !HasComp<MaterialComponent>(uid)) // don't double count material prices
        {
            price += stack.Count * stackPrice.Price;
        }

        return price;
    }

    private double GetStackPrice(EntityPrototype prototype)
    {
        var price = 0.0;

        if (prototype.Components.TryGetValue(Factory.GetComponentName<StackPriceComponent>(), out var stackpriceProto) &&
            prototype.Components.TryGetValue(Factory.GetComponentName<StackComponent>(), out var stackProto) &&
            !prototype.Components.ContainsKey(Factory.GetComponentName<MaterialComponent>()))
        {
            var stackPrice = (StackPriceComponent) stackpriceProto.Component;
            var stack = (StackComponent) stackProto.Component;
            price += stack.Count * stackPrice.Price;
        }

        return price;
    }

    private double GetStaticPrice(EntityUid uid)
    {
        return GetStaticPrice(uid, PricingContext.Appraise);
    }

    // Forge-Change-Start: delegate StaticPrice slot resolution to ForgeDynamicPricingSystem
    private double GetStaticPrice(EntityUid uid, in PricingContext context)
    {
        return _dynamicPricing.ResolveBasePrice(uid, context);
    }

    /// <summary>
    /// Mono: Gets the static price with vending machine discounts applied if applicable.
    /// This method should be used by cargo systems when selling items.
    /// </summary>
    /// <param name="uid">The entity to price</param>
    /// <param name="currentGrid">The grid where the entity is being sold</param>
    /// <returns>The price with vending machine discount applied if applicable</returns>
    public double GetStaticPriceWithVendingDiscount(EntityUid uid, EntityUid currentGrid)
    {
        var context = PricingContext.ForSell(currentGrid, _station.GetOwningStation(currentGrid));
        return GetStaticPriceWithVendingDiscount(uid, currentGrid, context);
    }

    private double GetStaticPriceWithVendingDiscount(EntityUid uid, EntityUid currentGrid, in PricingContext context)
    {
        var basePrice = GetStaticPrice(uid, context);
        if (_vendingPurchase.WasPurchasedOnGrid(uid, currentGrid))
            return basePrice * 0.5;

        return basePrice;
    }

    private double GetStaticPrice(EntityPrototype prototype)
    {
        return GetStaticPrice(prototype, PricingContext.Appraise);
    }

    private double GetStaticPrice(EntityPrototype prototype, in PricingContext context)
    {
        return _dynamicPricing.ResolveBasePrice(prototype, context);
    }
    // Forge-Change-End

    // New Frontiers - Stack Vendor Prices - Gets overwrite values for vendor prices.
    // This code is licensed under AGPLv3. See AGPLv3.txt
    private double GetVendPrice(EntityPrototype prototype)
    {
        var price = 0.0;

        // Prefer static price to stack price component, take the first positive value read.
        if (prototype.Components.TryGetValue(Factory.GetComponentName(typeof(StaticPriceComponent)), out var staticProto))
        {
            var staticComp = (StaticPriceComponent) staticProto.Component;
            if (staticComp.VendPrice > 0.0)
                price += staticComp.VendPrice;
        }
        if (price == 0.0 && prototype.Components.TryGetValue(Factory.GetComponentName(typeof(StackPriceComponent)), out var stackProto))
        {
            var stackComp = (StackPriceComponent) stackProto.Component;
            if (stackComp.VendPrice > 0.0)
                price += stackComp.VendPrice;
        }

        return price;
    }
    // End of modified code

    /// <summary>
    /// Appraises a grid, this is mainly meant to be used by yarrs.
    /// </summary>
    /// <param name="grid">The grid to appraise.</param>
    /// <param name="predicate">An optional predicate that controls whether or not the entity is counted toward the total.</param>
    /// <param name="afterPredicate">An optional predicate to run after the price has been calculated. Useful for high scores or similar.</param>
    /// <returns>The total value of the grid.</returns>
    public double AppraiseGrid(EntityUid grid, Func<EntityUid, bool>? predicate = null, Action<EntityUid, double>? afterPredicate = null)
    {
        var xform = Transform(grid);
        var price = 0.0;
        var enumerator = xform.ChildEnumerator;
        while (enumerator.MoveNext(out var child))
        {
            if (predicate is null || predicate(child))
            {
                var subPrice = GetPriceConditional(child, true, predicate); // Frontier: GetPrice<GetPriceConditional, add true, predicate
                price += subPrice;
                afterPredicate?.Invoke(child, subPrice);
            }
        }

        /// Forge-Change-Start: a claimed hulk is worth a fraction of its parts
        var wfAppraised = new Content.Server._WF.Encounters.Systems.WFGridAppraisedEvent(grid, price);
        RaiseLocalEvent(grid, ref wfAppraised);
        price = wfAppraised.Price;
        /// Forge-Change-End

        return price;
    }
}

/// <summary>
/// A directed by-ref event fired on an entity when something needs to know it's price. This value is not cached.
/// </summary>
[ByRefEvent]
public record struct PriceCalculationEvent()
{
    /// <summary>
    /// The total price of the entity.
    /// </summary>
    public double Price = 0;

    /// <summary>
    /// Whether this event was already handled.
    /// </summary>
    public bool Handled = false;
}

/// <summary>
/// Raised broadcast for an entity prototype to determine its estimated price.
/// </summary>
[ByRefEvent]
public record struct EstimatedPriceCalculationEvent()
{
    public required EntityPrototype Prototype;

    /// <summary>
    /// The total price of the entity.
    /// </summary>
    public double Price = 0;

    /// <summary>
    /// Whether this event was already handled.
    /// </summary>
    public bool Handled = false;
}
