using System.Linq;
using Content.Shared._WF.Contracts;
using Content.Shared.Database;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;

namespace Content.Server._WF.Contracts;

/// <summary>Pickup terminals for remote courier contracts: listing pending cargo, claiming it and falling back if a terminal is lost.</summary>
public sealed partial class WFContractSystem
{
    [Dependency] private Content.Server._Forge.Contracts.DockPickupConsoleSystem _dockPickup = default!; // Forge-Change

    private void InitializePickup()
    {
        SubscribeLocalEvent<WFContractPickupConsoleComponent, BoundUIOpenedEvent>(OnPickupOpened);
        SubscribeLocalEvent<WFContractPickupConsoleComponent, WFContractPickupRefreshMessage>(OnPickupRefresh);
        SubscribeLocalEvent<WFContractPickupConsoleComponent, WFContractPickupClaimMessage>(OnPickupClaim);
        SubscribeLocalEvent<WFContractPickupConsoleComponent, ComponentShutdown>(OnPickupConsoleShutdown);
    }

    private void OnPickupOpened(Entity<WFContractPickupConsoleComponent> ent, ref BoundUIOpenedEvent args)
    {
        if (HolderOf(args.Actor) is { } holder)
            PayOwed(holder);

        SendPickup(ent, args.Actor);
    }

    private void OnPickupRefresh(Entity<WFContractPickupConsoleComponent> ent, ref WFContractPickupRefreshMessage args)
    {
        SendPickup(ent, args.Actor);
    }

    private void OnPickupClaim(Entity<WFContractPickupConsoleComponent> ent, ref WFContractPickupClaimMessage args)
    {
        if (TryClaimPickup(args.Actor, args.Id, ent) is { } error)
        {
            _popup.PopupEntity(error, ent, args.Actor);
            SendPickup(ent, args.Actor);
            return;
        }

        _popup.PopupEntity(Loc.GetString("wf-contract-pickup-claimed"), ent, args.Actor);
        SendPickup(ent, args.Actor);
    }

    private void OnPickupConsoleShutdown(Entity<WFContractPickupConsoleComponent> ent, ref ComponentShutdown args)
    {
        if (_contracts.Count == 0)
            return;

        foreach (var contract in _contracts.Values.ToList())
        {
            if (contract.Status != WFContractStatus.Active || !contract.PendingPickup)
                continue;

            if (contract.Origin is not { } origin || TerminatingOrDeleted(origin) || !HasPickupConsole(origin, excluding: ent))
                FallbackPickupFromLostConsole(contract);
        }
    }

