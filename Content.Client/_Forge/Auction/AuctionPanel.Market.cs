using System.Linq;
using System.Numerics;
using Content.Shared._Forge.Auction;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using static Content.Client._Forge.Auction.AuctionWidgets;

namespace Content.Client._Forge.Auction;

public sealed partial class AuctionPanel
{
    private enum SortMode
    {
        Newest,
        EndingSoon,
        PriceAscending,
        PriceDescending,
        MostBids,
    }

    private enum MarketFilter
    {
        All,
        Buyout,
        MyBids,
    }

    private SortMode _sort = SortMode.Newest;
    private MarketFilter _filter = MarketFilter.All;
    private int? _selectedLot;

    private LineEdit _search = default!;
    private BoxContainer _lotList = default!;

    // Details: built once so the bid being typed survives state updates.
    private BoxContainer _detail = default!;
    private Control _detailEmpty = default!;
    private BoxContainer _detailIconHolder = default!;
    private Label _detailTitle = default!;
    private Label _detailSeller = default!;
    private Label _detailTime = default!;
    private BoxContainer _detailTimeBar = default!;
    private BoxContainer _detailBadges = default!;
    private BoxContainer _detailItems = default!;
    private Label _detailDescription = default!;
    private Label _detailBidCaption = default!;
    private Label _detailBidValue = default!;
    private Label _detailMinBid = default!;
    private BoxContainer _bidBox = default!;
    private LineEdit _bidEdit = default!;
    private Button _bidButton = default!;
    private BoxContainer _buyoutHolder = default!;
    private Label _detailNote = default!;
    private BoxContainer _detailHistory = default!;

    private Control BuildMarketPage()
    {
        var page = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 6 };

        // Left: filters and the lot list.
        var left = new BoxContainer { Orientation = LayoutOrientation.Vertical, HorizontalExpand = true, SeparationOverride = 4 };

        var filters = Row();
        _search = new LineEdit { HorizontalExpand = true, PlaceHolder = Loc.GetString("forge-auction-search-placeholder") };
        _search.OnTextChanged += _ => RebuildLotList();
        filters.AddChild(_search);

        var sort = new OptionButton { MinWidth = 170 };
        foreach (var mode in new[] { SortMode.Newest, SortMode.EndingSoon, SortMode.PriceAscending, SortMode.PriceDescending, SortMode.MostBids })
        {
            sort.AddItem(Loc.GetString($"forge-auction-sort-{mode.ToString().ToLowerInvariant()}"), (int) mode);
        }

        sort.OnItemSelected += args =>
        {
            sort.SelectId(args.Id);
            _sort = (SortMode) args.Id;
            RebuildLotList();
        };
        filters.AddChild(sort);
        left.AddChild(filters);

        var chips = Row(0);
        var chipGroup = new ButtonGroup(false);
        foreach (var filter in new[] { MarketFilter.All, MarketFilter.Buyout, MarketFilter.MyBids })
        {
            var chip = new Button
            {
                Text = Loc.GetString($"forge-auction-filter-{filter.ToString().ToLowerInvariant()}"),
                ToggleMode = true,
                Group = chipGroup,
                Pressed = filter == _filter,
                StyleClasses = { filter == MarketFilter.All ? "OpenRight" : filter == MarketFilter.MyBids ? "OpenLeft" : "OpenBoth" },
            };
            var captured = filter;
            chip.OnPressed += _ =>
            {
                _filter = captured;
                RebuildLotList();
            };
            chips.AddChild(chip);
        }

        left.AddChild(chips);

        var listPanel = Panel(PageColor, padding: 4f);
        listPanel.VerticalExpand = true;
        _lotList = Column();
        listPanel.AddChild(Scroll(_lotList));
        left.AddChild(listPanel);
        page.AddChild(left);

        // Right: the selected lot.
        var right = Panel(PanelColor, padding: 10f);
        right.MinWidth = 330;
        right.MaxWidth = 330;

        var host = new Control { VerticalExpand = true };
        _detailEmpty = Empty(Loc.GetString("forge-auction-select-lot"));
        host.AddChild(_detailEmpty);

        _detail = Column(6);
        _detail.VerticalExpand = true;

        var top = Row(10);
        _detailIconHolder = new BoxContainer();
        top.AddChild(_detailIconHolder);
        var titleBox = Column(2);
        _detailTitle = Text(string.Empty, null, "LabelHeading", clip: true);
        _detailSeller = Text(string.Empty, Muted, "LabelSubText", clip: true);
        _detailBadges = Row(0);
        titleBox.AddChild(_detailTitle);
        titleBox.AddChild(_detailSeller);
        titleBox.AddChild(_detailBadges);
        top.AddChild(titleBox);
        _detail.AddChild(top);

