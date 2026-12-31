using System.Linq;
using Content.Shared._Forge.Pricing;
using Content.Shared.Cargo.Components;
using Content.Shared.Power.Components;
using Content.Shared.Stacks;
using Robust.Shared.Containers;
using Robust.Shared.Prototypes;

namespace Content.Server.Cargo.Systems;

public sealed partial class PricingSystem
{
    /// <summary>
    /// Computes a full <see cref="PricingSystem"/> appraisal breakdown for a spawned entity,
    /// including event handlers, battery charge, materials, solutions, stack pricing, dynamic/static slot, and containers.
    /// </summary>
    public PriceBreakdown InspectPrice(
        EntityUid uid,
        in PricingContext context,
        bool includeContents = true,
        int maxDepth = 8)
    {
        var visited = new HashSet<EntityUid>();
        return InspectPriceInternal(uid, context, includeContents, 0, Math.Max(0, maxDepth), visited);
    }

    /// <summary>
    /// Computes a <see cref="PricingSystem"/> estimated appraisal breakdown for an entity prototype.
    /// </summary>
    public PriceBreakdown InspectEstimatedPrice(EntityPrototype prototype, in PricingContext context)
    {
        var ev = new EstimatedPriceCalculationEvent
        {
            Prototype = prototype,
        };
        RaiseLocalEvent(ref ev);

        var slotResult = _dynamicPricing.InspectPrototypePrice(prototype, context);

        if (ev.Handled)
        {
            return new PriceBreakdown
            {
                PrototypeId = prototype.ID,
                DisplayName = prototype.Name,
                EventHandled = true,
                EventPrice = ev.Price,
                SlotResult = slotResult,
                TotalPrice = ev.Price,
            };
        }

        var materialsPrice = GetMaterialsPrice(prototype, context);
        var solutionsPrice = GetSolutionsPrice(prototype, context);
        var stackPrice = GetStackPrice(prototype);

        int? stackCount = null;
        double? stackUnitPrice = null;
        if (stackPrice != 0.0 &&
            prototype.Components.TryGetValue(Factory.GetComponentName<StackPriceComponent>(), out var stackPriceProto) &&
            prototype.Components.TryGetValue(Factory.GetComponentName<StackComponent>(), out var stackProto))
        {
            stackUnitPrice = ((StackPriceComponent) stackPriceProto.Component).Price;
            stackCount = ((StackComponent) stackProto.Component).Count;
        }

        var oldPrice = ev.Price + materialsPrice + solutionsPrice;
        var afterStack = oldPrice + stackPrice;
        var slotSkipped = !oldPrice.Equals(afterStack);
        var slotPrice = slotSkipped ? 0.0 : slotResult.FinalPrice;
        var totalPrice = afterStack + slotPrice;

        return new PriceBreakdown
        {
            PrototypeId = prototype.ID,
            DisplayName = prototype.Name,
            EventPrice = ev.Price,
            MaterialsPrice = materialsPrice,
            SolutionsPrice = solutionsPrice,
            StackPrice = stackPrice,
            StackCount = stackCount,
            StackUnitPrice = stackUnitPrice,
            SlotSkippedByStackPrice = slotSkipped,
            SlotResult = slotResult,
            SlotPrice = slotPrice,
            TotalPrice = totalPrice,
        };
    }

