using Content.Shared.CartridgeLoader;
using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Auction;

[Serializable, NetSerializable]
public enum AuctionConsoleUiKey : byte
{
    Key,
}

[Serializable, NetSerializable]
public enum AuctionLotStatus : byte
{
    /// <summary>Open for bids and buyout.</summary>
    Active,

    /// <summary>Has a buyer: by buyout, by the seller selling early, or by the top bid when time ran out.</summary>
    Sold,

    /// <summary>Time ran out with no bids; the items wait for the seller.</summary>
    Expired,

    /// <summary>The seller took it off sale before any bid; the items wait for the seller.</summary>
    Cancelled,

    /// <summary>The seller took the items back. Kept only as history.</summary>
    Returned,
}

/// <summary>
/// One object of a lot. Lot items are stored off-map, so the client gets a prototype to draw an icon from.
/// </summary>
[Serializable, NetSerializable]
public sealed class AuctionItemState
{
    public string? Prototype;
    public string Name;
    public int Count;

    public AuctionItemState(string? prototype, string name, int count)
    {
        Prototype = prototype;
        Name = name;
        Count = count;
    }
}

[Serializable, NetSerializable]
public sealed class AuctionBidState
{
    public string Bidder;
    public int Amount;
    public TimeSpan Ago;

    public AuctionBidState(string bidder, int amount, TimeSpan ago)
    {
        Bidder = bidder;
        Amount = amount;
        Ago = ago;
    }
}

[Serializable, NetSerializable]
public sealed class AuctionLotState
{
    public int Id;
    public string Title = string.Empty;
    public string Description = string.Empty;
    public string SellerName = string.Empty;
    public AuctionLotStatus Status;

    public int StartPrice;

    /// <summary>Top bid so far, 0 with no bids.</summary>
    public int CurrentBid;

    /// <summary>Smallest bid the server takes now.</summary>
    public int MinNextBid;

    /// <summary>Instant purchase price, 0 when the seller set none.</summary>
    public int BuyoutPrice;

    /// <summary>What the lot went for, once sold.</summary>
    public int FinalPrice;

    public int BidCount;
    public string? LeaderName;
    public string? BuyerName;

    public TimeSpan TimeLeft;
    public TimeSpan Duration;

    public bool IsMine;
    public bool IAmLeader;

    /// <summary>The viewer bid on this lot and someone bid more.</summary>
    public bool IAmOutbid;

    /// <summary>Sold, and the items still wait in the vault for the buyer.</summary>
    public bool AwaitingPickup;

    public List<AuctionItemState> Items = new();
    public List<AuctionBidState> RecentBids = new();
}

/// <summary>
/// An object lying on a cargo pallet near the terminal that can be put up for sale.
/// </summary>
[Serializable, NetSerializable]
public sealed class AuctionPalletItemState
{
    public NetEntity Entity;
    public string? Prototype;
    public string Name;
    public int Count;

    /// <summary>What a cargo sale would pay for it; a hint for the seller, not a limit.</summary>
    public int Appraisal;

    public AuctionPalletItemState(NetEntity entity, string? prototype, string name, int count, int appraisal)
    {
        Entity = entity;
        Prototype = prototype;
        Name = name;
        Count = count;
        Appraisal = appraisal;
    }
}

[Serializable, NetSerializable]
public sealed class AuctionConsoleState : BoundUserInterfaceState
{
    public bool Enabled;

    /// <summary>Opened at a terminal (pallets near it), not on a PDA.</summary>
    public bool AtTerminal;

    public int Balance;

    /// <summary>Proceeds and refunded bids that could not go straight to the account.</summary>
    public int PendingBalance;

    public int PalletCount;

    public int SlotsUsed;
    public int SlotsTotal;
    public int SlotsMax;

    /// <summary>Price of the next extra slot, 0 when no more can be bought.</summary>
    public int NextSlotPrice;

    public List<AuctionLotState> Lots = new();
    public List<AuctionLotState> MyLots = new();
    public List<AuctionLotState> Purchases = new();
    public List<AuctionPalletItemState> PalletItems = new();

    public float ListingFee;
    public int MinListingFee;
    public float Commission;
    public float MinBidStep;
    public int MaxPrice;
    public int MaxItemsPerLot;
    public List<int> Durations = new();
}

#region Actions

/// <summary>
/// Something the player asks the auction to do. The terminal sends it in <see cref="AuctionActionMessage"/>,
/// the PDA program in <see cref="AuctionCartridgeMessageEvent"/>.
/// </summary>
[Serializable, NetSerializable]
public abstract class AuctionAction;

[Serializable, NetSerializable]
public sealed class AuctionRefreshAction : AuctionAction;

[Serializable, NetSerializable]
public sealed class AuctionCreateLotAction : AuctionAction
{
    public List<NetEntity> Items = new();
    public int StartPrice;

    /// <summary>0 for no buyout.</summary>
    public int BuyoutPrice;

    public int DurationMinutes;
    public string Title = string.Empty;
    public string Description = string.Empty;
}

[Serializable, NetSerializable]
public sealed class AuctionBidAction : AuctionAction
{
    public int LotId;
    public int Amount;

    public AuctionBidAction(int lotId, int amount)
    {
        LotId = lotId;
        Amount = amount;
    }
}

[Serializable, NetSerializable]
public sealed class AuctionBuyoutAction : AuctionAction
{
    public int LotId;
    public int ExpectedPrice;

    public AuctionBuyoutAction(int lotId, int expectedPrice)
    {
        LotId = lotId;
        ExpectedPrice = expectedPrice;
    }
}

/// <summary>The seller ends the lot now and sells it to the top bidder for the top bid.</summary>
[Serializable, NetSerializable]
public sealed class AuctionSellNowAction : AuctionAction
{
    public int LotId;
    public int ExpectedBid;

    public AuctionSellNowAction(int lotId, int expectedBid)
    {
        LotId = lotId;
        ExpectedBid = expectedBid;
    }
}

/// <summary>
/// The seller takes a lot off sale (only with no bids) and, at a terminal, gets its items onto a free pallet.
/// </summary>
[Serializable, NetSerializable]
public sealed class AuctionWithdrawAction : AuctionAction
{
    public int LotId;

    public AuctionWithdrawAction(int lotId)
    {
        LotId = lotId;
    }
}

/// <summary>The buyer gets a bought lot onto a free pallet near the terminal.</summary>
[Serializable, NetSerializable]
public sealed class AuctionPickupAction : AuctionAction
{
    public int LotId;

    public AuctionPickupAction(int lotId)
    {
        LotId = lotId;
    }
}

[Serializable, NetSerializable]
public sealed class AuctionClaimBalanceAction : AuctionAction;

[Serializable, NetSerializable]
public sealed class AuctionBuySlotAction : AuctionAction
{
    public int ExpectedPrice;

    public AuctionBuySlotAction(int expectedPrice)
    {
        ExpectedPrice = expectedPrice;
    }
}

#endregion

[Serializable, NetSerializable]
public sealed class AuctionActionMessage : BoundUserInterfaceMessage
{
    public AuctionAction Action;

    public AuctionActionMessage(AuctionAction action)
    {
        Action = action;
    }
}

[Serializable, NetSerializable]
public sealed class AuctionCartridgeMessageEvent : CartridgeMessageEvent
{
    public AuctionAction Action;

    public AuctionCartridgeMessageEvent(AuctionAction action)
    {
        Action = action;
    }
}
