using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using Content.Server._Forge.Persistence;
using Content.Server._Forge.Shipyard.Hangar;
using Content.Server._Forge.ShipWeapons;
using Content.Server._Forge.ShipWorkshop;
using Content.Server._Forge.Sponsor;
using Content.Server._Mono.Shipyard;
using Content.Server._NF.Shipyard.Components;
using Content.Server._WF.Shipyard;
using Content.Server.Research.Systems;
using Content.Shared._Forge.CCVars;
using Content.Shared._Forge.Shipyard.Hangar;
using Content.Shared._Forge.Sponsor;
using Content.Shared._Mono.Ships.Components;
using Content.Shared._NF.Bank;
using Content.Shared._NF.Bank.Components;
using Content.Shared._NF.Shipyard;
using Content.Shared._NF.Shipyard.Components;
using Content.Shared._NF.Shipyard.Prototypes;
using Content.Shared.Database;
using Content.Shared.Mobs.Components;
using Robust.Shared.Network;
using Robust.Shared.Player;

namespace Content.Server._NF.Shipyard.Systems;

/// <summary>
/// Forge: account hangar on shipyard consoles. A player stores their docked vessel and gets it back in a
/// later round. Slots are shared by all characters of the account and depend on the sponsor tier; the
/// top tier can also download the grid file of a stored vessel.
/// </summary>
public sealed partial class ShipyardSystem
{
    [Dependency] private ShuttleHangarStorageSystem _hangarStorage = default!;
    [Dependency] private SponsorManager _hangarSponsors = default!;
    [Dependency] private UsedShipMarketSystem _hangarUsedShips = default!;
    [Dependency] private UsedShipReinitSystem _hangarReinit = default!;
    [Dependency] private ForgeHangarAccessSystem _hangarAccess = default!;
    [Dependency] private ShipWeaponHomeGridSystem _hangarShipWeapons = default!;
    [Dependency] private RoundPersistenceSystem _roundPersistence = default!;

    /// <summary>Sponsor tier from which an account gets <see cref="ForgeCCVars.HangarSlotsSponsor"/> slots.</summary>
    public const SponsorLevel HangarSponsorTier = SponsorLevel.Level3;

    /// <summary>Top sponsor tier: <see cref="ForgeCCVars.HangarSlotsSponsorMax"/> slots and file downloads.</summary>
    public const SponsorLevel HangarMaxSponsorTier = SponsorLevel.Level6;

    /// <summary>Hard cap on a download sent to the client, after compression.</summary>
    private const int HangarExportMaxBytes = 16 * 1024 * 1024;

    private readonly Dictionary<NetUserId, TimeSpan> _hangarNextExport = new();

    private void InitializeHangar()
    {
        SubscribeLocalEvent<ShipyardConsoleComponent, ShipyardHangarRefreshMessage>(OnHangarRefresh);
        SubscribeLocalEvent<ShipyardConsoleComponent, ShipyardHangarStoreMessage>(OnHangarStore);
        SubscribeLocalEvent<ShipyardConsoleComponent, ShipyardHangarRetrieveMessage>(OnHangarRetrieve);
        SubscribeLocalEvent<ShipyardConsoleComponent, ShipyardHangarExportMessage>(OnHangarExport);
        InitializeCompanyHangar();
        InitializeWorkshop();
    }

    #region Slot policy

    public SponsorLevel GetHangarSponsorLevel(NetUserId user)
    {
        return _hangarSponsors.TryGetSponsor(user, out var level) ? level : SponsorLevel.None;
    }

    public int GetHangarMaxSlots(NetUserId user)
    {
        var level = GetHangarSponsorLevel(user);
        var slots = level >= HangarMaxSponsorTier
            ? _configManager.GetCVar(ForgeCCVars.HangarSlotsSponsorMax)
            : level >= HangarSponsorTier
                ? _configManager.GetCVar(ForgeCCVars.HangarSlotsSponsor)
                : _configManager.GetCVar(ForgeCCVars.HangarSlotsDefault);

        return Math.Max(0, slots);
    }

    public bool CanExportHangarVessels(NetUserId user)
    {
        return GetHangarSponsorLevel(user) >= HangarMaxSponsorTier;
    }

