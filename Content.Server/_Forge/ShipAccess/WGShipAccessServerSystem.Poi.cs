using Content.Server.Shuttles.Components;
using Content.Shared._WG.ShipAccess;
using Content.Shared.Shuttles.BUIStates;

namespace Content.Server._WG.ShipAccess;

/// <summary>
/// Forge: the POI capture console's Access tab. It sends the shuttle console's access messages on its own UI key;
/// the POI's grid carries a <see cref="WGShipAccessComponent"/> registered to the owning company's door managers
/// (see PoiDoorAccessSystem), so "owner" here means one of them.
/// </summary>
public sealed partial class WGShipAccessServerSystem
{
    private void InitializePoi()
    {
        Subs.BuiEvents<PoiCaptureConsoleComponent>(PoiCaptureConsoleUiKey.Key, subs =>
        {
            subs.Event<WGShipAccessSetModeMessage>(OnPoiSetMode);
            subs.Event<WGShipAccessSetLockedMessage>(OnPoiSetLocked);
            subs.Event<WGShipAccessAddPlayerMessage>(OnPoiAddPlayer);
            subs.Event<WGShipAccessRemoveMessage>(OnPoiRemove);
            subs.Event<WGShipAccessSetBuilderMessage>(OnPoiSetBuilder);
            subs.Event<WGShipAccessSetDoorRuleMessage>(OnPoiSetDoorRule);
            subs.Event<WGShipAccessSetAllDoorRulesMessage>(OnPoiSetAllDoorRules);
            subs.Event<WGShipAccessSetDoorPlayerMessage>(OnPoiSetDoorPlayer);
            subs.Event<WGShipAccessRequestCodesMessage>(OnPoiRequestCodes);
            subs.Event<WGShipAccessSetShipCodeMessage>(OnPoiSetShipCode);
            subs.Event<WGShipAccessSetDoorCodeMessage>(OnPoiSetDoorCode);
        });
    }

    /// <summary>The POI grid behind the console, when the actor manages its doors for the owning company.</summary>
    private bool TryGetPoiShip(EntityUid console, EntityUid actor, out Entity<WGShipAccessComponent> ship)
    {
        ship = default;
        if (Transform(console).GridUid is not { } grid || !TryComp<WGShipAccessComponent>(grid, out var comp))
        {
            PoiPopup(console, actor, "poi-access-not-owned");
            return false;
        }

        if (!_access.IsOwner(actor, grid))
        {
            PoiPopup(console, actor, "poi-access-not-editor");
            return false;
        }

        ship = (grid, comp);
        return true;
    }

    private bool TryGetPoiDoor(EntityUid console, Entity<WGShipAccessComponent> ship, NetEntity netDoor, EntityUid actor, out EntityUid door)
    {
        if (TryGetEntity(netDoor, out var uid) && IsRuledDoor(uid.Value) && Transform(uid.Value).GridUid == ship.Owner)
        {
            door = uid.Value;
            return true;
        }

        door = default;
        PoiPopup(console, actor, "ship-access-door-not-on-ship");
        return false;
    }

    private void PoiPopup(EntityUid console, EntityUid actor, string key)
    {
        _popup.PopupEntity(Loc.GetString(key), console, actor);
    }

    private void OnPoiSetMode(Entity<PoiCaptureConsoleComponent> console, ref WGShipAccessSetModeMessage args)
    {
        if (!TryGetPoiShip(console, args.Actor, out var ship))
            return;

        if (!SetMode(ship, args.Mode))
            PoiPopup(console, args.Actor, "ship-access-mode-unavailable");
    }

    private void OnPoiSetLocked(Entity<PoiCaptureConsoleComponent> console, ref WGShipAccessSetLockedMessage args)
    {
        if (!TryGetPoiShip(console, args.Actor, out var ship))
            return;

        if (args.Locked && !CanLock(ship))
        {
            PoiPopup(console, args.Actor, "ship-access-no-owner-key");
            return;
        }

        SetLocked(ship, args.Locked);
    }

    private void OnPoiAddPlayer(Entity<PoiCaptureConsoleComponent> console, ref WGShipAccessAddPlayerMessage args)
    {
        var actor = args.Actor;
        if (!TryGetPoiShip(console, actor, out var ship) || !TryGetEntity(args.Target, out var target))
            return;

        if (_access.TryGetHeldCard(actor, target.Value, out var held))
        {
            if (!_access.TryGetKey(held, out _))
            {
                PoiPopup(console, actor, "ship-access-add-card-no-record");
                return;
            }

            var cardName = _access.CardHolderName(held);
            if (!TryAddCard(ship, held, cardName))
            {
                PoiPopup(console, actor, "ship-access-add-already");
                return;
            }

            _popup.PopupEntity(Loc.GetString("ship-access-added", ("name", cardName)), console.Owner, actor);
            return;
        }

        if (!_transform.InRange(Transform(console.Owner).Coordinates, Transform(target.Value).Coordinates, WGShipAccessSystem.AddRange))
        {
            PoiPopup(console, actor, "ship-access-add-out-of-range");
            return;
        }

        if (!_access.TryGetCard(target.Value, out var card))
        {
            PoiPopup(console, actor, "ship-access-add-no-card");
            return;
        }

        if (!_access.TryGetKey(card, out _))
        {
            PoiPopup(console, actor, "ship-access-add-no-record");
            return;
        }

        if (!TryAddPerson(ship, target.Value))
        {
            PoiPopup(console, actor, "ship-access-add-already");
            return;
        }

        _popup.PopupEntity(Loc.GetString("ship-access-added", ("name", Name(target.Value))), console.Owner, actor);
    }

