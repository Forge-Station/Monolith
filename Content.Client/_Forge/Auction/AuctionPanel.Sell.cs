using System.Linq;
using Content.Shared._Forge.Auction;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using static Content.Client._Forge.Auction.AuctionWidgets;

namespace Content.Client._Forge.Auction;

public sealed partial class AuctionPanel
{
    private readonly HashSet<NetEntity> _selectedItems = new();
    private List<int> _durations = new();

    private Control _sellTerminal = default!;
    private Control _sellPda = default!;
    private Label _palletInfo = default!;
    private BoxContainer _palletList = default!;
    private LineEdit _titleEdit = default!;
    private LineEdit _descriptionEdit = default!;
    private LineEdit _startEdit = default!;
    private CheckBox _buyoutCheck = default!;
    private LineEdit _buyoutEdit = default!;
    private OptionButton _durationButton = default!;
    private Label _selectionSummary = default!;
    private Label _feeLabel = default!;
    private Label _netLabel = default!;
    private Label _sellError = default!;
    private Button _createButton = default!;

    private Control BuildSellPage()
    {
        var host = new Control { HorizontalExpand = true, VerticalExpand = true };

        // From a PDA there are no pallets to list from.
        var pdaNotice = Panel(PanelColor, padding: 20f);
        var pdaBox = Column(8);
        pdaBox.VerticalAlignment = VAlignment.Center;
        var pdaTitle = Text(Loc.GetString("forge-auction-sell-pda-title"), Gold, "LabelHeading");
        pdaTitle.HorizontalAlignment = HAlignment.Center;
        var pdaText = new Label
        {
            Text = Loc.GetString("forge-auction-sell-pda-text"),
            HorizontalAlignment = HAlignment.Center,
            Align = Label.AlignMode.Center,
            FontColorOverride = Muted,
        };
        pdaBox.AddChild(pdaTitle);
        pdaBox.AddChild(pdaText);
        pdaNotice.AddChild(pdaBox);
        _sellPda = pdaNotice;
        host.AddChild(pdaNotice);

        var page = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 6 };

        // Left: what is on the pallets.
        var left = new BoxContainer { Orientation = LayoutOrientation.Vertical, HorizontalExpand = true, SeparationOverride = 4 };
        var toolbar = Row();
        _palletInfo = Text(string.Empty, Muted);
        _palletInfo.HorizontalExpand = true;
        _palletInfo.VerticalAlignment = VAlignment.Center;
        toolbar.AddChild(_palletInfo);

        var selectAll = new Button { Text = Loc.GetString("forge-auction-select-all") };
        selectAll.OnPressed += _ => ToggleSelectAll();
        toolbar.AddChild(selectAll);

        var refresh = new Button { Text = Loc.GetString("forge-auction-refresh") };
        refresh.OnPressed += _ => Send(new AuctionRefreshAction());
        toolbar.AddChild(refresh);
        left.AddChild(toolbar);

        var listPanel = Panel(PageColor, padding: 4f);
        listPanel.VerticalExpand = true;
        _palletList = Column(3);
        listPanel.AddChild(Scroll(_palletList));
        left.AddChild(listPanel);
        page.AddChild(left);

        // Right: the lot form.
        var right = Panel(PanelColor, padding: 10f);
        right.MinWidth = 330;
        right.MaxWidth = 330;
        var form = Column(6);

        form.AddChild(Text(Loc.GetString("forge-auction-new-lot"), Gold, "LabelHeading"));
        _selectionSummary = Text(string.Empty, Muted, "LabelSubText");
        form.AddChild(_selectionSummary);

        _titleEdit = new LineEdit { PlaceHolder = Loc.GetString("forge-auction-field-title-placeholder") };
        form.AddChild(Field(Loc.GetString("forge-auction-field-title"), _titleEdit));

        _descriptionEdit = new LineEdit { PlaceHolder = Loc.GetString("forge-auction-field-description-placeholder") };
        form.AddChild(Field(Loc.GetString("forge-auction-field-description"), _descriptionEdit));

        var startRow = Row(4);
        _startEdit = new LineEdit { HorizontalExpand = true };
        _startEdit.IsValid = text => text.Length <= 9 && text.All(char.IsDigit);
        _startEdit.OnTextChanged += _ => UpdateSellForm();
        startRow.AddChild(_startEdit);
        var suggest = new Button { Text = Loc.GetString("forge-auction-suggest-price") };
        suggest.OnPressed += _ => SuggestStartPrice();
        startRow.AddChild(suggest);
        form.AddChild(Field(Loc.GetString("forge-auction-field-start"), startRow));

