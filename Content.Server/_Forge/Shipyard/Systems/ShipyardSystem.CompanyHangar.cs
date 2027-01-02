using System.Linq;
using Content.Server._Forge.Shipyard.Hangar;
using Content.Server._Forge.ShipWorkshop;
using Content.Server._Mono.Shipyard;
using Content.Server._NF.Shipyard.Components;
using Content.Server.Research.Systems;
using Content.Server.Station.Components;
using Content.Shared._Forge.CCVars;
using Content.Shared._Forge.Company;
using Content.Shared._Forge.Shipyard.Hangar;
using Content.Shared._Mono.Company;
using Content.Shared._Mono.Ships.Components;
using Content.Shared._NF.Bank;
using Content.Shared._NF.Shipyard.Components;
using Content.Shared._NF.Shipyard.Prototypes;
using Content.Shared.Database;
using Content.Shared.Mobs.Components;
using Content.Shared.Shuttles.Components;
using Content.Shared.Station.Components;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server._NF.Shipyard.Systems;

/// <summary>
/// Forge: the hangar of a large company. It takes only hulls its members built themselves, on a bare hull from
/// the shipyard or from scratch; storing is paid
/// from the company treasury, and a hull taken out stays company property. Needs the "order ships" right.
/// </summary>
public sealed partial class ShipyardSystem
{
    /// <summary>Companies with a store waiting on the treasury, so two cannot take the last slot.</summary>
    private readonly HashSet<string> _companyHangarBusy = new();

    private void InitializeCompanyHangar()
    {
        SubscribeLocalEvent<ShipyardConsoleComponent, ShipyardCompanyHangarStoreMessage>(OnCompanyHangarStore);
        SubscribeLocalEvent<ShipyardConsoleComponent, ShipyardCompanyHangarRetrieveMessage>(OnCompanyHangarRetrieve);
    }

    /// <summary>The large company whose hangar the player's selected character manages.</summary>
    private bool TryGetHangarCompany(ICommonSession session, out ProtoId<CompanyPrototype> company)
    {
        company = default;
        if (!_configManager.GetCVar(ForgeCCVars.HangarEnabled) ||
            !_companyTreasury.TryGetCharacterContext(session.UserId, out var slot, out _) ||
            _companyTreasury.GetMemberForCharacter(session.UserId, slot) is not { } member ||
            !CompanyRanks.HasRanks(_prototypeManager, member.Company) ||
            !_companyTreasury.HasPermission(session, member.Company, CompanyPermission.OrderShips))
        {
            return false;
        }

        company = member.Company;
        return true;
    }

    /// <summary>
    /// A hull the company may take in from this player: docked here, and either already the company's, the
    /// player's own self-built ship, or one assembled from scratch (no design, deed or owner).
    /// </summary>
    private bool IsCompanyHull(EntityUid station, EntityUid hull, string company, NetUserId user)
    {
        if (TerminatingOrDeleted(hull) ||
            !HasComp<ShuttleComponent>(hull) ||
            !IsHangarShuttleDocked(station, hull))
        {
            return false;
        }

        if (TryComp<CompanyHangarShipComponent>(hull, out var kept))
            return kept.CompanyId == company;

        // A bought bare hull, built up: only its owner may hand it over.
        if (HasComp<VesselComponent>(hull) || HasComp<ForgeSelfBuiltShipComponent>(hull))
        {
            return IsSelfBuildVessel(hull) &&
                   (!TryComp<ShipOwnershipComponent>(hull, out var ownership) || ownership.OwnerUserId == user);
        }

        return _station.GetOwningStation(hull) == null &&
               !HasComp<BecomesStationComponent>(hull) &&
               !HasComp<ShuttleDeedComponent>(hull) &&
               !HasComp<ShipOwnershipComponent>(hull);
    }

    private List<EntityUid> GetCompanyHulls(EntityUid station, string company, NetUserId user)
    {
        if (!TryComp<StationDataComponent>(station, out var data) ||
            _station.GetLargestGrid((station, data)) is not { } stationGrid)
        {
            return new List<EntityUid>();
        }

        return _docking.GetDocks(stationGrid)
            .Select(dock => dock.Comp.DockedWith is { } other ? Transform(other).GridUid : null)
            .OfType<EntityUid>()
            .Distinct()
            .Where(hull => hull != stationGrid && IsCompanyHull(station, hull, company, user))
            .ToList();
    }

    private int GetCompanyStoreFee(EntityUid hull, ProtoId<CompanyPrototype> company)
    {
        var fee = Math.Ceiling(GetShipAppraisal(hull) * _companyTreasury.HangarFeeMultiplier(company));
        return (int) Math.Clamp(fee, 0, int.MaxValue);
    }

