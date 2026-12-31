using System.Linq;
using Content.Server.Power.EntitySystems;
using Content.Shared._Forge.Auction;
using Content.Shared._Forge.CCVars;
using Content.Shared.Database;
using Robust.Shared.Containers;
using Robust.Shared.Map;
using Robust.Shared.Player;

namespace Content.Server._Forge.Auction;

public sealed partial class AuctionSystem
{
    /// <summary>
    /// Who acts and from where. <see cref="Terminal"/> is null on a PDA: no pallets, so no listing and no pickup.
    /// </summary>
    private readonly record struct AuctionContext(
        EntityUid User,
        ICommonSession Session,
        Entity<AuctionConsoleComponent>? Terminal)
    {
        public AuctionParty Party(string name) => new(Session.UserId, name, User);
    }

    private void OnConsoleAction(EntityUid uid, AuctionConsoleComponent comp, AuctionActionMessage args)
    {
        if (!_player.TryGetSessionByEntity(args.Actor, out var session))
            return;

        if (!this.IsPowered(uid, EntityManager))
        {
            _audio.PlayPvs(comp.DenySound, uid);
            return;
        }

        HandleAction(new AuctionContext(args.Actor, session, (uid, comp)), args.Action);
    }

    private void HandleAction(AuctionContext ctx, AuctionAction action)
    {
        var enabled = _cfg.GetCVar(ForgeCCVars.AuctionEnabled);

        switch (action)
        {
            case AuctionRefreshAction:
                RefreshFor(ctx);
                return;

            // Getting own things and money back works even with the auction closed.
            case AuctionWithdrawAction withdraw:
                Withdraw(ctx, withdraw);
                break;
            case AuctionPickupAction pickup:
                Pickup(ctx, pickup);
                break;
            case AuctionClaimBalanceAction:
                ClaimBalance(ctx);
                break;

            case not null when !enabled:
                Deny(ctx, "forge-auction-error-disabled");
                return;

            case AuctionCreateLotAction create:
                CreateLot(ctx, create);
                break;
            case AuctionBidAction bid:
                PlaceBid(ctx, bid);
                break;
            case AuctionBuyoutAction buyout:
                Buyout(ctx, buyout);
                break;
            case AuctionSellNowAction sellNow:
                SellNow(ctx, sellNow);
                break;
            case AuctionBuySlotAction buySlot:
                BuySlot(ctx, buySlot);
                break;
        }

        UpdateAllUis();
    }

