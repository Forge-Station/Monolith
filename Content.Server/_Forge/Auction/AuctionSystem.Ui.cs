using System.Linq;
using Content.Shared._Forge.Auction;
using Content.Shared._Forge.CCVars;
using Robust.Shared.Network;

namespace Content.Server._Forge.Auction;

public sealed partial class AuctionSystem
{
    private const int MaxHistoryShown = 10;

    private void OnUiOpened(EntityUid uid, AuctionConsoleComponent comp, BoundUIOpenedEvent args)
    {
        UpdateConsoleUi((uid, comp), args.Actor);
    }

    private void RefreshFor(AuctionContext ctx)
    {
        if (ctx.Terminal is { } terminal)
            UpdateConsoleUi(terminal, ctx.User);
        else
            UpdateAllCartridgeUis();
    }

    private void UpdateAllUis()
    {
        var query = EntityQueryEnumerator<AuctionConsoleComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (!_ui.IsUiOpen(uid, AuctionConsoleUiKey.Key))
                continue;

            foreach (var actor in _ui.GetActors(uid, AuctionConsoleUiKey.Key))
            {
                UpdateConsoleUi((uid, comp), actor);
                break; // The terminal is single-user.
            }
        }

        UpdateAllCartridgeUis();
    }

    private void UpdateConsoleUi(Entity<AuctionConsoleComponent> terminal, EntityUid viewer)
    {
        _ui.SetUiState(terminal.Owner, AuctionConsoleUiKey.Key, BuildState(viewer, terminal));
    }

    private AuctionConsoleState BuildState(EntityUid viewer, Entity<AuctionConsoleComponent>? terminal)
    {
        NetUserId? user = _player.TryGetSessionByEntity(viewer, out var session) ? session.UserId : null;
        var now = _timing.CurTime;

        _bank.TryGetBalance(viewer, out var balance);

        var state = new AuctionConsoleState
        {
            Enabled = _cfg.GetCVar(ForgeCCVars.AuctionEnabled),
            AtTerminal = terminal != null,
            Balance = balance,
            ListingFee = Math.Max(0f, _cfg.GetCVar(ForgeCCVars.AuctionListingFee)),
            MinListingFee = Math.Max(0, _cfg.GetCVar(ForgeCCVars.AuctionMinListingFee)),
            Commission = Math.Clamp(_cfg.GetCVar(ForgeCCVars.AuctionCommission), 0f, 1f),
            MinBidStep = Math.Max(0f, _cfg.GetCVar(ForgeCCVars.AuctionMinBidStep)),
            MaxPrice = _cfg.GetCVar(ForgeCCVars.AuctionMaxPrice),
            MaxItemsPerLot = _cfg.GetCVar(ForgeCCVars.AuctionMaxItemsPerLot),
            SlotsMax = Math.Max(1, _cfg.GetCVar(ForgeCCVars.AuctionMaxSlots)),
            Durations = GetDurations(),
        };

        if (user is { } id)
        {
            state.PendingBalance = _pendingBalance.GetValueOrDefault(id);
            state.SlotsUsed = CountHeldLots(id);
            state.SlotsTotal = GetSlotsTotal(id);
            state.NextSlotPrice = GetNextSlotPrice(id);
        }

        var sellerHistory = 0;
        var buyerHistory = 0;

        foreach (var lot in _lots.Values.OrderByDescending(l => l.Id))
        {
            if (lot.Status == AuctionLotStatus.Active)
                state.Lots.Add(ToState(lot, user, now));

            if (user == null)
                continue;

            // Lots still holding items always show; closed ones only as a short history.
            if (lot.Seller == user && (lot.HoldsItems || sellerHistory++ < MaxHistoryShown))
                state.MyLots.Add(ToState(lot, user, now));

            if (lot.Buyer?.User == user && (lot.AwaitingPickup || buyerHistory++ < MaxHistoryShown))
                state.Purchases.Add(ToState(lot, user, now));
        }

        if (terminal is { } console)
        {
            var listable = GetListableItems(console.Owner, console.Comp, out var palletCount);
            state.PalletCount = palletCount;

            foreach (var item in listable)
            {
                var summary = Summarize(item);
                state.PalletItems.Add(new AuctionPalletItemState(
                    GetNetEntity(item),
                    summary.Prototype,
                    summary.Name,
                    summary.Count,
                    (int) Math.Round(_pricing.GetPrice(item))));
            }
        }

        return state;
    }

    private AuctionLotState ToState(AuctionLot lot, NetUserId? viewer, TimeSpan now)
    {
        var left = lot.Status == AuctionLotStatus.Active ? lot.ExpiresAt - now : TimeSpan.Zero;
        if (left < TimeSpan.Zero)
            left = TimeSpan.Zero;

        var state = new AuctionLotState
        {
            Id = lot.Id,
            Title = lot.Title,
            Description = lot.Description,
            SellerName = lot.SellerName,
            Status = lot.Status,
            StartPrice = lot.StartPrice,
            CurrentBid = lot.CurrentBid,
            MinNextBid = GetMinNextBid(lot),
            BuyoutPrice = lot.BuyoutPrice,
            FinalPrice = lot.FinalPrice,
            BidCount = lot.Bids.Count,
            LeaderName = lot.Leader?.Name,
            BuyerName = lot.Buyer?.Name,
            TimeLeft = left,
            Duration = lot.Duration,
            AwaitingPickup = lot.AwaitingPickup,
            Items = lot.Summary,
        };

        if (viewer is { } id)
        {
            state.IsMine = lot.Seller == id;
            state.IAmLeader = lot.Leader?.User == id;
            state.IAmOutbid = !state.IAmLeader && lot.Bids.Any(b => b.User == id);
        }

        for (var i = lot.Bids.Count - 1; i >= 0 && state.RecentBids.Count < RecentBidsShown; i--)
        {
            var bid = lot.Bids[i];
            state.RecentBids.Add(new AuctionBidState(bid.Name, bid.Amount, now - bid.Time));
        }

        return state;
    }
}