        _detailTime = Text(string.Empty, null, "LabelSubText");
        _detailTimeBar = new BoxContainer();
        _detail.AddChild(_detailTime);
        _detail.AddChild(_detailTimeBar);

        var priceCard = Panel(CardColor, padding: 8f);
        var priceBox = Column(2);
        _detailBidCaption = Text(string.Empty, Muted, "LabelSubText");
        _detailBidValue = Text(string.Empty, Gold, "LabelHeadingBigger");
        _detailMinBid = Text(string.Empty, Muted, "LabelSubText");
        priceBox.AddChild(_detailBidCaption);
        priceBox.AddChild(_detailBidValue);
        priceBox.AddChild(_detailMinBid);
        priceCard.AddChild(priceBox);
        _detail.AddChild(priceCard);

        _bidBox = Column(4);
        var bidRow = Row(4);
        _bidEdit = new LineEdit { HorizontalExpand = true };
        _bidEdit.IsValid = text => text.Length <= 9 && text.All(char.IsDigit);
        _bidEdit.OnTextChanged += _ => UpdateBidButton();
        bidRow.AddChild(_bidEdit);

        var minButton = new Button { Text = Loc.GetString("forge-auction-bid-min"), StyleClasses = { "OpenRight" } };
        minButton.OnPressed += _ => SetBidFromLot(0f);
        var plusButton = new Button { Text = "+10%", StyleClasses = { "OpenLeft" } };
        plusButton.OnPressed += _ => SetBidFromLot(0.10f);
        bidRow.AddChild(minButton);
        bidRow.AddChild(plusButton);
        _bidBox.AddChild(bidRow);

        _bidButton = new Button { Text = Loc.GetString("forge-auction-bid") };
        _bidButton.OnPressed += _ => PlaceBid();
        _bidBox.AddChild(_bidButton);
        _detail.AddChild(_bidBox);

        _buyoutHolder = Column();
        _detail.AddChild(_buyoutHolder);

        _detailNote = Text(string.Empty, Muted, "LabelSubText");
        _detail.AddChild(_detailNote);

        var lower = Column(4);
        lower.AddChild(Text(Loc.GetString("forge-auction-detail-items"), Muted, "LabelSubText"));
        _detailItems = Column(2);
        lower.AddChild(_detailItems);
        _detailDescription = Text(string.Empty, null);
        lower.AddChild(_detailDescription);
        lower.AddChild(Text(Loc.GetString("forge-auction-detail-history"), Muted, "LabelSubText"));
        _detailHistory = Column(1);
        lower.AddChild(_detailHistory);
        _detail.AddChild(Scroll(lower));

        host.AddChild(_detail);
        right.AddChild(host);
        page.AddChild(right);

