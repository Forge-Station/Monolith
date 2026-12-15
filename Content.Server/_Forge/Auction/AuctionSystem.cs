using System.Linq;
using Content.Server.Administration.Logs;
using Content.Server.CartridgeLoader;
using Content.Server.Chat.Managers;
using Content.Server.Preferences.Managers;
using Content.Server._NF.Bank;
using Content.Shared._Forge.Auction;
using Content.Shared._Forge.CCVars;
using Content.Shared.Database;
using Content.Shared.GameTicking;
using Content.Shared.Popups;
using Content.Shared.Power;
using Content.Shared.Preferences;
using Robust.Server.GameObjects;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Configuration;
using Robust.Shared.Containers;
using Robust.Shared.Map;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Timing;

namespace Content.Server._Forge.Auction;

/// <summary>
/// Sector-wide player auction. A seller puts objects lying on cargo pallets near a terminal up for sale with a start
/// price and an optional buyout; the objects leave the map and wait in an off-map vault. Players bid from any terminal
/// or from the PDA program; a bid takes the money at once and gives it back when someone outbids it. The lot goes to
/// the top bidder when time runs out, to whoever pays the buyout, or to the top bidder when the seller sells early.
/// The buyer and an unsold lot's seller take the items onto a free pallet at any terminal.
/// Everything lasts one round; money still held by the auction goes back to the players when the round ends.
/// </summary>
public sealed partial class AuctionSystem : EntitySystem
{
    [Dependency] private IAdminLogManager _adminLog = default!;
    [Dependency] private IChatManager _chat = default!;
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private ISharedPlayerManager _player = default!;
    [Dependency] private IServerPreferencesManager _prefs = default!;
    [Dependency] private BankSystem _bank = default!;
    [Dependency] private CartridgeLoaderSystem _cartridgeLoader = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedContainerSystem _container = default!;
    [Dependency] private MetaDataSystem _meta = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private UserInterfaceSystem _ui = default!;

    private const int MaxTitleLength = 48;
    private const int MaxDescriptionLength = 240;
    private const int RecentBidsShown = 6;
    private const float ExpiryCheckInterval = 1f;
    private const float UiRefreshInterval = 5f;

    private readonly Dictionary<int, AuctionLot> _lots = new();

    /// <summary>Proceeds and refunded bids that could not be put straight on the account.</summary>
    private readonly Dictionary<NetUserId, int> _pendingBalance = new();

    /// <summary>Extra lot slots bought this round.</summary>
    private readonly Dictionary<NetUserId, int> _boughtSlots = new();

    private EntityUid? _vault;
    private int _nextLotId = 1;

