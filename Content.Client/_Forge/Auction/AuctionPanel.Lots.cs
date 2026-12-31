using System.Linq;
using Content.Shared._Forge.Auction;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using static Content.Client._Forge.Auction.AuctionWidgets;

namespace Content.Client._Forge.Auction;

public sealed partial class AuctionPanel
{
    private BoxContainer _myLotsList = default!;
    private BoxContainer _purchasesList = default!;

    private Control BuildMyLotsPage()
    {
        var panel = Panel(PageColor, padding: 4f);
        _myLotsList = Column();
        panel.AddChild(Scroll(_myLotsList));
        return panel;
    }

    private Control BuildPurchasesPage()
    {
        var panel = Panel(PageColor, padding: 4f);
        _purchasesList = Column();
        panel.AddChild(Scroll(_purchasesList));
        return panel;
    }

    private void UpdateMyLots()
    {
        _myLotsList.RemoveAllChildren();
        if (_state == null)
            return;

        if (_state.MyLots.Count == 0)
        {
            _myLotsList.AddChild(Empty(Loc.GetString("forge-auction-my-lots-empty")));
            return;
        }

        foreach (var lot in _state.MyLots)
        {
            _myLotsList.AddChild(BuildOwnedRow(lot, MyLotStatus(lot), MyLotActions(lot)));
        }
    }

    private void UpdatePurchases()
    {
        _purchasesList.RemoveAllChildren();
        if (_state == null)
            return;

        if (_state.Purchases.Count == 0)
        {
            _purchasesList.AddChild(Empty(Loc.GetString("forge-auction-purchases-empty")));
            return;
        }

        foreach (var lot in _state.Purchases.OrderByDescending(l => l.AwaitingPickup))
        {
            var status = lot.AwaitingPickup
                ? (Loc.GetString("forge-auction-status-awaiting"), Orange)
                : (Loc.GetString("forge-auction-status-picked-up"), Muted);

            var actions = Column();
            if (lot.AwaitingPickup)
            {
                if (_state.AtTerminal)
                {
                    var pickup = new Button { Text = Loc.GetString("forge-auction-pickup"), StyleClasses = { "ButtonColorGreen" } };
                    pickup.OnPressed += _ => Send(new AuctionPickupAction(lot.Id));
                    actions.AddChild(pickup);
                }
                else
                {
                    actions.AddChild(Text(Loc.GetString("forge-auction-pickup-at-terminal"), Muted, "LabelSubText"));
                }
            }

            var price = Loc.GetString("forge-auction-paid", ("price", Money(lot.FinalPrice)), ("seller", lot.SellerName));
            _purchasesList.AddChild(BuildOwnedRow(lot, status, actions, price));
        }
    }

    private static (string Text, Color Color) MyLotStatus(AuctionLotState lot)
    {
        return lot.Status switch
        {
            AuctionLotStatus.Active => (Loc.GetString("forge-auction-status-active"), Green),
            AuctionLotStatus.Sold => (Loc.GetString("forge-auction-status-sold"), Gold),
            AuctionLotStatus.Expired => (Loc.GetString("forge-auction-status-expired"), Orange),
            AuctionLotStatus.Cancelled => (Loc.GetString("forge-auction-status-cancelled"), Orange),
            _ => (Loc.GetString("forge-auction-status-returned"), Muted),
        };
    }