    #endregion

    #region Handlers

    private void OnHangarRefresh(EntityUid uid, ShipyardConsoleComponent component, ShipyardHangarRefreshMessage args)
    {
        if (TryGetHangarSession(args.Actor, out var session))
            SendHangarState(uid, args.UiKey, args.Actor, session);
    }

    private void OnHangarStore(EntityUid uid, ShipyardConsoleComponent component, ShipyardHangarStoreMessage args)
    {
        var player = args.Actor;
        if (!_configManager.GetCVar(ForgeCCVars.HangarEnabled) || !TryGetHangarSession(player, out var session))
            return;

        if (component.TargetIdSlot.ContainerSlot?.ContainedEntity is not { Valid: true } targetId ||
            !TryComp<ShuttleDeedComponent>(targetId, out var deed) ||
            deed.ShuttleUid is not { Valid: true } shuttle ||
            TerminatingOrDeleted(shuttle))
        {
            HangarDeny(player, uid, component, "shipyard-hangar-no-vessel");
            return;
        }

        // A deed card can change hands; only the registered owner may take the hull out of this round.
        if (!TryComp<ShipOwnershipComponent>(shuttle, out var ownership) || ownership.OwnerUserId != session.UserId)
        {
            HangarDeny(player, uid, component, "shipyard-hangar-not-owner");
            return;
        }

        if (HasComp<CompanyHangarShipComponent>(shuttle))
        {
            HangarDeny(player, uid, component, "company-hangar-company-property");
            return;
        }

        if (!IsSelfBuildVessel(shuttle))
        {
            HangarDeny(player, uid, component, "shipyard-hangar-not-self-built");
            return;
        }

        var stored = _hangarStorage.GetVessels(session.UserId);
        var maxSlots = GetHangarMaxSlots(session.UserId);
        if (stored.Count >= maxSlots)
        {
            HangarDeny(player, uid, component, "shipyard-hangar-slots-full", ("max", maxSlots));
            return;
        }

        if (_station.GetOwningStation(uid) is not { Valid: true } consoleStation ||
            !IsHangarShuttleDocked(consoleStation, shuttle))
        {
            HangarDeny(player, uid, component, "shipyard-console-sale-not-docked");
            return;
        }

        var organic = FoundOrganics(shuttle, GetEntityQuery<MobStateComponent>(), GetEntityQuery<TransformComponent>());
        if (organic != null)
        {
            HangarDeny(player, uid, component, "shipyard-console-sale-organic-aboard", ("name", organic));
            return;
        }

        // Only a soul holds the ship. Artifacts, animals, empty borgs and mechs are not saved and go with the hull.
        var souls = _hangarUsedShips.GetSoulsAboard(shuttle);
        if (souls.Count > 0)
        {
            HangarDeny(player, uid, component, "shipyard-hangar-soul-aboard", ("things", string.Join(", ", souls.Select(thing => Name(thing)).Distinct().Take(5))));
            return;
        }

        var shipName = GetFullName(deed);

        // Storing is paid up front from the storer's bank account and refunded if storing fails.
        var fee = GetHangarStoreFee(shuttle);
        if (fee > 0 && (!_bank.TryGetBalance(player, out var balance) || balance < fee || !_bank.TryBankWithdraw(player, fee)))
        {
            HangarDeny(player, uid, component, "shipyard-hangar-insufficient-funds",
                ("cost", BankSystemExtensions.ToSpesoString(fee)));
            return;
        }

        // R&D does not carry over between rounds (yet): wipe it from the copy, undone if storing fails.
        var research = EntityManager.System<ResearchSystem>();
        var researchSnapshot = research.ResetGridResearch(shuttle);

        // A docked hull's joints point at the station; a dangling reference makes the load fail.
        _docking.UndockDocks(shuttle);
        if (!TrySaveShip(shuttle, out var gridYaml))
        {
            research.RestoreGridResearch(researchSnapshot);
            RefundHangarFee(player, fee);
            HangarDeny(player, uid, component, "shipyard-hangar-save-failed");
            return;
        }

        var entry = new HangarVesselEntry
        {
            Id = Guid.NewGuid(),
            Name = shipName,
            VesselPrototypeId = TryComp<VesselComponent>(shuttle, out var vessel) ? vessel.VesselId.Id : null,
            CharacterName = Name(player),
            StoredAt = DateTime.UtcNow,
            PurchasedWithVoucher = deed.PurchasedWithVoucher,
            PurchaseVoucherUid = deed.PurchaseVoucherUid,
            SpawnAppraisalValue = deed.SpawnAppraisalValue,
            Trusted = _hangarAccess.Capture(shuttle),
            Locked = _hangarAccess.CaptureLock(shuttle),
        };

        if (!_hangarStorage.TryStore(session.UserId, entry, gridYaml))
        {
            research.RestoreGridResearch(researchSnapshot);
            RefundHangarFee(player, fee);
            HangarDeny(player, uid, component, "shipyard-hangar-save-failed");
            return;
        }

        LogHangarLosses(player, shuttle);

        // Same teardown as a sale, minus the payout and the used-ship market capture.
        if (_station.GetOwningStation(shuttle) is { Valid: true } shuttleStation)
            _station.DeleteStation(shuttleStation);

        RemComp<ShuttleDeedComponent>(targetId);
        QueueDel(shuttle);
        _shuttleRecordsSystem.RefreshStateForAll(true);

        _adminLogger.Add(LogType.ShipYardUsage, LogImpact.Low,
            $"{ToPrettyString(player):actor} stored shuttle {shipName} ({ToPrettyString(shuttle)}) into hangar as {entry.Id} via {ToPrettyString(uid)} for {fee}");

        ConsolePopup(player, Loc.GetString("shipyard-hangar-stored", ("name", shipName),
            ("cost", BankSystemExtensions.ToSpesoString(fee))));
        PlayConfirmSound(player, uid, component);
        RefreshHangarConsole(uid, component, player, args.UiKey, session, targetId);
    }

