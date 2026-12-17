using Content.Server._Forge.Pricing.Systems;
using Content.Server.Administration;
using Content.Server.Cargo.Systems;
using Content.Server.Construction.Components;
using Content.Shared._Forge.Pricing;
using Content.Shared.Administration;
using Content.Shared.Cargo.Components;
using Content.Shared.Power.Components;
using Robust.Shared.Console;
using Robust.Shared.Prototypes;

namespace Content.Server._Forge.Pricing.Commands;

[AdminCommand(AdminFlags.Debug)]
public sealed partial class PricingInspectCommand : IConsoleCommand
{
    [Dependency] private IEntityManager _entMan = default!;
    [Dependency] private IPrototypeManager _protoMan = default!;
    [Dependency] private IComponentFactory _compFactory = default!;

    public string Command => "pricinginspect";
    public string Description => "Inspects dynamic recipe pricing breakdown for a prototype ID or entity UID.";
    public string Help => "Usage: pricinginspect <protoId|entityUid> [appraise|buy|sell]";

    public void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length is < 1 or > 2)
        {
            shell.WriteError(Help);
            return;
        }

        var side = PricingTradeSide.Appraise;
        if (args.Length == 2 && !Enum.TryParse(args[1], ignoreCase: true, out side))
        {
            shell.WriteError($"Invalid trade side '{args[1]}'. Expected appraise, buy, or sell.");
            return;
        }

        var context = new PricingContext(side);
        var pricing = _entMan.System<PricingSystem>();

        if (TryResolveTargetEntity(args[0], out var uid))
        {
            var breakdown = pricing.InspectPrice(uid, context);
            var staticPrice = _entMan.TryGetComponent<StaticPriceComponent>(uid, out var sp) ? sp.Price : (double?) null;
            PrintResult(shell, $"Entity {_entMan.ToPrettyString(uid)}", breakdown, staticPrice, prototypeNote: false);
            return;
        }

        if (_protoMan.TryIndex<EntityPrototype>(args[0], out var proto))
        {
            var breakdown = pricing.InspectEstimatedPrice(proto, context);
            var staticPrice = proto.TryComp<StaticPriceComponent>(out var sp, _compFactory) ? sp.Price : (double?) null;
            var showProtoNote =
                proto.Components.ContainsKey(_compFactory.GetComponentName<MachineComponent>()) ||
                proto.Components.ContainsKey(_compFactory.GetComponentName<BatteryComponent>());
            PrintResult(shell, $"Prototype {proto.ID}", breakdown, staticPrice, prototypeNote: showProtoNote);
            return;
        }

        shell.WriteError($"Could not find entity or prototype '{args[0]}'.");
    }

    private bool TryResolveTargetEntity(string input, out EntityUid entityUid)
    {
        if (NetEntity.TryParse(input, out var netEnt) &&
            _entMan.TryGetEntity(netEnt, out var resolved) &&
            resolved.Value.IsValid() &&
            _entMan.EntityExists(resolved.Value))
        {
            entityUid = resolved.Value;
            return true;
        }

        if (EntityUid.TryParse(input, out var rawUid) &&
            rawUid.IsValid() &&
            _entMan.EntityExists(rawUid))
        {
            entityUid = rawUid;
            return true;
        }

        entityUid = EntityUid.Invalid;
        return false;
    }

    private static void PrintResult(
        IConsoleShell shell,
        string target,
        PriceBreakdown breakdown,
        double? staticPrice,
        bool prototypeNote)
    {
        var slot = breakdown.SlotResult;
        shell.WriteLine($"=== {target} ===");
        shell.WriteLine($"Source: {slot.Source} | BaseSlot: {slot.BasePrice:F2} -> FinalSlot: {slot.FinalPrice:F2} | TotalPricingSystem: {breakdown.TotalPrice:F2}");
        if (staticPrice != null)
            shell.WriteLine($"Legacy StaticPrice: {staticPrice.Value:F2}");

        if (slot.WinningRecipeId != null)
            shell.WriteLine($"Winning Recipe: [{slot.WinningProviderId}] {slot.WinningRecipeId}");

        if (slot.Ingredients.Count > 0)
        {
            shell.WriteLine("Ingredients:");
            foreach (var ing in slot.Ingredients)
            {
                shell.WriteLine($"  - {ing.Kind} {ing.Id}: {ing.Quantity:F2} * {ing.UnitPrice:F4} = {ing.TotalPrice:F2}");
            }
        }

        if (slot.Modifiers.Count > 0)
        {
            shell.WriteLine("Modifiers:");
            foreach (var mod in slot.Modifiers)
            {
                shell.WriteLine($"  - {mod.Source}: x{mod.Multiplier:F4} + {mod.FlatDelta:F2}");
            }
        }

        var hasBreakdown =
            breakdown.EventHandled ||
            Math.Abs(breakdown.EventPrice) > 1e-6 ||
            breakdown.BatteryPrice > 0.0 ||
            breakdown.MaterialsPrice > 0.0 ||
            breakdown.SolutionsPrice > 0.0 ||
            breakdown.StackPrice > 0.0 ||
            (!breakdown.SlotSkippedByStackPrice && breakdown.SlotPrice > 0.0) ||
            breakdown.Containers.Count > 0;

        if (hasBreakdown)
        {
            shell.WriteLine("Breakdown:");
            if (breakdown.EventHandled)
            {
                shell.WriteLine($"  - Event (Handled): {breakdown.EventPrice:F2}");
                if (breakdown.BatteryPrice > 0.0 && breakdown.BatteryCharge != null && breakdown.BatteryPricePerJoule != null)
                {
                    shell.WriteLine($"      Battery: {breakdown.BatteryCharge.Value:F2} J * {breakdown.BatteryPricePerJoule.Value:F4} = {breakdown.BatteryPrice:F2}");
                }
            }
            else
            {
                if (Math.Abs(breakdown.EventPrice) > 1e-6)
                {
                    shell.WriteLine($"  - Event (PriceCalculationEvent): {breakdown.EventPrice:F2}");
                    if (breakdown.BatteryPrice > 0.0 && breakdown.BatteryCharge != null && breakdown.BatteryPricePerJoule != null)
                    {
                        shell.WriteLine($"      Battery: {breakdown.BatteryCharge.Value:F2} J * {breakdown.BatteryPricePerJoule.Value:F4} = {breakdown.BatteryPrice:F2}");
                    }

                    var otherEvent = breakdown.EventPrice - breakdown.BatteryPrice;
                    if (Math.Abs(otherEvent) > 0.005)
                    {
                        shell.WriteLine($"      Other event handlers: {otherEvent:F2}");
                    }
                }

                if (breakdown.MaterialsPrice > 0.0)
                    shell.WriteLine($"  - Materials: {breakdown.MaterialsPrice:F2}");

                if (breakdown.SolutionsPrice > 0.0)
                    shell.WriteLine($"  - Solutions: {breakdown.SolutionsPrice:F2}");

                if (breakdown.StackPrice > 0.0)
                {
                    if (breakdown.StackCount != null && breakdown.StackUnitPrice != null)
                    {
                        shell.WriteLine($"  - StackPrice: {breakdown.StackCount.Value} * {breakdown.StackUnitPrice.Value:F2} = {breakdown.StackPrice:F2} (replaces Dynamic/Static slot)");
                    }
                    else
                    {
                        shell.WriteLine($"  - StackPrice: {breakdown.StackPrice:F2} (replaces Dynamic/Static slot)");
                    }
                }

                if (!breakdown.SlotSkippedByStackPrice && breakdown.SlotPrice > 0.0)
                    shell.WriteLine($"  - Dynamic/Static Slot ({slot.Source}): {breakdown.SlotPrice:F2}");

                if (breakdown.Containers.Count > 0)
                {
                    shell.WriteLine($"  - Containers: {breakdown.ContainersPrice:F2}");
                    PrintContainers(shell, breakdown.Containers, "      ");
                }
            }
        }

        if (prototypeNote)
            shell.WriteLine("Note: Prototype estimate excludes live Battery charge and spawned Container contents. Pass a spawned entity UID for the full breakdown.");
    }

    private static void PrintContainers(
        IConsoleShell shell,
        IReadOnlyList<ContainerPriceBreakdown> containers,
        string indent)
    {
        foreach (var container in containers)
        {
            shell.WriteLine($"{indent}[{container.ContainerId}] ({container.TotalPrice:F2}):");
            var itemIndent = indent + "  ";
            var entries = GroupContainerItems(container.Items);

            foreach (var entry in entries)
            {
                var item = entry.Sample;
                var protoLabel = item.PrototypeId ?? item.Entity?.ToString() ?? "unknown";
                var summaryText = string.IsNullOrEmpty(entry.Summary) ? string.Empty : $" [{entry.Summary}]";

                if (entry.Count > 1)
                {
                    var groupTotal = item.TotalPrice * entry.Count;
                    shell.WriteLine($"{itemIndent}- {entry.Count}x {item.DisplayName} ({protoLabel}): {entry.Count} * {item.TotalPrice:F2} = {groupTotal:F2}{summaryText}");
                }
                else
                {
                    shell.WriteLine($"{itemIndent}- {item.DisplayName} ({protoLabel}): {item.TotalPrice:F2}{summaryText}");
                }

                if (!string.IsNullOrEmpty(entry.IngredientsText))
                    shell.WriteLine($"{itemIndent}    Ingredients: {entry.IngredientsText}");

                if (item.Containers.Count > 0)
                    PrintContainers(shell, item.Containers, itemIndent + "    ");
            }
        }
    }

    private static List<GroupedContainerEntry> GroupContainerItems(IReadOnlyList<PriceBreakdown> items)
    {
        var result = new List<GroupedContainerEntry>();
        var leafIndexByKey = new Dictionary<LeafGroupKey, int>();

        foreach (var item in items)
        {
            var summary = BuildChildSummary(item);
            var ingredientsText = BuildCompactIngredients(item);

            if (item.Containers.Count == 0 && !item.TruncatedByDepth)
            {
                var key = new LeafGroupKey(
                    item.PrototypeId ?? string.Empty,
                    item.DisplayName,
                    Math.Round(item.TotalPrice, 2),
                    summary,
                    ingredientsText);

                if (leafIndexByKey.TryGetValue(key, out var idx))
                {
                    result[idx].Count++;
                    continue;
                }

                leafIndexByKey[key] = result.Count;
            }

            result.Add(new GroupedContainerEntry(item, summary, ingredientsText));
        }

        return result;
    }

    private static string BuildChildSummary(PriceBreakdown item)
    {
        var parts = new List<string>();

        if (item.TruncatedByDepth)
            parts.Add("depth limit reached");

        if (item.EventHandled)
        {
            parts.Add($"Event: {item.EventPrice:F2}");
            if (item.BatteryPrice > 0.0 && item.BatteryCharge != null && item.BatteryPricePerJoule != null)
            {
                parts.Add($"Battery: {item.BatteryCharge.Value:F2} J * {item.BatteryPricePerJoule.Value:F4} = {item.BatteryPrice:F2}");
            }

            return string.Join(", ", parts);
        }

        if (item.BatteryPrice > 0.0 && item.BatteryCharge != null && item.BatteryPricePerJoule != null)
        {
            parts.Add($"Battery: {item.BatteryCharge.Value:F2} J * {item.BatteryPricePerJoule.Value:F4} = {item.BatteryPrice:F2}");
        }

        var otherEvent = item.EventPrice - item.BatteryPrice;
        if (Math.Abs(otherEvent) > 0.005)
            parts.Add($"Event: {otherEvent:F2}");

        if (item.MaterialsPrice > 0.0)
            parts.Add($"Materials: {item.MaterialsPrice:F2}");

        if (item.SolutionsPrice > 0.0)
            parts.Add($"Solutions: {item.SolutionsPrice:F2}");

        if (item.StackPrice > 0.0)
        {
            if (item.StackCount != null && item.StackUnitPrice != null)
            {
                parts.Add($"Stack: {item.StackCount.Value} * {item.StackUnitPrice.Value:F2} = {item.StackPrice:F2}");
            }
            else
            {
                parts.Add($"Stack: {item.StackPrice:F2}");
            }
        }

        if (!item.SlotSkippedByStackPrice && item.SlotPrice > 0.0)
        {
            if (item.SlotResult.WinningRecipeId != null)
                parts.Add($"Recipe: [{item.SlotResult.WinningProviderId}] {item.SlotResult.WinningRecipeId}");
            else
                parts.Add($"Slot ({item.SlotResult.Source}): {item.SlotPrice:F2}");
        }

        if (item.Containers.Count > 0)
            parts.Add($"Containers: {item.ContainersPrice:F2}");

        return string.Join(", ", parts);
    }

    private static string BuildCompactIngredients(PriceBreakdown item)
    {
        if (item.SlotSkippedByStackPrice || item.SlotResult.Ingredients.Count == 0)
            return string.Empty;

        var parts = new List<string>(item.SlotResult.Ingredients.Count);
        foreach (var ing in item.SlotResult.Ingredients)
        {
            parts.Add($"{ing.Kind} {ing.Id} {ing.Quantity:F2} * {ing.UnitPrice:F4} = {ing.TotalPrice:F2}");
        }

        return string.Join(", ", parts);
    }

    private sealed class GroupedContainerEntry
    {
        public PriceBreakdown Sample { get; }
        public string Summary { get; }
        public string IngredientsText { get; }
        public int Count { get; set; }

        public GroupedContainerEntry(PriceBreakdown sample, string summary, string ingredientsText)
        {
            Sample = sample;
            Summary = summary;
            IngredientsText = ingredientsText;
            Count = 1;
        }
    }

    private readonly record struct LeafGroupKey(
        string PrototypeId,
        string DisplayName,
        double RoundedTotalPrice,
        string Summary,
        string IngredientsText);
}

[AdminCommand(AdminFlags.Debug)]
public sealed partial class PricingInvalidateCommand : IConsoleCommand
{
    [Dependency] private IEntityManager _entMan = default!;

    public string Command => "pricinginvalidate";
    public string Description => "Invalidates the dynamic pricing cache and refreshes open vending UIs.";
    public string Help => "Usage: pricinginvalidate";

    public void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        var dynamicPricing = _entMan.System<ForgeDynamicPricingSystem>();
        dynamicPricing.InvalidateEconomyCache();
        shell.WriteLine($"Dynamic pricing cache invalidated. EconomyEpoch is now {dynamicPricing.EconomyEpoch}.");
    }
}