    private Control MyLotActions(AuctionLotState lot)
    {
        var box = Column();
        if (_state == null)
            return box;

        switch (lot.Status)
        {
            case AuctionLotStatus.Active when lot.BidCount > 0:
            {
                var sell = ConfirmButton(
                    $"sell:{lot.Id}",
                    Loc.GetString("forge-auction-sell-now", ("amount", Money(lot.CurrentBid))),
                    Loc.GetString("forge-auction-sell-now-confirm", ("amount", Money(lot.CurrentBid))),
                    () => Send(new AuctionSellNowAction(lot.Id, lot.CurrentBid)),
                    UpdateMyLots);
                sell.StyleClasses.Add("ButtonColorGreen");
                box.AddChild(sell);
                break;
            }
            case AuctionLotStatus.Active:
            {
                var withdraw = ConfirmButton(
                    $"withdraw:{lot.Id}",
                    Loc.GetString("forge-auction-withdraw"),
                    Loc.GetString("forge-auction-withdraw-confirm"),
                    () => Send(new AuctionWithdrawAction(lot.Id)),
                    UpdateMyLots);
                box.AddChild(withdraw);
                break;
            }
            case AuctionLotStatus.Expired:
            case AuctionLotStatus.Cancelled:
                if (_state.AtTerminal)
                {
                    var takeBack = new Button { Text = Loc.GetString("forge-auction-take-back") };
                    takeBack.OnPressed += _ => Send(new AuctionWithdrawAction(lot.Id));
                    box.AddChild(takeBack);
                }
                else
                {
                    box.AddChild(Text(Loc.GetString("forge-auction-pickup-at-terminal"), Muted, "LabelSubText"));
                }

                break;
        }

        return box;
    }

    /// <summary>
    /// A row of the "My lots" and "Purchases" pages: lot, prices, status, actions.
    /// </summary>
    private Control BuildOwnedRow(AuctionLotState lot, (string Text, Color Color) status, Control actions, string? priceLine = null)
    {
        var card = Panel(CardColor, CardHoverBorder, 6f);
        var row = Row(10);

        row.AddChild(IconTile(_proto, lot.Items.FirstOrDefault()?.Prototype, 40));

        var info = Column(1);
        info.AddChild(Text($"#{lot.Id} {lot.Title}", null, clip: true));
        info.AddChild(Text(string.Join(", ", lot.Items.Select(i => ItemText(i.Name, i.Count))), Muted, "LabelSubText", clip: true));
        info.AddChild(Text(priceLine ?? OwnLotLine(lot), Muted, "LabelSubText", clip: true));
        if (lot.Status == AuctionLotStatus.Active)
            info.AddChild(TimeBar(lot.TimeLeft, lot.Duration, 3f));
        row.AddChild(info);

        var right = new BoxContainer { Orientation = LayoutOrientation.Vertical, MinWidth = 200, SeparationOverride = 3 };
        var value = Text(Money(lot.Status == AuctionLotStatus.Sold ? lot.FinalPrice : lot.CurrentBid > 0 ? lot.CurrentBid : lot.StartPrice), Gold, "LabelHeading");
        value.HorizontalAlignment = HAlignment.Right;
        right.AddChild(value);

        var statusBadge = Badge(status.Text, status.Color);
        statusBadge.HorizontalAlignment = HAlignment.Right;
        right.AddChild(statusBadge);

        actions.HorizontalAlignment = HAlignment.Right;
        right.AddChild(actions);
        row.AddChild(right);

        card.AddChild(row);
        return card;
    }

    private static string OwnLotLine(AuctionLotState lot)
    {
        return lot.Status switch
        {
            AuctionLotStatus.Active when lot.BidCount > 0 => Loc.GetString("forge-auction-line-bids",
                ("count", lot.BidCount), ("leader", lot.LeaderName ?? "?"), ("time", Duration(lot.TimeLeft))),
            AuctionLotStatus.Active => Loc.GetString("forge-auction-line-no-bids",
                ("start", Money(lot.StartPrice)), ("time", Duration(lot.TimeLeft))),
            AuctionLotStatus.Sold => Loc.GetString("forge-auction-line-sold",
                ("buyer", lot.BuyerName ?? "?"), ("price", Money(lot.FinalPrice))),
            AuctionLotStatus.Expired => Loc.GetString("forge-auction-line-expired"),
            AuctionLotStatus.Cancelled => Loc.GetString("forge-auction-line-cancelled"),
            _ => Loc.GetString("forge-auction-line-returned"),
        };
    }
}
