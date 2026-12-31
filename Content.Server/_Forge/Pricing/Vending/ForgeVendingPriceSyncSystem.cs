using Content.Server._Forge.Pricing.Abstractions;
using Content.Server.VendingMachines;
using Content.Shared._Forge.CCVars;
using Content.Shared._Forge.Pricing.Vending;
using Content.Shared.VendingMachines;
using Robust.Server.GameObjects;
using Robust.Shared.Configuration;
using Robust.Shared.Prototypes;

namespace Content.Server._Forge.Pricing.Vending;

/// <summary>
/// Synchronizes server-authoritative item prices to open vending machine UIs when opened, restocked,
/// or when dynamic pricing cache is invalidated.
/// </summary>
public sealed partial class ForgeVendingPriceSyncSystem : EntitySystem
{
    [Dependency] private UserInterfaceSystem _ui = default!;
    [Dependency] private VendingMachineSystem _vending = default!;
    [Dependency] private IPrototypeManager _protoMan = default!;
    [Dependency] private IConfigurationManager _cfg = default!;

    private bool _syncEnabled = true;

    public override void Initialize()
    {
        base.Initialize();

        _cfg.OnValueChanged(ForgeCCVars.DynamicPricingVendingSyncEnabled, OnSyncEnabledChanged, invokeImmediately: true);

        SubscribeLocalEvent<VendingMachineComponent, BoundUIOpenedEvent>(OnUiOpened);
        SubscribeLocalEvent<ForgePricingInvalidatedEvent>(OnPricingInvalidated);
        SubscribeLocalEvent<ForgeVendingInventoryChangedEvent>(OnInventoryChanged);
    }

    public override void Shutdown()
    {
        _cfg.UnsubValueChanged(ForgeCCVars.DynamicPricingVendingSyncEnabled, OnSyncEnabledChanged);
        base.Shutdown();
    }

    private void OnSyncEnabledChanged(bool value)
    {
        _syncEnabled = value;
    }

    private void OnUiOpened(Entity<VendingMachineComponent> ent, ref BoundUIOpenedEvent args)
    {
        if (!args.UiKey.Equals(VendingMachineUiKey.Key))
            return;

        PushPrices(ent.Owner, ent.Comp);
    }

    private void OnPricingInvalidated(ForgePricingInvalidatedEvent args)
    {
        if (!_syncEnabled)
            return;

        var query = EntityQueryEnumerator<VendingMachineComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (!_ui.IsUiOpen(uid, VendingMachineUiKey.Key))
                continue;

            if (args.GridUid != null && Transform(uid).GridUid != args.GridUid)
                continue;

            PushPrices(uid, comp);
        }
    }

    private void OnInventoryChanged(ForgeVendingInventoryChangedEvent args)
    {
        if (!_syncEnabled)
            return;

        if (!TryComp<VendingMachineComponent>(args.VendingMachine, out var comp))
            return;

        if (!_ui.IsUiOpen(args.VendingMachine, VendingMachineUiKey.Key))
            return;

        PushPrices(args.VendingMachine, comp);
    }

    public void PushPrices(EntityUid uid, VendingMachineComponent comp)
    {
        if (!_syncEnabled)
            return;

        var prices = new Dictionary<string, int>();
        CollectPrices(uid, comp, comp.Inventory, prices);
        CollectPrices(uid, comp, comp.EmaggedInventory, prices);
        CollectPrices(uid, comp, comp.ContrabandInventory, prices);

        _ui.SetUiState(uid, VendingMachineUiKey.Key, new ForgeVendingPricesBuiState(prices));
    }

    private void CollectPrices(
        EntityUid uid,
        VendingMachineComponent comp,
        Dictionary<string, VendingMachineInventoryEntry> inventory,
        Dictionary<string, int> prices)
    {
        foreach (var itemId in inventory.Keys)
        {
            if (prices.ContainsKey(itemId))
                continue;

            if (!_protoMan.TryIndex<EntityPrototype>(itemId, out var proto))
                continue;

            prices[itemId] = _vending.GetItemPrice(uid, proto, comp);
        }
    }
}