    private void CreateLot(AuctionContext ctx, AuctionCreateLotAction args)
    {
        if (ctx.Terminal is not { } terminal)
        {
            Deny(ctx, "forge-auction-error-need-terminal");
            return;
        }

        var maxPrice = _cfg.GetCVar(ForgeCCVars.AuctionMaxPrice);
        if (args.StartPrice <= 0 || args.StartPrice > maxPrice)
        {
            Deny(ctx, "forge-auction-error-price", ("max", maxPrice));
            return;
        }

        if (args.BuyoutPrice != 0 && (args.BuyoutPrice <= args.StartPrice || args.BuyoutPrice > maxPrice))
        {
            Deny(ctx, "forge-auction-error-buyout", ("max", maxPrice));
            return;
        }

        if (!GetDurations().Contains(args.DurationMinutes))
        {
            Deny(ctx, "forge-auction-error-duration");
            return;
        }

        var maxItems = _cfg.GetCVar(ForgeCCVars.AuctionMaxItemsPerLot);
        var wanted = args.Items.Distinct().ToList();
        if (wanted.Count == 0)
        {
            Deny(ctx, "forge-auction-error-no-items");
            return;
        }

        if (wanted.Count > maxItems)
        {
            Deny(ctx, "forge-auction-error-too-many-items", ("max", maxItems));
            return;
        }

        var user = ctx.Session.UserId;
        var slots = GetSlotsTotal(user);
        if (CountHeldLots(user) >= slots)
        {
            Deny(ctx, "forge-auction-error-no-slots", ("max", slots));
            return;
        }

        // Only what is on this terminal's pallets right now may be listed.
        var listable = GetListableItems(terminal.Owner, terminal.Comp, out _).ToHashSet();
        var items = new List<EntityUid>(wanted.Count);
        foreach (var net in wanted)
        {
            if (!TryGetEntity(net, out var ent) || !listable.Contains(ent.Value))
            {
                Deny(ctx, "forge-auction-error-item-gone");
                return;
            }

            items.Add(ent.Value);
        }

        // The fee follows the buyout when there is one: it is what the seller hopes to get.
        var fee = GetListingFee(Math.Max(args.StartPrice, args.BuyoutPrice));
        if (fee > 0 && (!_bank.TryGetBalance(ctx.User, out var balance) || balance < fee))
        {
            Deny(ctx, "forge-auction-error-fee", ("fee", fee));
            return;
        }

        var duration = TimeSpan.FromMinutes(args.DurationMinutes);
        var lot = new AuctionLot
        {
            Id = _nextLotId++,
            Seller = user,
            SellerName = MetaData(ctx.User).EntityName,
            SellerEntity = ctx.User,
            StartPrice = args.StartPrice,
            BuyoutPrice = args.BuyoutPrice,
            Status = AuctionLotStatus.Active,
            Duration = duration,
            ExpiresAt = _timing.CurTime + duration,
            Description = Clip(args.Description, MaxDescriptionLength),
        };

        foreach (var item in items)
        {
            lot.Summary.Add(Summarize(item));
        }

        var title = Clip(args.Title, MaxTitleLength);
        if (string.IsNullOrEmpty(title))
        {
            title = lot.Summary[0].Name;
            if (lot.Summary.Count > 1)
                title = Loc.GetString("forge-auction-default-title", ("name", title), ("more", lot.Summary.Count - 1));
        }

        lot.Title = Clip(title, MaxTitleLength);

        if (!TryStoreItems(lot, items))
        {
            Deny(ctx, "forge-auction-error-store");
            return;
        }

        if (fee > 0 && !_bank.TryBankWithdraw(ctx.User, fee))
        {
            // The money went away between the check and now: give the items back.
            ReturnToPallet(terminal, lot);
            Deny(ctx, "forge-auction-error-fee", ("fee", fee));
            return;
        }

        _lots[lot.Id] = lot;

        Confirm(ctx, "forge-auction-listed", ("title", lot.Title), ("fee", fee));
        _adminLog.Add(LogType.Action, LogImpact.Medium,
            $"{ToPrettyString(ctx.User)} listed auction lot #{lot.Id} '{lot.Title}' ({string.Join(", ", lot.Summary.Select(s => $"{s.Prototype} x{s.Count}"))}) from {lot.StartPrice}, buyout {lot.BuyoutPrice}, at {ToPrettyString(terminal)}, fee {fee}");
    }

