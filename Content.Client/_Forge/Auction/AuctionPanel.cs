using System.Linq;
using Content.Shared._Forge.Auction;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;
using static Content.Client._Forge.Auction.AuctionWidgets;

namespace Content.Client._Forge.Auction;

/// <summary>
/// The whole auction UI. Lives in the terminal window and in the window the PDA program opens;
/// <see cref="AuctionConsoleState.AtTerminal"/> says which, since only a terminal has pallets.
/// </summary>
public sealed partial class AuctionPanel : BoxContainer
{
    [Dependency] private IPrototypeManager _proto = default!;

    public event Action<AuctionAction>? OnAction;

    private enum Page
    {
        Market,
        Sell,
        MyLots,
        Purchases,
    }

    private AuctionConsoleState? _state;
    private Page _page = Page.Market;

    /// <summary>
    /// Key of the button waiting for its second press, so a rebuild keeps it armed.
    /// </summary>
    private string? _armedKey;

    private readonly Label _balanceValue;
    private readonly Label _pendingValue;
    private readonly Button _claimButton;
    private readonly Label _slotsValue;
    private readonly Button _buySlotButton;
    private readonly Label _modeLabel;
    private readonly Label _closedLabel;
    private readonly Label _rulesLabel;

    private readonly Dictionary<Page, Button> _tabButtons = new();
    private readonly Dictionary<Page, Control> _pages = new();

    public AuctionPanel()
    {
        IoCManager.InjectDependencies(this);

        Orientation = LayoutOrientation.Vertical;
        HorizontalExpand = true;
        VerticalExpand = true;

        // Header: money, slots, where we are.
        var header = Panel(PanelColor, padding: 8f);
        header.Margin = new Thickness(0, 0, 0, 6);
        var headerRow = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 18 };
        header.AddChild(headerRow);

        _balanceValue = Text(string.Empty, Gold, "LabelHeading");
        headerRow.AddChild(Stat(Loc.GetString("forge-auction-balance"), _balanceValue));

        _pendingValue = Text(string.Empty, null, "LabelHeading");
        _claimButton = new Button { Text = Loc.GetString("forge-auction-claim-balance") };
        _claimButton.OnPressed += _ => Send(new AuctionClaimBalanceAction());
        headerRow.AddChild(Stat(Loc.GetString("forge-auction-pending"), _pendingValue, _claimButton));

        _slotsValue = Text(string.Empty, null, "LabelHeading");
        _buySlotButton = new Button();
        _buySlotButton.OnPressed += _ => OnBuySlotPressed();
        headerRow.AddChild(Stat(Loc.GetString("forge-auction-slots"), _slotsValue, _buySlotButton));

        headerRow.AddChild(new Control { HorizontalExpand = true });

        var modeBox = new BoxContainer { Orientation = LayoutOrientation.Vertical, VerticalAlignment = VAlignment.Center };
        _closedLabel = Text(Loc.GetString("forge-auction-disabled"), Red);
        _closedLabel.HorizontalAlignment = HAlignment.Right;
        _modeLabel = Text(string.Empty, Muted, "LabelSubText");
        _modeLabel.HorizontalAlignment = HAlignment.Right;
        modeBox.AddChild(_closedLabel);
        modeBox.AddChild(_modeLabel);
        headerRow.AddChild(modeBox);

        AddChild(header);

        // Tabs.
        var tabRow = new BoxContainer { Orientation = LayoutOrientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
        var group = new ButtonGroup(false);
        foreach (var page in new[] { Page.Market, Page.Sell, Page.MyLots, Page.Purchases })
        {
            var button = new Button
            {
                ToggleMode = true,
                Group = group,
                MinWidth = 140,
                StyleClasses = { page == Page.Market ? "OpenRight" : page == Page.Purchases ? "OpenLeft" : "OpenBoth" },
            };
            var captured = page;
            button.OnPressed += _ => ShowPage(captured);
            _tabButtons[page] = button;
            tabRow.AddChild(button);
        }

        AddChild(tabRow);

        // Pages.
        var pageHost = new Control { HorizontalExpand = true, VerticalExpand = true };
        _pages[Page.Market] = BuildMarketPage();
        _pages[Page.Sell] = BuildSellPage();
        _pages[Page.MyLots] = BuildMyLotsPage();
        _pages[Page.Purchases] = BuildPurchasesPage();
        foreach (var page in _pages.Values)
        {
            pageHost.AddChild(page);
        }

        AddChild(pageHost);

        _rulesLabel = Text(string.Empty, Muted, "LabelSubText");
        _rulesLabel.Margin = new Thickness(2, 4, 2, 0);
        AddChild(_rulesLabel);

        _tabButtons[Page.Market].Pressed = true;
        ShowPage(Page.Market);
    }