    private float _expiryAccumulator;
    private float _uiAccumulator;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundRestart);

        SubscribeLocalEvent<AuctionConsoleComponent, BoundUIOpenedEvent>(OnUiOpened);
        SubscribeLocalEvent<AuctionConsoleComponent, PowerChangedEvent>(OnPowerChanged);
        SubscribeLocalEvent<AuctionConsoleComponent, AuctionActionMessage>(OnConsoleAction);

        InitializeCartridge();
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        _expiryAccumulator += frameTime;
        if (_expiryAccumulator >= ExpiryCheckInterval)
        {
            _expiryAccumulator = 0f;
            if (CloseFinishedLots())
                _uiAccumulator = UiRefreshInterval;
        }

        _uiAccumulator += frameTime;
        if (_uiAccumulator < UiRefreshInterval)
            return;

        _uiAccumulator = 0f;
        UpdateAllUis();
    }

    private void OnRoundRestart(RoundRestartCleanupEvent ev)
    {
        RefundEverything();

        _lots.Clear();
        _pendingBalance.Clear();
        _boughtSlots.Clear();
        _nextLotId = 1;

        if (_vault is { } vault && !TerminatingOrDeleted(vault))
            QueueDel(vault);

        _vault = null;
    }

    private void OnPowerChanged(EntityUid uid, AuctionConsoleComponent comp, ref PowerChangedEvent args)
    {
        if (!args.Powered)
            _ui.CloseUi(uid, AuctionConsoleUiKey.Key);
    }

    #region Lots

    /// <summary>
    /// Ends lots whose time ran out: sold to the top bidder, or expired with no bids.
    /// </summary>
    private bool CloseFinishedLots()
    {
        var now = _timing.CurTime;
        var any = false;

        foreach (var lot in _lots.Values.ToList())
        {
            if (lot.Status != AuctionLotStatus.Active || lot.ExpiresAt > now)
                continue;

            any = true;

            if (lot.Leader is { } leader)
            {
                Settle(lot, leader, lot.CurrentBid);
                _adminLog.Add(LogType.Action, LogImpact.Medium,
                    $"Auction lot #{lot.Id} '{lot.Title}' of {lot.SellerName} went to the top bidder {leader.Name} for {lot.CurrentBid} spesos");
                continue;
            }

            lot.Status = AuctionLotStatus.Expired;
            Notify(lot.Seller, Loc.GetString("forge-auction-notify-expired", ("title", lot.Title)));
            _adminLog.Add(LogType.Action, LogImpact.Low, $"Auction lot #{lot.Id} '{lot.Title}' of {lot.SellerName} expired with no bids");
        }

        return any;
    }

    /// <summary>
    /// Gives the lot to a buyer who has already paid <paramref name="price"/>, and pays the seller.
    /// The items stay in the vault until the buyer picks them up.
    /// </summary>
    private void Settle(AuctionLot lot, AuctionParty buyer, int price, bool notifyBuyer = true)
    {
        lot.Status = AuctionLotStatus.Sold;
        lot.Buyer = buyer;
        lot.FinalPrice = price;
        lot.AwaitingPickup = true;

        var net = price - GetCommission(price);
        var direct = Credit(lot.Seller, lot.SellerEntity, net);

        Notify(lot.Seller, Loc.GetString(direct ? "forge-auction-notify-sold" : "forge-auction-notify-sold-pending",
            ("title", lot.Title),
            ("buyer", buyer.Name),
            ("amount", net)));

        if (notifyBuyer)
            Notify(buyer.User, Loc.GetString("forge-auction-notify-won", ("title", lot.Title), ("price", price)));
    }

    /// <summary>
    /// Gives back the top bid of a lot to its bidder.
    /// </summary>
    private void RefundLeader(AuctionLot lot, string reasonLocId)
    {
        if (lot.Leader is not { } leader || lot.CurrentBid <= 0)
            return;

        var direct = Credit(leader.User, leader.Entity, lot.CurrentBid);
        Notify(leader.User, Loc.GetString(reasonLocId,
            ("title", lot.Title),
            ("amount", lot.CurrentBid),
            ("where", Loc.GetString(direct ? "forge-auction-refund-account" : "forge-auction-refund-pending"))));
    }

    private int CountHeldLots(NetUserId user)
    {
        return _lots.Values.Count(l => l.Seller == user && l.HoldsItems);
    }

    private int GetMinNextBid(AuctionLot lot)
    {
        if (lot.CurrentBid <= 0)
            return lot.StartPrice;

        var step = Math.Max(0f, _cfg.GetCVar(ForgeCCVars.AuctionMinBidStep));
        var raise = Math.Max(1, (int) MathF.Ceiling(lot.CurrentBid * step));
        return (int) Math.Min((long) lot.CurrentBid + raise, int.MaxValue);
    }

    private EntityUid GetVault()
    {
        if (_vault is { } existing && !TerminatingOrDeleted(existing))
            return existing;

        var vault = Spawn(null, MapCoordinates.Nullspace);
        _meta.SetEntityName(vault, "auction vault");
        EnsureComp<ContainerManagerComponent>(vault);
        _vault = vault;
        return vault;
    }

    private bool TryGetLotContainer(AuctionLot lot, out BaseContainer container)
    {
        container = default!;
        if (_vault is not { } vault || TerminatingOrDeleted(vault))
            return false;

        if (!_container.TryGetContainer(vault, lot.ContainerId, out var found))
            return false;

        container = found;
        return true;
    }

    #endregion

    #region Money

    /// <summary>
    /// Puts money on the player's account if they are in the round as the character that dealt,
    /// otherwise keeps it for them to claim. Returns whether it went straight to the account.
    /// </summary>
    private bool Credit(NetUserId user, EntityUid? entity, int amount)
    {
        if (amount <= 0)
            return true;

        if (entity is { } mob
            && !TerminatingOrDeleted(mob)
            && _player.TryGetSessionByEntity(mob, out var session)
            && session.UserId == user
            && _bank.TryBankDeposit(mob, amount, false))
        {
            return true;
        }

        _pendingBalance.TryGetValue(user, out var pending);
        _pendingBalance[user] = pending + amount;
        return false;
    }

    /// <summary>
    /// Round end: the auction must not keep anyone's money. Top bids of open lots and unclaimed balances go to the
    /// selected character of each player still connected.
    /// </summary>
    private void RefundEverything()
    {
        var owed = new Dictionary<NetUserId, int>(_pendingBalance);
        foreach (var lot in _lots.Values)
        {
            if (lot.Status != AuctionLotStatus.Active || lot.Leader is not { } leader || lot.CurrentBid <= 0)
                continue;

            owed.TryGetValue(leader.User, out var sum);
            owed[leader.User] = sum + lot.CurrentBid;
        }

        foreach (var (user, amount) in owed)
        {
            if (amount <= 0)
                continue;

            if (_player.TryGetSessionById(user, out var session)
                && _prefs.TryGetCachedPreferences(user, out var prefs)
                && prefs.SelectedCharacter is HumanoidCharacterProfile profile
                && _bank.TryBankDeposit(session, prefs, profile, amount, out _))
            {
                _adminLog.Add(LogType.Action, LogImpact.Low, $"Auction returned {amount} spesos to {user} at round end");
                continue;
            }

            Log.Warning($"Auction could not return {amount} spesos to {user} at round end: player not connected");
        }
    }

    private int GetListingFee(int price)
    {
        var share = Math.Max(0f, _cfg.GetCVar(ForgeCCVars.AuctionListingFee));
        var fee = (int) MathF.Ceiling(price * share);
        return Math.Max(fee, Math.Max(0, _cfg.GetCVar(ForgeCCVars.AuctionMinListingFee)));
    }

    private int GetCommission(int price)
    {
        var share = Math.Clamp(_cfg.GetCVar(ForgeCCVars.AuctionCommission), 0f, 1f);
        return (int) MathF.Round(price * share);
    }

    #endregion

    #region Slots

    private int GetBoughtSlots(NetUserId user)
    {
        return _boughtSlots.GetValueOrDefault(user);
    }

    private int GetSlotsTotal(NetUserId user)
    {
        var max = Math.Max(1, _cfg.GetCVar(ForgeCCVars.AuctionMaxSlots));
        return Math.Min(Math.Max(0, _cfg.GetCVar(ForgeCCVars.AuctionBaseSlots)) + GetBoughtSlots(user), max);
    }

    /// <summary>Price of the next slot, 0 when the player is at the cap.</summary>
    private int GetNextSlotPrice(NetUserId user)
    {
        var max = Math.Max(1, _cfg.GetCVar(ForgeCCVars.AuctionMaxSlots));
        if (GetSlotsTotal(user) >= max)
            return 0;

        var price = (long) Math.Max(1, _cfg.GetCVar(ForgeCCVars.AuctionSlotPrice)) * (GetBoughtSlots(user) + 1);
        return (int) Math.Min(price, int.MaxValue);
    }

    #endregion

    private List<int> GetDurations()
    {
        var result = new List<int>();
        foreach (var part in _cfg.GetCVar(ForgeCCVars.AuctionDurations).Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            if (int.TryParse(part.Trim(), out var minutes) && minutes > 0 && !result.Contains(minutes))
                result.Add(minutes);
        }

        if (result.Count == 0)
            result.Add(60);

        result.Sort();
        return result;
    }

    private void Notify(NetUserId user, string message)
    {
        if (_player.TryGetSessionById(user, out var session))
            _chat.DispatchServerMessage(session, message);
    }
}