    private void PlaceBid(AuctionContext ctx, AuctionBidAction args)
    {
        if (!TryGetOpenLot(ctx, args.LotId, out var lot))
            return;

        var user = ctx.Session.UserId;
        if (lot.Seller == user)
        {
            Deny(ctx, "forge-auction-error-own-lot");
            return;
        }

        if (lot.Leader?.User == user)
        {
            Deny(ctx, "forge-auction-error-already-leading");
            return;
        }

        var min = GetMinNextBid(lot);
        if (args.Amount < min)
        {
            Deny(ctx, "forge-auction-error-bid-low", ("min", min));
            return;
        }

        if (lot.BuyoutPrice > 0 && args.Amount >= lot.BuyoutPrice)
        {
            Deny(ctx, "forge-auction-error-bid-over-buyout", ("buyout", lot.BuyoutPrice));
            return;
        }

        if (args.Amount > _cfg.GetCVar(ForgeCCVars.AuctionMaxPrice))
        {
            Deny(ctx, "forge-auction-error-price", ("max", _cfg.GetCVar(ForgeCCVars.AuctionMaxPrice)));
            return;
        }

        if (!_bank.TryGetBalance(ctx.User, out var balance) || balance < args.Amount || !_bank.TryBankWithdraw(ctx.User, args.Amount))
        {
            Deny(ctx, "forge-auction-error-funds", ("price", args.Amount));
            return;
        }

        RefundLeader(lot, "forge-auction-notify-outbid");

        var name = MetaData(ctx.User).EntityName;
        lot.Leader = ctx.Party(name);
        lot.CurrentBid = args.Amount;
        lot.Bids.Add(new AuctionBid(user, name, args.Amount, _timing.CurTime));

        // A late bid gives the others time to answer.
        var antiSnipe = TimeSpan.FromSeconds(Math.Max(0, _cfg.GetCVar(ForgeCCVars.AuctionAntiSnipeSeconds)));
        var extended = false;
        if (antiSnipe > TimeSpan.Zero && lot.ExpiresAt - _timing.CurTime < antiSnipe)
        {
            lot.ExpiresAt = _timing.CurTime + antiSnipe;
            extended = true;
        }

        Confirm(ctx, extended ? "forge-auction-bid-placed-extended" : "forge-auction-bid-placed",
            ("title", lot.Title), ("amount", args.Amount));
        Notify(lot.Seller, Loc.GetString("forge-auction-notify-new-bid", ("title", lot.Title), ("amount", args.Amount)));
        _adminLog.Add(LogType.Action, LogImpact.Low,
            $"{ToPrettyString(ctx.User)} bid {args.Amount} spesos on auction lot #{lot.Id} '{lot.Title}' of {lot.SellerName}");
    }

    private void Buyout(AuctionContext ctx, AuctionBuyoutAction args)
    {
        if (!TryGetOpenLot(ctx, args.LotId, out var lot))
            return;

        if (lot.BuyoutPrice <= 0 || lot.BuyoutPrice != args.ExpectedPrice)
        {
            Deny(ctx, "forge-auction-error-lot-gone");
            return;
        }

        if (lot.Seller == ctx.Session.UserId)
        {
            Deny(ctx, "forge-auction-error-own-lot");
            return;
        }

        var price = lot.BuyoutPrice;

        // The current leader buying out pays only the difference: their bid is already held.
        var isLeader = lot.Leader?.User == ctx.Session.UserId;
        var toPay = isLeader ? price - lot.CurrentBid : price;

        if (toPay > 0 && (!_bank.TryGetBalance(ctx.User, out var balance) || balance < toPay || !_bank.TryBankWithdraw(ctx.User, toPay)))
        {
            Deny(ctx, "forge-auction-error-funds", ("price", toPay));
            return;
        }

        if (!isLeader)
            RefundLeader(lot, "forge-auction-notify-bought-out");

        var buyer = ctx.Party(MetaData(ctx.User).EntityName);
        var delivered = TryDeliverNow(ctx, lot);
        Settle(lot, buyer, price, notifyBuyer: false);
        if (delivered)
            lot.AwaitingPickup = false;

        Confirm(ctx, delivered ? "forge-auction-bought" : "forge-auction-bought-pickup",
            ("title", lot.Title), ("price", price));
        _adminLog.Add(LogType.Action, LogImpact.Medium,
            $"{ToPrettyString(ctx.User)} bought out auction lot #{lot.Id} '{lot.Title}' of {lot.SellerName} for {price} spesos");
    }