        _buyoutCheck = new CheckBox { Text = Loc.GetString("forge-auction-field-buyout-enable") };
        _buyoutCheck.OnToggled += _ =>
        {
            _buyoutEdit.Editable = _buyoutCheck.Pressed;
            UpdateSellForm();
        };
        _buyoutEdit = new LineEdit { Editable = false, PlaceHolder = Loc.GetString("forge-auction-field-buyout-placeholder") };
        _buyoutEdit.IsValid = text => text.Length <= 9 && text.All(char.IsDigit);
        _buyoutEdit.OnTextChanged += _ => UpdateSellForm();
        form.AddChild(_buyoutCheck);
        form.AddChild(_buyoutEdit);

        _durationButton = new OptionButton();
        _durationButton.OnItemSelected += args =>
        {
            _durationButton.SelectId(args.Id);
            UpdateSellForm();
        };
        form.AddChild(Field(Loc.GetString("forge-auction-field-duration"), _durationButton));

        var costs = Panel(CardColor, padding: 8f);
        var costsBox = Column(2);
        _feeLabel = Text(string.Empty, null, "LabelSubText");
        _netLabel = Text(string.Empty, Green, "LabelSubText");
        costsBox.AddChild(_feeLabel);
        costsBox.AddChild(_netLabel);
        costs.AddChild(costsBox);
        form.AddChild(costs);

        _sellError = Text(string.Empty, Orange, "LabelSubText");
        form.AddChild(_sellError);

        _createButton = new Button { Text = Loc.GetString("forge-auction-create-lot"), StyleClasses = { "ButtonColorGreen" } };
        _createButton.OnPressed += _ => CreateLot();
        form.AddChild(_createButton);

        right.AddChild(Scroll(form));
        page.AddChild(right);