    private CompanyHangarState? GetCompanyHangarState(EntityUid console, ICommonSession session)
    {
        if (!TryGetHangarCompany(session, out var company) || !_prototypeManager.TryIndex(company, out var prototype))
            return null;

        var vessels = _hangarStorage.GetCompanyVessels(company.Id)
            .Select(vessel => new ShipyardHangarVesselEntry(
                vessel.Id,
                vessel.Name,
                Loc.GetString("company-hangar-design"),
                vessel.CharacterName))
            .ToList();

        var hulls = new List<CompanyHangarHull>();
        if (_station.GetOwningStation(console) is { } station)
        {
            foreach (var hull in GetCompanyHulls(station, company.Id, session.UserId))
            {
                hulls.Add(new CompanyHangarHull(GetNetEntity(hull), Name(hull), GetCompanyStoreFee(hull, company)));
            }
        }

        return new CompanyHangarState(prototype.Name, vessels, _companyTreasury.HangarSlots(company), hulls);
    }

    private async void OnCompanyHangarStore(EntityUid uid, ShipyardConsoleComponent component, ShipyardCompanyHangarStoreMessage args)
    {
        // async void: an exception here would otherwise vanish without a log line.
        try
        {
            var player = args.Actor;
            var uiKey = args.UiKey;
            var name = args.Name;
            if (!TryGetHangarSession(player, out var session) ||
                !TryGetHangarCompany(session, out var company) ||
                !TryGetEntity(args.Hull, out var target) ||
                !_companyHangarBusy.Add(company.Id))
            {
                return;
            }

            var hull = target.Value;
            try
            {
                if (!CanStoreCompanyHull(uid, component, player, hull, company))
                    return;

                var fee = GetCompanyStoreFee(hull, company);
                if (fee > 0 && !await _companyTreasury.TryWithdrawBank(company, fee, session.UserId))
                {
                    HangarDeny(player, uid, component, "company-hangar-no-funds",
                        ("cost", BankSystemExtensions.ToSpesoString(fee)));
                    return;
                }

                // The ship may have left, or someone stepped aboard, while the treasury was being charged.
                if (!TerminatingOrDeleted(uid) &&
                    CanStoreCompanyHull(uid, component, player, hull, company) &&
                    TryStoreCompanyHull(player, hull, company, name))
                {
                    ConsolePopup(player, Loc.GetString("company-hangar-stored",
                        ("cost", BankSystemExtensions.ToSpesoString(fee))));
                    PlayConfirmSound(player, uid, component);
                    SendHangarState(uid, uiKey, player, session);
                    await _companyTreasury.AddLog(company, CompanyLogType.TreasurySpent,
                        $"Stored a ship in the hangar for {fee}", session.UserId);
                    return;
                }

                if (fee > 0 && !await _companyTreasury.TryDepositBank(company, fee, session.UserId))
                    Log.Error($"Could not refund the company hangar fee of {fee} to {company}.");
            }
            finally
            {
                _companyHangarBusy.Remove(company.Id);
            }
        }
        catch (Exception e)
        {
            Log.Error($"Storing a ship in a company hangar failed: {e}");
        }
    }

    /// <summary>Pops up the reason when the hull cannot go in.</summary>
    private bool CanStoreCompanyHull(
        EntityUid console,
        ShipyardConsoleComponent component,
        EntityUid player,
        EntityUid hull,
        ProtoId<CompanyPrototype> company)
    {
        if (_station.GetOwningStation(console) is not { } station ||
            !TryGetHangarSession(player, out var session) ||
            !IsCompanyHull(station, hull, company.Id, session.UserId))
        {
            HangarDeny(player, console, component, "company-hangar-wrong-hull");
            return false;
        }

        var max = _companyTreasury.HangarSlots(company);
        if (_hangarStorage.GetCompanyVessels(company.Id).Count >= max)
        {
            HangarDeny(player, console, component, "shipyard-hangar-slots-full", ("max", max));
            return false;
        }

        var organic = FoundOrganics(hull, GetEntityQuery<MobStateComponent>(), GetEntityQuery<TransformComponent>());
        if (organic != null)
        {
            HangarDeny(player, console, component, "shipyard-console-sale-organic-aboard", ("name", organic));
            return false;
        }

        var souls = _hangarUsedShips.GetSoulsAboard(hull);
        if (souls.Count > 0)
        {
            HangarDeny(player, console, component, "shipyard-hangar-soul-aboard", ("things", string.Join(", ", souls.Select(thing => Name(thing)).Distinct().Take(5))));
            return false;
        }

        return true;
    }