        return page;
    }

    private void UpdateMarket()
    {
        if (_state != null && _selectedLot is { } id && _state.Lots.All(l => l.Id != id))
            _selectedLot = null;

        RebuildLotList();
        UpdateDetail(resetBid: false);
    }

    private IEnumerable<AuctionLotState> FilteredLots()
    {
        if (_state == null)
            return Array.Empty<AuctionLotState>();

        IEnumerable<AuctionLotState> lots = _state.Lots;

        lots = _filter switch
        {
            MarketFilter.Buyout => lots.Where(l => l.BuyoutPrice > 0),
            MarketFilter.MyBids => lots.Where(l => l.IAmLeader || l.IAmOutbid),
            _ => lots,
        };

        var search = _search.Text.Trim();
        if (search.Length > 0)
        {
            lots = lots.Where(l =>
                l.Title.Contains(search, StringComparison.CurrentCultureIgnoreCase)
                || l.Description.Contains(search, StringComparison.CurrentCultureIgnoreCase)
                || l.SellerName.Contains(search, StringComparison.CurrentCultureIgnoreCase)
                || l.Items.Any(i => i.Name.Contains(search, StringComparison.CurrentCultureIgnoreCase)));
        }

        return _sort switch
        {
            SortMode.EndingSoon => lots.OrderBy(l => l.TimeLeft),
            SortMode.PriceAscending => lots.OrderBy(ShownPrice),
            SortMode.PriceDescending => lots.OrderByDescending(ShownPrice),
            SortMode.MostBids => lots.OrderByDescending(l => l.BidCount),
            _ => lots.OrderByDescending(l => l.Id),
        };
    }

    private static int ShownPrice(AuctionLotState lot) => lot.CurrentBid > 0 ? lot.CurrentBid : lot.StartPrice;

    private void RebuildLotList()
    {
        _lotList.RemoveAllChildren();

        var any = false;
        foreach (var lot in FilteredLots())
        {
            _lotList.AddChild(BuildLotCard(lot));
            any = true;
        }

        if (!any)
            _lotList.AddChild(Empty(Loc.GetString(_state?.Lots.Count > 0 ? "forge-auction-market-no-match" : "forge-auction-market-empty")));
    }

    private Control BuildLotCard(AuctionLotState lot)
    {
        var selected = lot.Id == _selectedLot;
        var button = new ContainerButton { HorizontalExpand = true };
        button.OnPressed += _ =>
        {
            _selectedLot = lot.Id;
            RebuildLotList();
            UpdateDetail(resetBid: true);
        };

        var card = new PanelContainer
        {
            PanelOverride = Box(CardColor, selected ? Gold : CardHoverBorder, selected ? 2f : 1f, 6f),
        };

        var row = Row(10);
        row.AddChild(IconTile(_proto, lot.Items.FirstOrDefault()?.Prototype, 40));

        var info = Column(1);
        info.AddChild(Text(lot.Title, null, clip: true));
        info.AddChild(Text(string.Join(", ", lot.Items.Select(i => ItemText(i.Name, i.Count))), Muted, "LabelSubText", clip: true));
        var badges = Row(0);
        AddLotBadges(badges, lot);
        info.AddChild(badges);
        row.AddChild(info);

        var price = new BoxContainer { Orientation = LayoutOrientation.Vertical, MinWidth = 150 };
        var priceCaption = Text(Loc.GetString(lot.CurrentBid > 0 ? "forge-auction-current-bid" : "forge-auction-start-price"), Muted, "LabelSubText");
        priceCaption.HorizontalAlignment = HAlignment.Right;
        var priceValue = Text(Money(ShownPrice(lot)), Gold, "LabelHeading");
        priceValue.HorizontalAlignment = HAlignment.Right;
        price.AddChild(priceCaption);
        price.AddChild(priceValue);

        if (lot.BuyoutPrice > 0)
        {
            var buyout = Text(Loc.GetString("forge-auction-buyout-short", ("price", Money(lot.BuyoutPrice))), Muted, "LabelSubText");
            buyout.HorizontalAlignment = HAlignment.Right;
            price.AddChild(buyout);
        }

        var time = Text(Duration(lot.TimeLeft), TimeColor(lot.TimeLeft, lot.Duration), "LabelSubText");
        time.HorizontalAlignment = HAlignment.Right;
        price.AddChild(time);
        price.AddChild(TimeBar(lot.TimeLeft, lot.Duration, 3f));
        row.AddChild(price);

        card.AddChild(row);
        button.AddChild(card);
        return button;
    }

    private static void AddLotBadges(BoxContainer badges, AuctionLotState lot)
    {
        if (lot.IsMine)
            badges.AddChild(Badge(Loc.GetString("forge-auction-badge-mine"), Muted));
        if (lot.IAmLeader)
            badges.AddChild(Badge(Loc.GetString("forge-auction-badge-leading"), Blue));
        else if (lot.IAmOutbid)
            badges.AddChild(Badge(Loc.GetString("forge-auction-badge-outbid"), Red));
        if (lot.BuyoutPrice > 0)
            badges.AddChild(Badge(Loc.GetString("forge-auction-badge-buyout"), Gold));
        if (lot.BidCount > 0)
            badges.AddChild(Badge(Loc.GetString("forge-auction-badge-bids", ("count", lot.BidCount)), Green));
        if (lot.Items.Count > 1)
            badges.AddChild(Badge(Loc.GetString("forge-auction-badge-items", ("count", lot.Items.Count)), Muted));
    }

    private AuctionLotState? SelectedLot()
    {
        return _state?.Lots.FirstOrDefault(l => l.Id == _selectedLot);
    }

    private void UpdateDetail(bool resetBid)
    {
        var lot = SelectedLot();
        _detailEmpty.Visible = lot == null;
        _detail.Visible = lot != null;
        if (lot == null || _state == null)
            return;

        _detailIconHolder.RemoveAllChildren();
        _detailIconHolder.AddChild(IconTile(_proto, lot.Items.FirstOrDefault()?.Prototype, 64));

        _detailTitle.Text = $"#{lot.Id} {lot.Title}";
        _detailSeller.Text = Loc.GetString("forge-auction-seller", ("seller", lot.SellerName));
        _detailBadges.RemoveAllChildren();
        AddLotBadges(_detailBadges, lot);

        _detailTime.Text = Loc.GetString("forge-auction-time-left", ("time", Duration(lot.TimeLeft)));
        _detailTime.FontColorOverride = TimeColor(lot.TimeLeft, lot.Duration);
        _detailTimeBar.RemoveAllChildren();
        _detailTimeBar.AddChild(TimeBar(lot.TimeLeft, lot.Duration, 5f));

        if (lot.CurrentBid > 0)
        {
            _detailBidCaption.Text = Loc.GetString("forge-auction-current-bid-by", ("bidder", lot.LeaderName ?? "?"));
            _detailBidValue.Text = Money(lot.CurrentBid);
        }
        else
        {
            _detailBidCaption.Text = Loc.GetString("forge-auction-no-bids-yet");
            _detailBidValue.Text = Money(lot.StartPrice);
        }

        _detailMinBid.Text = Loc.GetString("forge-auction-min-bid", ("amount", Money(lot.MinNextBid)));

        // Bidding.
        var canBid = !lot.IsMine && !lot.IAmLeader && _state.Enabled
                     && (lot.BuyoutPrice <= 0 || lot.MinNextBid < lot.BuyoutPrice);
        _bidBox.Visible = canBid;
        if (resetBid || (_bidEdit.Text.Length == 0 && canBid))
            _bidEdit.Text = lot.MinNextBid.ToString();
        UpdateBidButton();

        // Buyout.
        _buyoutHolder.RemoveAllChildren();
        if (lot.BuyoutPrice > 0 && !lot.IsMine && _state.Enabled)
        {
            var toPay = lot.IAmLeader ? lot.BuyoutPrice - lot.CurrentBid : lot.BuyoutPrice;
            var buyout = ConfirmButton(
                $"buyout:{lot.Id}",
                Loc.GetString("forge-auction-buyout", ("price", Money(lot.BuyoutPrice))),
                Loc.GetString("forge-auction-buyout-confirm", ("price", Money(toPay))),
                () => Send(new AuctionBuyoutAction(lot.Id, lot.BuyoutPrice)),
                () => UpdateDetail(resetBid: false));
            buyout.Disabled = _state.Balance < toPay;
            buyout.StyleClasses.Add("ButtonColorGreen");
            _buyoutHolder.AddChild(buyout);
        }

        _detailNote.Text = lot.IsMine
            ? Loc.GetString("forge-auction-note-mine")
            : lot.IAmLeader
                ? Loc.GetString("forge-auction-note-leading")
                : _state.AtTerminal
                    ? Loc.GetString("forge-auction-note-terminal")
                    : Loc.GetString("forge-auction-note-pda");

        _detailItems.RemoveAllChildren();
        foreach (var item in lot.Items)
        {
            var row = Row(6);
            row.AddChild(Icon(_proto, item.Prototype, 24));
            row.AddChild(Text(ItemText(item.Name, item.Count), null, clip: true));
            _detailItems.AddChild(row);
        }

        _detailDescription.Text = lot.Description;
        _detailDescription.Visible = lot.Description.Length > 0;

        _detailHistory.RemoveAllChildren();
        if (lot.RecentBids.Count == 0)
            _detailHistory.AddChild(Text(Loc.GetString("forge-auction-history-empty"), Muted, "LabelSubText"));

        foreach (var bid in lot.RecentBids)
        {
            var row = Row(6);
            var name = Text(bid.Bidder, null, clip: true);
            name.HorizontalExpand = true;
            row.AddChild(name);
            row.AddChild(Text(Money(bid.Amount), Gold));
            row.AddChild(Text(Loc.GetString("forge-auction-ago", ("time", Duration(bid.Ago))), Muted, "LabelSubText"));
            _detailHistory.AddChild(row);
        }
    }

    private void SetBidFromLot(float raise)
    {
        if (SelectedLot() is not { } lot)
            return;

        var amount = lot.MinNextBid;
        if (raise > 0)
            amount = Math.Max(amount, (int) MathF.Ceiling(Math.Max(lot.CurrentBid, lot.StartPrice) * (1f + raise)));

        if (lot.BuyoutPrice > 0)
            amount = Math.Min(amount, lot.BuyoutPrice - 1);

        _bidEdit.Text = amount.ToString();
        UpdateBidButton();
    }

    private void UpdateBidButton()
    {
        if (_state == null || SelectedLot() is not { } lot)
            return;

        int.TryParse(_bidEdit.Text, out var amount);
        _bidButton.Text = Loc.GetString("forge-auction-bid-amount", ("amount", Money(amount)));
        _bidButton.Disabled = amount < lot.MinNextBid
                              || (lot.BuyoutPrice > 0 && amount >= lot.BuyoutPrice)
                              || amount > _state.Balance;
    }

    private void PlaceBid()
    {
        if (SelectedLot() is not { } lot || !int.TryParse(_bidEdit.Text, out var amount))
            return;

        Send(new AuctionBidAction(lot.Id, amount));
        _bidEdit.Text = string.Empty;
    }
}