    private void OnHangarRetrieve(EntityUid uid, ShipyardConsoleComponent component, ShipyardHangarRetrieveMessage args)
    {
        var player = args.Actor;
        if (!_configManager.GetCVar(ForgeCCVars.HangarEnabled) || !TryGetHangarSession(player, out var session))
            return;

        if (component.TargetIdSlot.ContainerSlot?.ContainedEntity is not { Valid: true } targetId)
        {
            HangarDeny(player, uid, component, "shipyard-console-no-idcard");
            return;
        }

        if (TryGetDeedShip(targetId, out _))
        {
            HangarDeny(player, uid, component, "shipyard-hangar-active-vessel");
            return;
        }

        if (!_hangarStorage.TryGetVessel(session.UserId, args.VesselId, out var entry))
        {
            HangarDeny(player, uid, component, "shipyard-hangar-not-found");
            SendHangarState(uid, args.UiKey, player, session);
            return;
        }

        if (_station.GetOwningStation(uid) is not { Valid: true } consoleStation ||
            !_hangarStorage.TryReadGrid(session.UserId, entry, out var gridYaml) ||
            !TryAddSavedShip(gridYaml, out var loaded))
        {
            HangarDeny(player, uid, component, "shipyard-hangar-load-failed");
            return;
        }

        var shuttle = loaded.Value;
        VesselPrototype? design = null;
        if (entry.VesselPrototypeId != null)
            _prototypeManager.TryIndex(entry.VesselPrototypeId, out design);

        // Exactly the used-ship lot's path: drop the stale owner bindings, redo map-init work, dock, deed.
        StripForResale(shuttle, sameOwner: true);
        if (IsSelfBuildVessel(shuttle))
            _hangarShipWeapons.RemoveLockedWeapons(shuttle);
        _hangarReinit.ReinitLoadedShip(shuttle);
        _roundPersistence.CleanShip(shuttle);

        // A deed whose ship is gone would block the new one.
        if (HasComp<ShuttleDeedComponent>(targetId))
            RemComp<ShuttleDeedComponent>(targetId);

        if (!TryDockLoadedShuttle(consoleStation, shuttle) ||
            !TryAssignDeed(shuttle, targetId, session, design, entry.Name))
        {
            QueueDel(shuttle);
            RemComp<ShuttleDeedComponent>(targetId);
            HangarDeny(player, uid, component, "shipyard-hangar-load-failed");
            return;
        }

        RestoreHangarDeed(targetId, entry);
        RestoreHangarDeed(shuttle, entry);
        _hangarAccess.Restore(shuttle, entry);

        if (!_hangarStorage.Remove(session.UserId, entry.Id))
            Log.Error($"Hangar vessel {entry.Id} of {session.UserId} was deployed but could not be removed from storage.");

        _adminLogger.Add(LogType.ShipYardUsage, LogImpact.Low,
            $"{ToPrettyString(player):actor} deployed hangar vessel {entry.Name} ({entry.Id}) as {ToPrettyString(shuttle)} via {ToPrettyString(uid)}");

        EntityManager.System<ShipyardDirectionSystem>().SendShipDirectionMessage(player, shuttle);
        ConsolePopup(player, Loc.GetString("shipyard-hangar-retrieved", ("name", entry.Name)));
        PlayConfirmSound(player, uid, component);
        RefreshHangarConsole(uid, component, player, args.UiKey, session, targetId);
    }