    /// <summary>Whether a station currently has at least one live pickup console.</summary>
    public bool HasPickupConsole(EntityUid station, EntityUid? excluding = null)
    {
        var query = EntityQueryEnumerator<WFContractPickupConsoleComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out var xform))
        {
            if (uid == excluding || TerminatingOrDeleted(uid))
                continue;

            if (_station.GetOwningStation(uid, xform) == station)
                return true;
        }

        return false;
    }

    /// <summary>World coordinates of a station's pickup console, preferring the one closest to the station's centre.</summary>
    public MapCoordinates? PickupConsolePosition(EntityUid station)
    {
        var centre = _station.GetLargestGrid(station) is { } main && TryComp<MapGridComponent>(main, out var mainGrid)
            ? _transform.GetWorldMatrix(main).TransformBox(mainGrid.LocalAABB).Center
            : System.Numerics.Vector2.Zero;
        var bestDist = float.MaxValue;
        MapCoordinates? best = null;

        var query = EntityQueryEnumerator<WFContractPickupConsoleComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out var xform))
        {
            if (TerminatingOrDeleted(uid) || _station.GetOwningStation(uid, xform) != station)
                continue;

            var coords = _transform.GetMapCoordinates(uid, xform);
            var dist = (coords.Position - centre).LengthSquared();
            if (dist >= bestDist)
                continue;

            bestDist = dist;
            best = coords;
        }

        return best;
    }

    /// <summary>Pending courier contracts that the viewer's crew can claim at this pickup console.</summary>
    public WFContractPickupState PickupState(EntityUid console, EntityUid viewer)
    {
        var station = _station.GetOwningStation(console);
        var holder = HolderOf(viewer);
        var state = new WFContractPickupState
        {
            StationName = StationName(station),
            CanHold = holder != null,
        };

        if (holder is not { } who || station == null)
            return state;

        foreach (var contract in ActiveForCrew(who.User).OrderBy(c => c.Deadline))
        {
            if (!contract.PendingPickup || contract.Origin != station)
                continue;

            var proto = _proto.Index(contract.Prototype);
            if (proto.Objective is not WFContractCourier courier)
                continue;

            var contractor = _proto.Index(proto.Contractor);
            var packageName = _proto.TryIndex(courier.Package, out var pkgProto) ? pkgProto.Name : courier.Package.Id;
            var mine = contract.User == who.User && contract.Character == who.Character;
            state.Contracts.Add(new WFContractPickupEntry
            {
                Id = contract.Id,
                Title = Title(contract),
                Contractor = Loc.GetString(contractor.Name),
                ContractorColor = contractor.Color,
                Destination = StationName(contract.Destination),
                PackageName = packageName,
                Count = contract.Count,
                Deadline = contract.Deadline,
                Holder = mine ? null : contract.Character,
            });
        }

        return state;
    }

    /// <summary>Claims and spawns all pending cargo for a contract at a pickup console. Returns an error message, or null on success.</summary>
    public string? TryClaimPickup(EntityUid mob, int id, EntityUid console)
    {
        if (HolderOf(mob) is not { } holder)
            return Loc.GetString("wf-contract-locked-no-character");

        if (TerminatingOrDeleted(console) || !HasComp<WFContractPickupConsoleComponent>(console)
            || _station.GetOwningStation(console) is not { } station)
            return Loc.GetString("wf-contract-pickup-error-unavailable");

        if (!_contracts.TryGetValue(id, out var contract) || contract.Status != WFContractStatus.Active
            || !contract.PendingPickup || contract.Origin != station
            || contract.User is not { } contractUser || !_crews.CrewMembers(contractUser).Contains(holder.User)
            || _proto.Index(contract.Prototype).Objective is not WFContractCourier courier)
            return Loc.GetString("wf-contract-pickup-error-gone");

        if (!TrySpawnCourierCargo(contract, courier, () => ConsoleDrop(console)))
            return Loc.GetString("wf-contract-pickup-error-space");

        contract.PendingPickup = false;
        _dirty = true;
        _adminLog.Add(LogType.Action, LogImpact.Low,
            $"{ToPrettyString(mob):player} claimed cargo for contract #{contract.Id} {contract.Prototype} ({contract.Count}) at {StationName(station)}");
        return null;
    }

    /// <summary>Falls back to Anchor(origin) when a station loses its last pickup console before cargo was claimed, or voids the contract if no floor is available.</summary>
    private void FallbackPickupFromLostConsole(WFContract contract)
    {
        if (!contract.PendingPickup || contract.Status != WFContractStatus.Active)
            return;

        if (contract.Origin is { } origin && !TerminatingOrDeleted(origin)
            && _proto.Index(contract.Prototype).Objective is WFContractCourier courier
            && TrySpawnCourierCargo(contract, courier, () => Anchor(origin)))
        {
            contract.PendingPickup = false;
            _dirty = true;
            if (contract.User is { } user)
            {
                Tell(new WFContractHolder(user, contract.Character), Loc.GetString("wf-contract-pickup-fallback",
                    ("title", Title(contract)), ("origin", StationName(origin))));
            }

            return;
        }

        contract.PendingPickup = false;
        Void(contract, "wf-contract-reason-pickup-unavailable");
    }

    private void SendPickup(EntityUid console, EntityUid actor)
    {
        _ui.ServerSendUiMessage(console, WFContractPickupUiKey.Key, new WFContractPickupStateMessage(PickupState(console, actor)), actor);
    }

    private void PushPickupAll()
    {
        var consoles = EntityQueryEnumerator<WFContractPickupConsoleComponent>();
        while (consoles.MoveNext(out var console, out _))
        {
            foreach (var actor in _ui.GetActors(console, WFContractPickupUiKey.Key).ToList())
            {
                SendPickup(console, actor);
            }
        }
    }
}