        _sellTerminal = page;
        host.AddChild(page);
        return host;
    }

    private static Control Field(string caption, Control input)
    {
        var box = Column(2);
        box.AddChild(Text(caption, Muted, "LabelSubText"));
        box.AddChild(input);
        return box;
    }

    private void UpdateSell()
    {
        if (_state == null)
            return;

        _sellPda.Visible = !_state.AtTerminal;
        _sellTerminal.Visible = _state.AtTerminal;
        if (!_state.AtTerminal)
            return;

        UpdateDurations(_state.Durations);

        var present = _state.PalletItems.Select(i => i.Entity).ToHashSet();
        _selectedItems.RemoveWhere(e => !present.Contains(e));

        RebuildPalletList();
        UpdateSellForm();
    }

    private void RebuildPalletList()
    {
        _palletList.RemoveAllChildren();
        if (_state == null)
            return;

        _palletInfo.Text = _state.PalletCount == 0
            ? Loc.GetString("forge-auction-no-pallets")
            : Loc.GetString("forge-auction-pallet-info", ("pallets", _state.PalletCount), ("items", _state.PalletItems.Count));

        if (_state.PalletItems.Count == 0)
        {
            _palletList.AddChild(Empty(Loc.GetString("forge-auction-pallet-empty")));
            return;
        }

        foreach (var item in _state.PalletItems)
        {
            var selected = _selectedItems.Contains(item.Entity);
            var button = new ContainerButton { HorizontalExpand = true };
            var entity = item.Entity;
            button.OnPressed += _ =>
            {
                if (!_selectedItems.Remove(entity))
                    _selectedItems.Add(entity);

                RebuildPalletList();
                UpdateSellForm();
            };

            var card = new PanelContainer
            {
                PanelOverride = Box(selected ? Gold.WithAlpha(0.12f) : CardColor, selected ? Gold : CardHoverBorder, 1f, 5f),
            };

            var row = Row(10);
            var check = new CheckBox { Pressed = selected, VerticalAlignment = VAlignment.Center, MouseFilter = MouseFilterMode.Ignore };
            row.AddChild(check);
            row.AddChild(IconTile(_proto, item.Prototype, 32));
            var name = Text(ItemText(item.Name, item.Count), null, clip: true);
            name.HorizontalExpand = true;
            name.VerticalAlignment = VAlignment.Center;
            row.AddChild(name);
            var appraisal = Text(Loc.GetString("forge-auction-appraisal", ("value", Money(item.Appraisal))), Muted, "LabelSubText");
            appraisal.VerticalAlignment = VAlignment.Center;
            row.AddChild(appraisal);

            card.AddChild(row);
            button.AddChild(card);
            _palletList.AddChild(button);
        }
    }

    private void ToggleSelectAll()
    {
        if (_state == null)
            return;

        if (_selectedItems.Count > 0)
            _selectedItems.Clear();
        else
        {
            foreach (var item in _state.PalletItems.Take(_state.MaxItemsPerLot))
            {
                _selectedItems.Add(item.Entity);
            }
        }

        RebuildPalletList();
        UpdateSellForm();
    }

    private void SuggestStartPrice()
    {
        if (_state == null)
            return;

        var sum = _state.PalletItems.Where(i => _selectedItems.Contains(i.Entity)).Sum(i => (long) i.Appraisal);
        _startEdit.Text = Math.Clamp(sum, 1, _state.MaxPrice).ToString();
        UpdateSellForm();
    }

    private void UpdateDurations(List<int> durations)
    {
        if (_durations.SequenceEqual(durations))
            return;

        var previous = _durationButton.SelectedId;
        _durations = new List<int>(durations);
        _durationButton.Clear();

        foreach (var minutes in _durations)
        {
            _durationButton.AddItem(Duration(TimeSpan.FromMinutes(minutes)), minutes);
        }

        if (_durations.Contains(previous))
            _durationButton.SelectId(previous);
        else if (_durations.Count > 0)
            _durationButton.SelectId(_durations.Contains(60) ? 60 : _durations[0]);
    }

    /// <summary>
    /// Shows what the lot costs to list and what it brings, and says why it cannot be listed yet.
    /// </summary>
    private void UpdateSellForm()
    {
        if (_state == null)
            return;

        var appraisal = _state.PalletItems.Where(i => _selectedItems.Contains(i.Entity)).Sum(i => (long) i.Appraisal);
        _selectionSummary.Text = Loc.GetString("forge-auction-selection",
            ("count", _selectedItems.Count),
            ("max", _state.MaxItemsPerLot),
            ("value", Money(appraisal)));

        int.TryParse(_startEdit.Text, out var start);
        var buyout = 0;
        if (_buyoutCheck.Pressed)
            int.TryParse(_buyoutEdit.Text, out buyout);

        var feeBase = Math.Max(start, buyout);
        var fee = Math.Max((int) MathF.Ceiling(feeBase * _state.ListingFee), _state.MinListingFee);
        _feeLabel.Text = Loc.GetString("forge-auction-fee-preview", ("fee", Money(fee)));
        _netLabel.Text = buyout > 0
            ? Loc.GetString("forge-auction-net-preview-buyout",
                ("min", Money(start - (int) MathF.Round(start * _state.Commission))),
                ("max", Money(buyout - (int) MathF.Round(buyout * _state.Commission))))
            : Loc.GetString("forge-auction-net-preview",
                ("min", Money(Math.Max(0, start - (int) MathF.Round(start * _state.Commission)))));

        string? error = null;
        if (!_state.Enabled)
            error = Loc.GetString("forge-auction-disabled");
        else if (_state.SlotsUsed >= _state.SlotsTotal)
            error = Loc.GetString("forge-auction-hint-no-slots");
        else if (_selectedItems.Count == 0)
            error = Loc.GetString("forge-auction-hint-select");
        else if (_selectedItems.Count > _state.MaxItemsPerLot)
            error = Loc.GetString("forge-auction-error-too-many-items", ("max", _state.MaxItemsPerLot));
        else if (start <= 0 || start > _state.MaxPrice)
            error = Loc.GetString("forge-auction-hint-start");
        else if (_buyoutCheck.Pressed && (buyout <= start || buyout > _state.MaxPrice))
            error = Loc.GetString("forge-auction-hint-buyout");
        else if (_state.Balance < fee)
            error = Loc.GetString("forge-auction-error-fee", ("fee", Money(fee)));

        _sellError.Text = error ?? string.Empty;
        _sellError.Visible = error != null;
        _createButton.Disabled = error != null || _durationButton.SelectedId <= 0;
    }

    private void CreateLot()
    {
        if (_state == null || _selectedItems.Count == 0 || !int.TryParse(_startEdit.Text, out var start))
            return;

        var buyout = 0;
        if (_buyoutCheck.Pressed && !int.TryParse(_buyoutEdit.Text, out buyout))
            return;

        Send(new AuctionCreateLotAction
        {
            Items = _selectedItems.ToList(),
            StartPrice = start,
            BuyoutPrice = buyout,
            DurationMinutes = _durationButton.SelectedId,
            Title = _titleEdit.Text,
            Description = _descriptionEdit.Text,
        });

        _selectedItems.Clear();
        _titleEdit.Text = string.Empty;
        _descriptionEdit.Text = string.Empty;
        _startEdit.Text = string.Empty;
        _buyoutEdit.Text = string.Empty;
        _buyoutCheck.Pressed = false;
        _buyoutEdit.Editable = false;
        UpdateSellForm();
    }
}