    private void OnHangarExport(EntityUid uid, ShipyardConsoleComponent component, ShipyardHangarExportMessage args)
    {
        var player = args.Actor;
        if (!_configManager.GetCVar(ForgeCCVars.HangarEnabled) || !TryGetHangarSession(player, out var session))
            return;

        if (!CanExportHangarVessels(session.UserId))
        {
            HangarDeny(player, uid, component, "shipyard-hangar-export-denied");
            return;
        }

        var now = _timing.RealTime;
        if (_hangarNextExport.TryGetValue(session.UserId, out var next) && now < next)
        {
            HangarDeny(player, uid, component, "shipyard-hangar-export-cooldown",
                ("seconds", (int) Math.Ceiling((next - now).TotalSeconds)));
            return;
        }

        if (!_hangarStorage.TryGetVessel(session.UserId, args.VesselId, out var entry) ||
            !_hangarStorage.TryReadGrid(session.UserId, entry, out var gridYaml))
        {
            HangarDeny(player, uid, component, "shipyard-hangar-not-found");
            return;
        }

        var compressed = CompressHangarYaml(gridYaml);
        if (compressed.Length > HangarExportMaxBytes)
        {
            HangarDeny(player, uid, component, "shipyard-hangar-export-too-large");
            return;
        }

        _hangarNextExport[session.UserId] = now + TimeSpan.FromSeconds(
            Math.Max(0f, _configManager.GetCVar(ForgeCCVars.HangarExportCooldown)));

        _adminLogger.Add(LogType.ShipYardUsage, LogImpact.Low,
            $"{ToPrettyString(player):actor} downloaded hangar vessel {entry.Name} ({entry.Id}), {compressed.Length} bytes");

        _ui.ServerSendUiMessage(uid, args.UiKey, new ShipyardHangarExportDataMessage(entry.Name, compressed), player);
    }

    #endregion

    #region Helpers

    /// <summary>A workshop hull, or one bought bare: whatever it is now, its owner built it.</summary>
    private bool IsSelfBuildVessel(EntityUid shuttle)
    {
        return HasComp<ForgeSelfBuiltShipComponent>(shuttle) ||
               TryComp<VesselComponent>(shuttle, out var vessel) &&
               _prototypeManager.TryIndex<VesselPrototype>(vessel.VesselId, out var design) &&
               design.SelfBuild;
    }

    private bool TryGetHangarSession(EntityUid actor, [NotNullWhen(true)] out ICommonSession? session)
    {
        session = null;
        return actor.Valid && _player.TryGetSessionByEntity(actor, out session);
    }

    /// <summary>The account's stored vessels as the clients list them.</summary>
    public List<ShipyardHangarVesselEntry> GetHangarEntries(NetUserId user)
    {
        return _hangarStorage.GetVessels(user)
            .Select(vessel => new ShipyardHangarVesselEntry(
                vessel.Id,
                vessel.Name,
                GetHangarDesignName(vessel.VesselPrototypeId),
                vessel.CharacterName))
            .ToList();
    }