    private bool TryStoreCompanyHull(EntityUid player, EntityUid hull, ProtoId<CompanyPrototype> company, string name)
    {
        name = name.Trim();
        if (name.Length == 0)
            name = Name(hull);
        if (name.Length > ShipyardCompanyHangarStoreMessage.MaxNameLength)
            name = name[..ShipyardCompanyHangarStoreMessage.MaxNameLength];

        // R&D does not carry over between rounds, same as in the account hangar.
        var research = EntityManager.System<ResearchSystem>();
        var researchSnapshot = research.ResetGridResearch(hull);
        var wasKept = HasComp<CompanyHangarShipComponent>(hull);
        EnsureComp<CompanyHangarShipComponent>(hull).CompanyId = company.Id;

        _docking.UndockDocks(hull);
        var entry = new HangarVesselEntry
        {
            Id = Guid.NewGuid(),
            Name = name,
            VesselPrototypeId = TryComp<VesselComponent>(hull, out var vessel) ? vessel.VesselId.Id : null,
            CharacterName = Name(player),
            StoredAt = DateTime.UtcNow,
            Trusted = _hangarAccess.Capture(hull),
            Locked = _hangarAccess.CaptureLock(hull),
        };

        if (!TrySaveShip(hull, out var gridYaml) || !_hangarStorage.TryStoreCompany(company.Id, entry, gridYaml))
        {
            research.RestoreGridResearch(researchSnapshot);
            if (!wasKept)
                RemComp<CompanyHangarShipComponent>(hull);
            ConsolePopup(player, Loc.GetString("shipyard-hangar-save-failed"));
            return false;
        }

        LogHangarLosses(player, hull);

        // Cards that still name the deleted hull would block their owners' next ship.
        var stale = new List<EntityUid>();
        var deeds = EntityQueryEnumerator<ShuttleDeedComponent>();
        while (deeds.MoveNext(out var deedUid, out var deed))
        {
            if (deedUid != hull && deed.ShuttleUid == hull)
                stale.Add(deedUid);
        }

        foreach (var card in stale)
        {
            RemComp<ShuttleDeedComponent>(card);
        }

        _adminLogger.Add(LogType.ShipYardUsage, LogImpact.Low,
            $"{ToPrettyString(player):actor} stored {name} ({ToPrettyString(hull)}) into the hangar of {company} as {entry.Id}");

        if (_station.GetOwningStation(hull) is { Valid: true } hullStation)
            _station.DeleteStation(hullStation);

        QueueDel(hull);
        _shuttleRecordsSystem.RefreshStateForAll(true);
        return true;
    }

    private void OnCompanyHangarRetrieve(EntityUid uid, ShipyardConsoleComponent component, ShipyardCompanyHangarRetrieveMessage args)
    {
        var player = args.Actor;
        if (!TryGetHangarSession(player, out var session) || !TryGetHangarCompany(session, out var company))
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

        var entry = _hangarStorage.GetCompanyVessels(company.Id).FirstOrDefault(v => v.Id == args.VesselId);
        if (entry == null)
        {
            HangarDeny(player, uid, component, "shipyard-hangar-not-found");
            SendHangarState(uid, args.UiKey, player, session);
            return;
        }

        if (_station.GetOwningStation(uid) is not { Valid: true } station ||
            !_hangarStorage.TryReadCompanyGrid(company.Id, entry.Id, out var gridYaml) ||
            !TryAddSavedShip(gridYaml, out var loaded))
        {
            HangarDeny(player, uid, component, "shipyard-hangar-load-failed");
            return;
        }

        var hull = loaded.Value;
        StripForResale(hull, sameOwner: true);
        if (IsSelfBuildVessel(hull))
            _hangarShipWeapons.RemoveLockedWeapons(hull);
        _hangarReinit.ReinitLoadedShip(hull);
        _roundPersistence.CleanShip(hull);

        if (HasComp<ShuttleDeedComponent>(targetId))
            RemComp<ShuttleDeedComponent>(targetId);

        VesselPrototype? design = null;
        if (entry.VesselPrototypeId != null)
            _prototypeManager.TryIndex(entry.VesselPrototypeId, out design);

        if (!TryDockLoadedShuttle(station, hull) ||
            !TryAssignDeed(hull, targetId, session, design, entry.Name))
        {
            QueueDel(hull);
            RemComp<ShuttleDeedComponent>(targetId);
            HangarDeny(player, uid, component, "shipyard-hangar-load-failed");
            return;
        }

        EnsureComp<CompanyHangarShipComponent>(hull).CompanyId = company.Id;
        var owner = EnsureComp<CompanyComponent>(hull);
        owner.CompanyName = company.Id;
        Dirty(hull, owner);
        _hangarAccess.Restore(hull, entry);

        if (!_hangarStorage.RemoveCompany(company.Id, entry.Id, session.UserId))
            Log.Error($"Company hangar vessel {entry.Id} of {company} was deployed but could not be removed from storage.");

        _adminLogger.Add(LogType.ShipYardUsage, LogImpact.Low,
            $"{ToPrettyString(player):actor} deployed {entry.Name} ({entry.Id}) from the hangar of {company} as {ToPrettyString(hull)}");

        EntityManager.System<ShipyardDirectionSystem>().SendShipDirectionMessage(player, hull);
        ConsolePopup(player, Loc.GetString("shipyard-hangar-retrieved", ("name", entry.Name)));
        PlayConfirmSound(player, uid, component);
        RefreshHangarConsole(uid, component, player, args.UiKey, session, targetId);
    }
}