    private void SellNow(AuctionContext ctx, AuctionSellNowAction args)
    {
        if (!_lots.TryGetValue(args.LotId, out var lot)
            || lot.Seller != ctx.Session.UserId
            || lot.Status != AuctionLotStatus.Active)
        {
            Deny(ctx, "forge-auction-error-lot-gone");
            return;
        }

        if (lot.Leader is not { } leader || lot.CurrentBid <= 0)
        {
            Deny(ctx, "forge-auction-error-no-bids");
            return;
        }

        if (lot.CurrentBid != args.ExpectedBid)
        {
            // A new bid came in while the seller was deciding: let them see it first.
            Deny(ctx, "forge-auction-error-bid-changed", ("amount", lot.CurrentBid));
            return;
        }

        Settle(lot, leader, lot.CurrentBid);
        Confirm(ctx, "forge-auction-sold-now", ("title", lot.Title), ("amount", lot.FinalPrice), ("buyer", leader.Name));
        _adminLog.Add(LogType.Action, LogImpact.Medium,
            $"{ToPrettyString(ctx.User)} sold auction lot #{lot.Id} '{lot.Title}' early to {leader.Name} for {lot.FinalPrice} spesos");
    }

    private void Withdraw(AuctionContext ctx, AuctionWithdrawAction args)
    {
        if (!_lots.TryGetValue(args.LotId, out var lot) || lot.Seller != ctx.Session.UserId || !lot.HoldsItems)
        {
            Deny(ctx, "forge-auction-error-lot-gone");
            return;
        }

        if (lot.Status == AuctionLotStatus.Active)
        {
            if (lot.Leader != null)
            {
                Deny(ctx, "forge-auction-error-has-bids");
                return;
            }

            lot.Status = AuctionLotStatus.Cancelled;
            _adminLog.Add(LogType.Action, LogImpact.Low,
                $"{ToPrettyString(ctx.User)} took auction lot #{lot.Id} '{lot.Title}' off sale");
        }

        if (ctx.Terminal is not { } terminal)
        {
            Confirm(ctx, "forge-auction-cancelled-go-terminal", ("title", lot.Title));
            return;
        }

        if (!TryGetFreePallet(terminal.Owner, terminal.Comp, out var coordinates))
        {
            Deny(ctx, "forge-auction-cancelled-no-pallet");
            return;
        }

        DeliverLot(lot, coordinates);
        lot.Status = AuctionLotStatus.Returned;
        Confirm(ctx, "forge-auction-returned", ("title", lot.Title));
        _adminLog.Add(LogType.Action, LogImpact.Low,
            $"{ToPrettyString(ctx.User)} took back auction lot #{lot.Id} '{lot.Title}' at {ToPrettyString(terminal)}");
    }

    private void Pickup(AuctionContext ctx, AuctionPickupAction args)
    {
        if (!_lots.TryGetValue(args.LotId, out var lot)
            || lot.Status != AuctionLotStatus.Sold
            || !lot.AwaitingPickup
            || lot.Buyer?.User != ctx.Session.UserId)
        {
            Deny(ctx, "forge-auction-error-lot-gone");
            return;
        }

        if (ctx.Terminal == null)
        {
            Deny(ctx, "forge-auction-error-need-terminal");
            return;
        }

        if (!TryDeliverNow(ctx, lot))
        {
            Deny(ctx, "forge-auction-error-no-pallet");
            return;
        }

        lot.AwaitingPickup = false;
        Confirm(ctx, "forge-auction-picked-up", ("title", lot.Title));
        _adminLog.Add(LogType.Action, LogImpact.Low,
            $"{ToPrettyString(ctx.User)} picked up auction lot #{lot.Id} '{lot.Title}' at {ToPrettyString(ctx.Terminal.Value)}");
    }

    private void ClaimBalance(AuctionContext ctx)
    {
        var user = ctx.Session.UserId;
        if (!_pendingBalance.TryGetValue(user, out var amount) || amount <= 0)
            return;

        if (!_bank.TryBankDeposit(ctx.User, amount, false))
        {
            Deny(ctx, "forge-auction-error-deposit");
            return;
        }

        _pendingBalance.Remove(user);
        Confirm(ctx, "forge-auction-balance-claimed", ("amount", amount));
        _adminLog.Add(LogType.Action, LogImpact.Low,
            $"{ToPrettyString(ctx.User)} claimed {amount} spesos from the auction");
    }