    /// <summary>
    /// Finishes a hangar vessel launched outside the console (Crew Setup): the fresh deeds get the stored voucher
    /// flags back, so a free ship stays unsellable, and the vessel leaves the hangar.
    /// </summary>
    public void FinishHangarLaunch(NetUserId owner, Guid vesselId, EntityUid hull)
    {
        if (!_hangarStorage.TryGetVessel(owner, vesselId, out var entry))
        {
            Log.Error($"Hangar vessel {vesselId} of {owner} was launched as {ToPrettyString(hull)} but is no longer stored.");
            return;
        }

        RestoreHangarDeed(hull, entry);
        _hangarAccess.Restore(hull, entry);
        var deeds = EntityQueryEnumerator<ShuttleDeedComponent>();
        while (deeds.MoveNext(out var deedUid, out var deed))
        {
            if (deedUid != hull && deed.ShuttleUid == hull)
                RestoreHangarDeed(deedUid, entry);
        }

        if (!_hangarStorage.Remove(owner, entry.Id))
            Log.Error($"Hangar vessel {entry.Id} of {owner} was launched but could not be removed from storage.");

        _adminLogger.Add(LogType.ShipYardUsage, LogImpact.Low,
            $"{owner} launched hangar vessel {entry.Name} ({entry.Id}) as {ToPrettyString(hull)} from crew setup");
    }

    /// <summary>
    /// What storing a vessel costs: the configured multiple of its full appraisal (market value before the
    /// sale rate), rounded up.
    /// </summary>
    public int GetHangarStoreFee(EntityUid shuttle)
    {
        var multiplier = _configManager.GetCVar(ForgeCCVars.HangarStoreFeeMultiplier);
        if (multiplier <= 0f)
            return 0;

        var fee = Math.Ceiling(GetShipAppraisal(shuttle) * (double) multiplier);
        return (int) Math.Clamp(fee, 0, int.MaxValue);
    }

    /// <summary>Logs what the stored copy comes back without, for when the owner asks where it went.</summary>
    private void LogHangarLosses(EntityUid player, EntityUid shuttle)
    {
        var lost = _hangarUsedShips.GetUnsavableAboard(shuttle);
        if (lost.Count == 0)
            return;

        var names = string.Join(", ", lost.Select(thing => ToPrettyString(thing).ToString()));
        Log.Info($"{ToPrettyString(player)} stored {ToPrettyString(shuttle)} without {lost.Count} unsavable entities: {names}");
        _adminLogger.Add(LogType.ShipYardUsage, LogImpact.Low,
            $"{ToPrettyString(player):actor} stored {ToPrettyString(shuttle)} without {lost.Count} unsavable entities: {names}");
    }

    private void RefundHangarFee(EntityUid player, int fee)
    {
        if (fee > 0 && !_bank.TryBankDeposit(player, fee, tax: false))
            Log.Error($"Could not refund the hangar fee of {fee} to {ToPrettyString(player)}.");
    }

    /// <summary>The fee for the vessel of the deed in the console's slot, null when there is none.</summary>
    private int? GetHangarStoreFeeForConsole(EntityUid console)
    {
        if (!TryComp<ShipyardConsoleComponent>(console, out var component) ||
            component.TargetIdSlot.ContainerSlot?.ContainedEntity is not { Valid: true } targetId ||
            !TryComp<ShuttleDeedComponent>(targetId, out var deed) ||
            deed.ShuttleUid is not { Valid: true } shuttle ||
            TerminatingOrDeleted(shuttle) ||
            !IsSelfBuildVessel(shuttle) ||
            HasComp<CompanyHangarShipComponent>(shuttle))
        {
            return null;
        }

        return GetHangarStoreFee(shuttle);
    }

    private void SendHangarState(EntityUid console, Enum uiKey, EntityUid actor, ICommonSession session)
    {
        TryDeliverWorkshopOrder(session.UserId); // A ship finished while the server was down, or while there was no slot.
        var entries = GetHangarEntries(session.UserId);

        _ui.ServerSendUiMessage(console,
            uiKey,
            new ShipyardHangarStateMessage(
                entries,
                GetHangarMaxSlots(session.UserId),
                CanExportHangarVessels(session.UserId),
                _configManager.GetCVar(ForgeCCVars.HangarEnabled),
                GetHangarStoreFeeForConsole(console),
                GetCompanyHangarState(console, session)),
            actor);
    }