    private void OnPoiRemove(Entity<PoiCaptureConsoleComponent> console, ref WGShipAccessRemoveMessage args)
    {
        if (TryGetPoiShip(console, args.Actor, out var ship))
            RemoveEntry(ship, args.Key);
    }

    private void OnPoiSetBuilder(Entity<PoiCaptureConsoleComponent> console, ref WGShipAccessSetBuilderMessage args)
    {
        if (TryGetPoiShip(console, args.Actor, out var ship))
            SetBuilder(ship, args.Key, args.Builder);
    }

    private void OnPoiSetDoorRule(Entity<PoiCaptureConsoleComponent> console, ref WGShipAccessSetDoorRuleMessage args)
    {
        if (!TryGetPoiShip(console, args.Actor, out var ship) || !TryGetPoiDoor(console, ship, args.Door, args.Actor, out var door))
            return;

        if (args.Rule == WGDoorAccessRule.Crew && ship.Comp.CrewId == null)
        {
            PoiPopup(console, args.Actor, "ship-access-no-crew");
            return;
        }

        if (SetDoorRule(ship, door, args.Rule) && args.Rule == WGDoorAccessRule.Sealed
            && (!_door.IsBolted(door) || Comp<WGDoorAccessRuleComponent>(door).SealPending))
            PoiPopup(console, args.Actor, "ship-access-seal-pending");
    }

    private void OnPoiSetAllDoorRules(Entity<PoiCaptureConsoleComponent> console, ref WGShipAccessSetAllDoorRulesMessage args)
    {
        if (!TryGetPoiShip(console, args.Actor, out var ship))
            return;

        if (args.Rule == WGDoorAccessRule.Crew && ship.Comp.CrewId == null)
        {
            PoiPopup(console, args.Actor, "ship-access-no-crew");
            return;
        }

        var changed = SetAllDoorRules(ship, args.Rule);
        _popup.PopupEntity(Loc.GetString("ship-access-all-doors-set", ("count", changed)), console.Owner, args.Actor);
    }

    private void OnPoiSetDoorPlayer(Entity<PoiCaptureConsoleComponent> console, ref WGShipAccessSetDoorPlayerMessage args)
    {
        if (TryGetPoiShip(console, args.Actor, out var ship) && TryGetPoiDoor(console, ship, args.Door, args.Actor, out var door))
            SetDoorPlayer(ship, door, args.Key, args.Listed);
    }

    private void OnPoiRequestCodes(Entity<PoiCaptureConsoleComponent> console, ref WGShipAccessRequestCodesMessage args)
    {
        if (TryGetPoiShip(console, args.Actor, out var ship) && _player.TryGetSessionByEntity(args.Actor, out var session))
            SendCodes(ship, session);
    }

    private void OnPoiSetShipCode(Entity<PoiCaptureConsoleComponent> console, ref WGShipAccessSetShipCodeMessage args)
    {
        if (!TryGetPoiShip(console, args.Actor, out var ship))
            return;

        if (args.Code != null && !WGShipAccessSystem.IsValidCode(args.Code))
        {
            PoiPopup(console, args.Actor, "ship-access-code-invalid");
            return;
        }

        SetShipCode(ship, args.Code);
        if (_player.TryGetSessionByEntity(args.Actor, out var session))
            SendCodes(ship, session);
    }

    private void OnPoiSetDoorCode(Entity<PoiCaptureConsoleComponent> console, ref WGShipAccessSetDoorCodeMessage args)
    {
        if (!TryGetPoiShip(console, args.Actor, out var ship) || !TryGetPoiDoor(console, ship, args.Door, args.Actor, out var door))
            return;

        if (args.Code != null && !WGShipAccessSystem.IsValidCode(args.Code))
        {
            PoiPopup(console, args.Actor, "ship-access-code-invalid");
            return;
        }

        SetDoorCode(ship, door, args.Code);
        if (_player.TryGetSessionByEntity(args.Actor, out var session))
            SendCodes(ship, session);
    }

    /// <summary>
    /// Forge: hands a captured POI's doors to its company: registered to <paramref name="editors"/>, who manage it from
    /// the capture console, with every member's card on the company list. Called every couple of seconds; it only
    /// touches the component when something changed.
    /// </summary>
    public void SyncPoiOwner(EntityUid grid, string companyId, string companyName, IReadOnlyCollection<Robust.Shared.Network.NetUserId> editors, IEnumerable<WGShipAccessKey> memberKeys)
    {
        if (!TryComp<WGShipAccessComponent>(grid, out var comp))
        {
            var created = SetupRegisteredShip(grid, companyName, editors);
            SetCompany(created, PoiCompanyLink(companyId), companyName, memberKeys);
            SetMode(created, WGShipAccessMode.Company);
            return;
        }

        var ship = new Entity<WGShipAccessComponent>(grid, comp);
        var changed = comp.OwnerUsers.Count != editors.Count;
        if (!changed)
        {
            foreach (var user in editors)
            {
                if (comp.OwnerUsers.Contains(user))
                    continue;
                changed = true;
                break;
            }
        }

        if (changed)
        {
            comp.OwnerUsers.Clear();
            comp.OwnerUsers.AddRange(editors);
            Dirty(ship);
            RefreshShip(ship);
            TryLockWhenKeyed(ship);
        }

        SetCompany(ship, PoiCompanyLink(companyId), companyName, memberKeys);
    }

    /// <summary>A stable stand-in for the WG player-company id, so Company mode knows a company is linked.</summary>
    private static int PoiCompanyLink(string companyId)
    {
        unchecked
        {
            var hash = (int) 2166136261;
            foreach (var c in companyId)
                hash = (hash ^ c) * 16777619;
            return hash;
        }
    }
}