    private PriceBreakdown InspectPriceInternal(
        EntityUid uid,
        in PricingContext context,
        bool includeContents,
        int depth,
        int maxDepth,
        HashSet<EntityUid> visited)
    {
        var meta = MetaData(uid);
        var protoId = meta.EntityPrototype?.ID;
        var displayName = meta.EntityName;

        var ev = new PriceCalculationEvent
        {
            Price = 0,
        };
        RaiseLocalEvent(uid, ref ev);

        float? batteryCharge = null;
        float? batteryPricePerJoule = null;
        var batteryPrice = 0.0;
        if (TryComp<BatteryComponent>(uid, out var battery) &&
            battery.CurrentCharge > 0f &&
            battery.PricePerJoule > 0f)
        {
            batteryCharge = battery.CurrentCharge;
            batteryPricePerJoule = battery.PricePerJoule;
            batteryPrice = (double) battery.CurrentCharge * battery.PricePerJoule;
        }

        var slotResult = _dynamicPricing.InspectEntityPrice(uid, context);

        if (ev.Handled)
        {
            return new PriceBreakdown
            {
                Entity = uid,
                PrototypeId = protoId,
                DisplayName = displayName,
                EventHandled = true,
                EventPrice = ev.Price,
                BatteryCharge = batteryCharge,
                BatteryPricePerJoule = batteryPricePerJoule,
                BatteryPrice = batteryPrice,
                SlotResult = slotResult,
                TotalPrice = ev.Price,
            };
        }

        var materialsPrice = GetMaterialsPrice(uid, context);
        var solutionsPrice = GetSolutionsPrice(uid, context);
        var stackPrice = GetStackPrice(uid);

        int? stackCount = null;
        double? stackUnitPrice = null;
        if (stackPrice != 0.0 &&
            TryComp<StackComponent>(uid, out var stack) &&
            TryComp<StackPriceComponent>(uid, out var stackPriceComp))
        {
            stackCount = stack.Count;
            stackUnitPrice = stackPriceComp.Price;
        }

        var oldPrice = ev.Price + materialsPrice + solutionsPrice;
        var afterStack = oldPrice + stackPrice;
        var slotSkipped = !oldPrice.Equals(afterStack);
        var slotPrice = slotSkipped ? 0.0 : slotResult.FinalPrice;

        var containers = new List<ContainerPriceBreakdown>();
        var containersPrice = 0.0;

        if (includeContents && TryComp<ContainerManagerComponent>(uid, out var containerMgr))
        {
            var orderedContainers = containerMgr.Containers
                .OrderBy(static pair => pair.Key, StringComparer.Ordinal);

            foreach (var (containerId, container) in orderedContainers)
            {
                if (container.ContainedEntities.Count == 0)
                    continue;

                var items = new List<PriceBreakdown>(container.ContainedEntities.Count);
                var containerTotal = 0.0;

                foreach (var ent in container.ContainedEntities)
                {
                    PriceBreakdown childBreakdown;
                    if (depth < maxDepth && visited.Add(ent))
                    {
                        try
                        {
                            childBreakdown = InspectPriceInternal(ent, context, true, depth + 1, maxDepth, visited);
                        }
                        finally
                        {
                            visited.Remove(ent);
                        }
                    }
                    else
                    {
                        var childMeta = MetaData(ent);
                        childBreakdown = new PriceBreakdown
                        {
                            Entity = ent,
                            PrototypeId = childMeta.EntityPrototype?.ID,
                            DisplayName = childMeta.EntityName,
                            SlotResult = new DynamicPriceResult(),
                            TotalPrice = GetPrice(ent, true, context),
                            TruncatedByDepth = true,
                        };
                    }

                    items.Add(childBreakdown);
                    containerTotal += childBreakdown.TotalPrice;
                }

                containers.Add(new ContainerPriceBreakdown
                {
                    ContainerId = containerId,
                    TotalPrice = containerTotal,
                    Items = items,
                });
                containersPrice += containerTotal;
            }
        }

        var totalPrice = afterStack + slotPrice + containersPrice;

        return new PriceBreakdown
        {
            Entity = uid,
            PrototypeId = protoId,
            DisplayName = displayName,
            EventPrice = ev.Price,
            BatteryCharge = batteryCharge,
            BatteryPricePerJoule = batteryPricePerJoule,
            BatteryPrice = batteryPrice,
            MaterialsPrice = materialsPrice,
            SolutionsPrice = solutionsPrice,
            StackPrice = stackPrice,
            StackCount = stackCount,
            StackUnitPrice = stackUnitPrice,
            SlotSkippedByStackPrice = slotSkipped,
            SlotResult = slotResult,
            SlotPrice = slotPrice,
            ContainersPrice = containersPrice,
            Containers = containers,
            TotalPrice = totalPrice,
        };
    }
}

/// <summary>
/// Full breakdown of a <see cref="PricingSystem"/> price appraisal for an entity or prototype.
/// </summary>
public sealed class PriceBreakdown
{
    public EntityUid? Entity { get; init; }
    public string? PrototypeId { get; init; }
    public string DisplayName { get; init; } = string.Empty;
    public bool EventHandled { get; init; }
    public double EventPrice { get; init; }
    public float? BatteryCharge { get; init; }
    public float? BatteryPricePerJoule { get; init; }
    public double BatteryPrice { get; init; }
    public double MaterialsPrice { get; init; }
    public double SolutionsPrice { get; init; }
    public double StackPrice { get; init; }
    public int? StackCount { get; init; }
    public double? StackUnitPrice { get; init; }
    public bool SlotSkippedByStackPrice { get; init; }
    public DynamicPriceResult SlotResult { get; init; } = new();
    public double SlotPrice { get; init; }
    public double ContainersPrice { get; init; }
    public IReadOnlyList<ContainerPriceBreakdown> Containers { get; init; } = Array.Empty<ContainerPriceBreakdown>();
    public double TotalPrice { get; init; }
    public bool TruncatedByDepth { get; init; }
}

/// <summary>
/// Breakdown of a single container's contents in a <see cref="PriceBreakdown"/>.
/// </summary>
public sealed class ContainerPriceBreakdown
{
    public string ContainerId { get; init; } = string.Empty;
    public double TotalPrice { get; init; }
    public IReadOnlyList<PriceBreakdown> Items { get; init; } = Array.Empty<PriceBreakdown>();
}