    private void BuySlot(AuctionContext ctx, AuctionBuySlotAction args)
    {
        var user = ctx.Session.UserId;
        var price = GetNextSlotPrice(user);
        if (price <= 0)
        {
            Deny(ctx, "forge-auction-error-slots-max");
            return;
        }

        if (price != args.ExpectedPrice)
        {
            Deny(ctx, "forge-auction-error-slot-price", ("price", price));
            return;
        }

        if (!_bank.TryGetBalance(ctx.User, out var balance) || balance < price || !_bank.TryBankWithdraw(ctx.User, price))
        {
            Deny(ctx, "forge-auction-error-funds", ("price", price));
            return;
        }

        _boughtSlots[user] = GetBoughtSlots(user) + 1;
        Confirm(ctx, "forge-auction-slot-bought", ("total", GetSlotsTotal(user)), ("price", price));
        _adminLog.Add(LogType.Action, LogImpact.Low,
            $"{ToPrettyString(ctx.User)} bought an auction slot for {price} spesos, now {GetSlotsTotal(user)}");
    }

    #region Helpers

    private bool TryGetOpenLot(AuctionContext ctx, int lotId, out AuctionLot lot)
    {
        if (_lots.TryGetValue(lotId, out lot!)
            && lot.Status == AuctionLotStatus.Active
            && lot.ExpiresAt > _timing.CurTime)
        {
            return true;
        }

        Deny(ctx, "forge-auction-error-lot-gone");
        return false;
    }

    /// <summary>
    /// At a terminal with a free pallet, moves the lot's items onto it.
    /// </summary>
    private bool TryDeliverNow(AuctionContext ctx, AuctionLot lot)
    {
        if (ctx.Terminal is not { } terminal || !TryGetFreePallet(terminal.Owner, terminal.Comp, out var coordinates))
            return false;

        DeliverLot(lot, coordinates);
        return true;
    }

    /// <summary>
    /// Moves the items into the lot's vault container. All or nothing: on a failure the moved ones go back.
    /// </summary>
    private bool TryStoreItems(AuctionLot lot, List<EntityUid> items)
    {
        var vault = GetVault();
        var container = _container.EnsureContainer<Container>(vault, lot.ContainerId);
        var moved = new List<(EntityUid Item, EntityCoordinates From)>();

        foreach (var item in items)
        {
            var from = Transform(item).Coordinates;
            if (!_container.Insert(item, container))
            {
                foreach (var (back, coords) in moved)
                {
                    _container.Remove(back, container, destination: coords);
                }

                _container.ShutdownContainer(container);
                return false;
            }

            moved.Add((item, from));
        }

        return true;
    }

    private void ReturnToPallet(Entity<AuctionConsoleComponent> terminal, AuctionLot lot)
    {
        var coordinates = TryGetFreePallet(terminal.Owner, terminal.Comp, out var free)
            ? free
            : Transform(terminal).Coordinates;
        DeliverLot(lot, coordinates);
    }

    private void Deny(AuctionContext ctx, string locId, params (string, object)[] args)
    {
        if (ctx.Terminal is { } terminal)
            _audio.PlayPvs(terminal.Comp.DenySound, terminal);

        _popup.PopupEntity(Loc.GetString(locId, args), ctx.User, ctx.User);
    }

    private void Confirm(AuctionContext ctx, string locId, params (string, object)[] args)
    {
        if (ctx.Terminal is { } terminal)
            _audio.PlayPvs(terminal.Comp.ConfirmSound, terminal);

        _popup.PopupEntity(Loc.GetString(locId, args), ctx.User, ctx.User);
    }

    private static string Clip(string text, int max)
    {
        text = text.Trim();
        return text.Length <= max ? text : text[..max];
    }

    #endregion
}
