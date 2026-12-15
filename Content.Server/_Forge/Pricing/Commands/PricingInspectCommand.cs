using Content.Server._Forge.Pricing.Systems;
using Content.Server.Administration;
using Content.Server.Cargo.Systems;
using Content.Shared._Forge.Pricing;
using Content.Shared.Administration;
using Content.Shared.Cargo.Components;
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
        var dynamicPricing = _entMan.System<ForgeDynamicPricingSystem>();
        var pricing = _entMan.System<PricingSystem>();

        if (TryResolveTargetEntity(args[0], out var uid))
        {
            var result = dynamicPricing.InspectEntityPrice(uid, context);
            var total = pricing.GetPrice(uid, true, context);
            var staticPrice = _entMan.TryGetComponent<StaticPriceComponent>(uid, out var sp) ? sp.Price : (double?) null;
            PrintResult(shell, $"Entity {_entMan.ToPrettyString(uid)}", result, staticPrice, total);
            return;
        }

        if (_protoMan.TryIndex<EntityPrototype>(args[0], out var proto))
        {
            var result = dynamicPricing.InspectPrototypePrice(proto, context);
            var total = pricing.GetEstimatedPrice(proto, context);
            var staticPrice = proto.TryComp<StaticPriceComponent>(out var sp, _compFactory) ? sp.Price : (double?) null;
            PrintResult(shell, $"Prototype {proto.ID}", result, staticPrice, total);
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
        DynamicPriceResult result,
        double? staticPrice,
        double totalAppraisal)
    {
        shell.WriteLine($"=== {target} ===");
        shell.WriteLine($"Source: {result.Source} | BaseSlot: {result.BasePrice:F2} -> FinalSlot: {result.FinalPrice:F2} | TotalPricingSystem: {totalAppraisal:F2}");
        if (staticPrice != null)
            shell.WriteLine($"Legacy StaticPrice: {staticPrice.Value:F2}");

        if (result.WinningRecipeId != null)
            shell.WriteLine($"Winning Recipe: [{result.WinningProviderId}] {result.WinningRecipeId}");

        if (result.Ingredients.Count > 0)
        {
            shell.WriteLine("Ingredients:");
            foreach (var ing in result.Ingredients)
            {
                shell.WriteLine($"  - {ing.Kind} {ing.Id}: {ing.Quantity:F2} * {ing.UnitPrice:F4} = {ing.TotalPrice:F2}");
            }
        }

        if (result.Modifiers.Count > 0)
        {
            shell.WriteLine("Modifiers:");
            foreach (var mod in result.Modifiers)
            {
                shell.WriteLine($"  - {mod.Source}: x{mod.Multiplier:F4} + {mod.FlatDelta:F2}");
            }
        }
    }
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