    public void UpdateState(AuctionConsoleState state)
    {
        _state = state;

        _balanceValue.Text = Money(state.Balance);
        _pendingValue.Text = Money(state.PendingBalance);
        _pendingValue.FontColorOverride = state.PendingBalance > 0 ? Green : Muted;
        _claimButton.Visible = state.PendingBalance > 0;

        _slotsValue.Text = $"{state.SlotsUsed} / {state.SlotsTotal}";
        _slotsValue.FontColorOverride = state.SlotsUsed >= state.SlotsTotal ? Orange : null;
        _buySlotButton.Visible = state.NextSlotPrice > 0;
        _buySlotButton.Disabled = !state.Enabled || state.Balance < state.NextSlotPrice;
        _buySlotButton.Text = _armedKey == SlotKey
            ? Loc.GetString("forge-auction-buy-slot-confirm", ("price", Money(state.NextSlotPrice)))
            : Loc.GetString("forge-auction-buy-slot", ("price", Money(state.NextSlotPrice)));
        SetCaution(_buySlotButton, _armedKey == SlotKey);

        _closedLabel.Visible = !state.Enabled;
        _modeLabel.Text = state.AtTerminal
            ? Loc.GetString("forge-auction-mode-terminal", ("pallets", state.PalletCount))
            : Loc.GetString("forge-auction-mode-pda");

        _rulesLabel.Text = Loc.GetString("forge-auction-rules",
            ("fee", Percent(state.ListingFee)),
            ("minFee", Money(state.MinListingFee)),
            ("commission", Percent(state.Commission)),
            ("step", Percent(state.MinBidStep)));

        var waiting = state.Purchases.Count(p => p.AwaitingPickup);
        _tabButtons[Page.Market].Text = Loc.GetString("forge-auction-tab-market", ("count", state.Lots.Count));
        _tabButtons[Page.Sell].Text = Loc.GetString("forge-auction-tab-sell");
        _tabButtons[Page.MyLots].Text = Loc.GetString("forge-auction-tab-my-lots", ("count", state.SlotsUsed));
        _tabButtons[Page.Purchases].Text = Loc.GetString("forge-auction-tab-purchases", ("count", waiting));

        UpdateMarket();
        UpdateSell();
        UpdateMyLots();
        UpdatePurchases();
    }

    private void ShowPage(Page page)
    {
        _page = page;
        foreach (var (key, control) in _pages)
        {
            control.Visible = key == page;
        }
    }

    private void Send(AuctionAction action)
    {
        _armedKey = null;
        OnAction?.Invoke(action);
    }

    #region Confirm buttons

    private const string SlotKey = "slot";

    private void OnBuySlotPressed()
    {
        if (_state == null)
            return;

        if (_armedKey != SlotKey)
        {
            _armedKey = SlotKey;
            UpdateState(_state);
            return;
        }

        Send(new AuctionBuySlotAction(_state.NextSlotPrice));
    }

    /// <summary>
    /// A button that needs two presses: the first arms it and shows <paramref name="confirmText"/>.
    /// </summary>
    private Button ConfirmButton(string key, string text, string confirmText, Action onConfirm, Action rebuild)
    {
        var armed = _armedKey == key;
        var button = new Button { Text = armed ? confirmText : text };
        SetCaution(button, armed);

        button.OnPressed += _ =>
        {
            if (_armedKey != key)
            {
                _armedKey = key;
                rebuild();
                return;
            }

            _armedKey = null;
            onConfirm();
        };

        return button;
    }

    private static void SetCaution(Button button, bool on)
    {
        if (on)
            button.StyleClasses.Add("Caution");
        else
            button.StyleClasses.Remove("Caution");
    }

    #endregion

    private static Control Stat(string caption, Label value, Button? action = null)
    {
        var box = new BoxContainer { Orientation = LayoutOrientation.Vertical };
        box.AddChild(Text(caption, Muted, "LabelSubText"));

        var row = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 8 };
        row.AddChild(value);
        if (action != null)
        {
            action.VerticalAlignment = VAlignment.Center;
            row.AddChild(action);
        }

        box.AddChild(row);
        return box;
    }

    private static ScrollContainer Scroll(Control content)
    {
        var scroll = new ScrollContainer
        {
            HScrollEnabled = false,
            HorizontalExpand = true,
            VerticalExpand = true,
        };
        scroll.AddChild(content);
        return scroll;
    }

    private static BoxContainer Column(int separation = 4)
    {
        return new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            HorizontalExpand = true,
            SeparationOverride = separation,
        };
    }

    private static BoxContainer Row(int separation = 6)
    {
        return new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            SeparationOverride = separation,
        };
    }

    private Control Empty(string text)
    {
        var label = Text(text, Muted);
        label.HorizontalAlignment = HAlignment.Center;
        label.Margin = new Thickness(8, 24);
        return label;
    }
}