/// <summary>A player taking part in a deal: who, under what name, and which body to pay.</summary>
public sealed record AuctionParty(NetUserId User, string Name, EntityUid? Entity);

public sealed record AuctionBid(NetUserId User, string Name, int Amount, TimeSpan Time);

/// <summary>
/// A lot as the server keeps it. Its items live in the vault container named <see cref="ContainerId"/>.
/// </summary>
public sealed class AuctionLot
{
    public int Id;
    public NetUserId Seller;
    public string SellerName = string.Empty;
    public EntityUid? SellerEntity;
    public string Title = string.Empty;
    public string Description = string.Empty;

    public int StartPrice;
    public int BuyoutPrice;
    public int CurrentBid;
    public AuctionParty? Leader;
    public readonly List<AuctionBid> Bids = new();

    public TimeSpan ExpiresAt;
    public TimeSpan Duration;
    public AuctionLotStatus Status;

    public AuctionParty? Buyer;
    public int FinalPrice;
    public bool AwaitingPickup;

    public List<AuctionItemState> Summary = new();

    public string ContainerId => $"forge-auction-lot-{Id}";

    /// <summary>Takes up one of the seller's slots: on sale or waiting for the seller to take it back.</summary>
    public bool HoldsItems => Status is AuctionLotStatus.Active or AuctionLotStatus.Expired or AuctionLotStatus.Cancelled;
}