    /// <summary>
    /// Refreshes both the regular console state (deed, appraisal) and the hangar list.
    /// </summary>
    private void RefreshHangarConsole(
        EntityUid console,
        ShipyardConsoleComponent component,
        EntityUid player,
        Enum uiKey,
        ICommonSession session,
        EntityUid targetId)
    {
        if (uiKey is ShipyardConsoleUiKey shipyardKey && TryComp<BankAccountComponent>(player, out var bank))
        {
            string? deedName = null;
            var sellValue = 0;
            if (TryComp<ShuttleDeedComponent>(targetId, out var deed) && deed.ShuttleUid is { Valid: true } shuttle)
            {
                deedName = GetFullName(deed);
                if (!deed.PurchasedWithVoucher)
                {
                    sellValue = CalculateShipSaleValue((console, component), shuttle);
                }
            }

            RefreshState(console, bank.Balance, true, deedName, sellValue, targetId, shipyardKey,
                HasComp<ShipyardVoucherComponent>(targetId));
        }

        SendHangarState(console, uiKey, player, session);
    }

    private void RestoreHangarDeed(EntityUid uid, HangarVesselEntry entry)
    {
        if (!TryComp<ShuttleDeedComponent>(uid, out var deed))
            return;

        deed.PurchasedWithVoucher = entry.PurchasedWithVoucher;
        deed.PurchaseVoucherUid = entry.PurchaseVoucherUid;
        deed.SpawnAppraisalValue = entry.SpawnAppraisalValue;
        Dirty(uid, deed);
    }

    private bool IsHangarShuttleDocked(EntityUid station, EntityUid shuttle)
    {
        if (!TryComp<Content.Shared.Station.Components.StationDataComponent>(station, out var stationData) ||
            _station.GetLargestGrid((station, stationData)) is not { } stationGrid)
        {
            return false;
        }

        var stationDocks = _docking.GetDocks(stationGrid);
        foreach (var shuttleDock in _docking.GetDocks(shuttle))
        {
            if (stationDocks.Any(stationDock => shuttleDock.Comp.DockedWith == stationDock.Owner))
                return true;
        }

        return false;
    }

    private string GetHangarDesignName(string? vesselPrototypeId)
    {
        if (vesselPrototypeId != null && _prototypeManager.TryIndex<VesselPrototype>(vesselPrototypeId, out var design))
            return design.Name;

        return Loc.GetString("shipyard-hangar-unknown-design");
    }

    /// <summary>
    /// Tells the player why the hangar refused, and logs it: the popup is gone in seconds, and a complaint about a
    /// ship that would not save comes later.
    /// </summary>
    private void HangarDeny(
        EntityUid player,
        EntityUid console,
        ShipyardConsoleComponent component,
        string message,
        params (string, object)[] args)
    {
        EntityUid? ship = null;
        if (component.TargetIdSlot.ContainerSlot?.ContainedEntity is { Valid: true } targetId &&
            TryComp<ShuttleDeedComponent>(targetId, out var deed))
        {
            ship = deed.ShuttleUid;
        }

        var details = string.Join(", ", args.Select(arg => $"{arg.Item1}={arg.Item2}"));
        Log.Info($"Hangar refused {ToPrettyString(player)} at {ToPrettyString(console)}, deed ship {ToPrettyString(ship)}: {message} ({details})");
        _adminLogger.Add(LogType.ShipYardUsage, LogImpact.Low,
            $"Hangar refused {ToPrettyString(player):actor} at {ToPrettyString(console)}, deed ship {ToPrettyString(ship)}: {message} ({details})");

        ConsolePopup(player, Loc.GetString(message, args));
        PlayDenySound(player, console, component);
    }

    public static byte[] CompressHangarYaml(string yaml)
    {
        using var output = new MemoryStream();
        using (var deflate = new DeflateStream(output, CompressionLevel.Optimal, leaveOpen: true))
        {
            var bytes = Encoding.UTF8.GetBytes(yaml);
            deflate.Write(bytes, 0, bytes.Length);
        }

        return output.ToArray();
    }

    #endregion
}
