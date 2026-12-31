using Content.Client.UserInterface.Controls;
using Content.Client.VendingMachines.UI;
using Content.Shared.VendingMachines;
using Robust.Client.UserInterface;
using Robust.Shared.Input;
using System.Linq;
using Content.Client._Mono.Economy;
// WOLFGATE(EngineCompat) START: Engine v291 serialization generation cannot use a namespace named Component.
// using Content.Shared._Mono.Economy.Component; // Mono
using Content.Shared._Mono.Economy.Components; // Mono
// WOLFGATE END
using Robust.Client.GameObjects;
using Content.Shared._NF.Bank.Components; // Frontier
using Content.Shared._Forge.Pricing.Vending; // Forge-Change
using Content.Shared.Containers.ItemSlots; // Frontier
using Content.Shared.Stacks; // Frontier

namespace Content.Client.VendingMachines
{
    public sealed partial class VendingMachineBoundUserInterface : BoundUserInterface
    {
        [Dependency] private CreditReceiverSystem _credit = default!; // Mono

        [ViewVariables]
        private VendingMachineMenu? _menu;

        [ViewVariables]
        private List<VendingMachineInventoryEntry> _cachedInventory = new();

        // Frontier: market price modifier & balance
        private UserInterfaceSystem _uiSystem = default!;
        private ItemSlotsSystem _itemSlots = default!;

        [ViewVariables]
        private float _mod = 1f;
        [ViewVariables]
        private int _balance = 0;
        [ViewVariables]
        private int _cashSlotBalance = 0;
        // End Frontier
        [ViewVariables]
        private bool _requiresCash; // mono
        [ViewVariables]
        private Dictionary<string, int>? _serverPrices; // Forge-Change

        public VendingMachineBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
        {
        }

        protected override void Open()
        {
            base.Open();

            // Frontier: state, market modifier, balance status
            _uiSystem = EntMan.System<UserInterfaceSystem>();
            _itemSlots = EntMan.System<ItemSlotsSystem>();

            if (EntMan.TryGetComponent<MarketModifierComponent>(Owner, out var market))
                _mod = market.Mod;
            // End Frontier

            _menu = this.CreateWindowCenteredLeft<VendingMachineMenu>();
            // Frontier: no exceptions
            if (EntMan.TryGetComponent(Owner, out MetaDataComponent? meta))
                _menu.Title = meta.EntityName;
            else
                _menu.Title = Loc.GetString("vending-machine-nf-fallback-title");
            // End Frontier: no exceptions
            _menu.OnItemSelected += OnItemSelected;
            _menu.WfVendor = Owner; // WOLFGATE(TradeGoods): the menu reads the vendor's live trade-good prices
            Update();
        }

        public override void Update()
        {
            // WOLFGATE: skip updates queued before Open(), _uiSystem is still null and the NRE crashes state handling
            // The engine lists a BUI as open a tick before it calls Open(), so vending/cash state can land in between.
            if (!IsOpened)
                return;

            var system = EntMan.System<VendingMachineSystem>();
            _cachedInventory = system.GetAllInventory(Owner);

            // Frontier: state, market modifier, balance status
            var uiUsers = _uiSystem.GetActors(Owner, UiKey);
            foreach (var uiUser in uiUsers)
            {
                if (EntMan.TryGetComponent<BankAccountComponent>(uiUser, out var bank))
                    _balance = bank.Balance;
            }
            /// Forge-Change-Start
            _requiresCash = EntMan.TryGetComponent<VendingMachineComponent>(Owner, out var vendingMachine)
                && vendingMachine.RequiresCash;
            if (EntMan.HasComponent<CreditReceiverComponent>(Owner))
            {
                _credit.TryGetCash(Owner, out _, out var cash);
                _cashSlotBalance = cash;
            }
            else
            {
                _cashSlotBalance = 0;
            }
            // End Frontier

            _menu?.Populate(_cachedInventory, true, _mod, _balance, _cashSlotBalance, _requiresCash, _serverPrices); // Forge-Change
        }

        // Forge-Change-Start: store server-authoritative item prices and refresh menu when open
        protected override void UpdateState(BoundUserInterfaceState state)
        {
            base.UpdateState(state);

            if (state is ForgeVendingPricesBuiState priceState)
            {
                _serverPrices = priceState.Prices;
                if (_menu != null)
                    Update();
            }
        }
        // Forge-Change-End

        public void Refresh() => Update();

        private void OnItemSelected(GUIBoundKeyEventArgs args, ListData data)
        {
            if (args.Function != EngineKeyFunctions.UIClick)
                return;

            if (data is not VendorItemsListData { ItemIndex: var itemIndex })
                return;

            if (_cachedInventory.Count == 0)
                return;

            var selectedItem = _cachedInventory.ElementAtOrDefault(itemIndex);

            if (selectedItem == null)
                return;

            SendMessage(new VendingMachineEjectMessage(selectedItem.Type, selectedItem.ID));
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (!disposing)
                return;

            if (_menu == null)
                return;

            _menu.OnItemSelected -= OnItemSelected;
            _menu.OnClose -= Close;
            _menu.Dispose();
        }
    }
}
