using System.Numerics;
using Content.Server._Forge.LivingNpc.Components;
using Content.Shared._Forge.LivingNpc.Components;
using Content.Shared.Access.Components;
using Content.Shared.CriminalRecords;
using Content.Shared.Cuffs.Components;
using Content.Shared.DeviceLinking;
using Content.Shared.DeviceLinking.Components;
using Content.Shared.Doors.Components;
using Content.Shared.Movement.Pulling.Components;
using Content.Shared.Security;

namespace Content.Server._Forge.LivingNpc;

public sealed partial class LivingNpcArrestSystem
{
    /// <summary>The nearest free cell with a timer the officer has not found blocked yet.</summary>
    private EntityUid? PickCell(EntityUid uid, LivingNpcComponent npc, LivingNpcSecurityComponent security)
    {
        EntityUid? best = null;
        var bestDistance = security.CellRange;
        var query = EntityQueryEnumerator<LivingNpcCellComponent>();
        while (query.MoveNext(out var cellUid, out var cell))
        {
            if (cell.Group != null && cell.Group != npc.Group || security.BlockedCells.Contains(cellUid)
                || !_movement.SameGrid(uid, cellUid))
                continue;

            var distance = _movement.Distance(uid, cellUid);
            if (distance >= bestDistance
                || IsTaken(uid, cellUid)
                || FindTimer((cellUid, cell)) is not { } timer
                || _timers.IsRunning(timer))
                continue;

            best = cellUid;
            bestDistance = distance;
        }

        return best;
    }

    /// <summary>Whether someone sits there or another officer is on the way to it.</summary>
    private bool IsTaken(EntityUid officer, EntityUid cell)
    {
        var prisoners = EntityQueryEnumerator<LivingNpcPrisonerComponent>();
        while (prisoners.MoveNext(out var prisoner))
        {
            if (prisoner.Cell == cell)
                return true;
        }

        var officers = EntityQueryEnumerator<LivingNpcSecurityComponent>();
        while (officers.MoveNext(out var other, out var security))
        {
            if (other != officer && security.OnDuty && security.Cell == cell)
                return true;
        }

        return false;
    }

    private Entity<SignalTimerComponent>? FindTimer(Entity<LivingNpcCellComponent> cell)
    {
        _nearbyTimers.Clear();
        _lookup.GetEntitiesInRange(Transform(cell).Coordinates, cell.Comp.TimerRange, _nearbyTimers);

        Entity<SignalTimerComponent>? best = null;
        var bestDistance = float.MaxValue;
        foreach (var timer in _nearbyTimers)
        {
            var distance = _movement.Distance(cell, timer);
            if (distance >= bestDistance)
                continue;

            best = timer;
            bestDistance = distance;
        }

        return best;
    }

    /// <summary>Puts the suspect into the cell, starts the timer and tells them what for and for how long.</summary>
    private void Jail(EntityUid uid, LivingNpcComponent npc, LivingNpcSecurityComponent security, EntityUid suspect, EntityUid cell)
    {
        if (!TryComp<LivingNpcCellComponent>(cell, out var cellComp) || FindTimer((cell, cellComp)) is not { } timer)
        {
            security.BlockedCells.Add(cell);
            security.Cell = null;
            return;
        }

        if (TryComp<PullableComponent>(suspect, out var pullable))
            _pulling.TryStopPull(suspect, pullable);

        // Someone in tow trails a step behind, which may be right in the doorway.
        _transform.SetCoordinates(suspect, Transform(cell).Coordinates);

        var sentence = security.Resisted ? security.Sentence + security.ResistPenalty : security.Sentence;
        _timers.Configure(timer, sentence, Loc.GetString("living-npc-arrest-timer-label"));
        _timers.StartTimer(timer);
        security.JailedAt = _timing.CurTime;

        var prisoner = EnsureComp<LivingNpcPrisonerComponent>(suspect);
        prisoner.Cell = cell;
        prisoner.Timer = timer;
        prisoner.Reason = security.Reason;
        prisoner.Record = security.Record;
        prisoner.TakenAt = security.TakenAt;

        Detain(uid, security, suspect);
        Say(uid, npc, security, LivingNpcSpeechKind.ArrestSentence, timer.Comp.Delay);
    }

    /// <summary>The cell is shut: takes the cuffs back and leaves.</summary>
    private void FinishJailing(EntityUid uid, LivingNpcComponent npc, LivingNpcSecurityComponent security, EntityUid suspect, EntityUid cell)
    {
        if (!TryComp<CuffableComponent>(suspect, out var cuffable) || cuffable.CuffedHandCount == 0)
        {
            // Being next to the prisoner is not the arrival Leave looks for.
            _movement.Stop(uid);
            _stun.TryParalyze(suspect, security.ReleaseStun, true);
            security.LeaveBy = _timing.CurTime + security.LeaveTime;
            Leave(uid, npc, security, security.LeaveBy.Value);
            return;
        }

        if (_movement.Distance(uid, suspect) > CuffRange)
        {
            _movement.MoveToEntity(uid, suspect, CuffRange * 0.9f);
            return;
        }

        _movement.Stop(uid);
        Face(uid, suspect);
        _gear.Stow(uid);

        // Free hands and an open door are an invitation.
        if (!ShutDoors(uid, cell, false) && _timing.CurTime < security.JailedAt + security.ShutPatience)
            return;

        _stun.TryParalyze(suspect, security.ReleaseStun, true);
        _cuffs.TryUncuff(suspect, uid, cuffable: cuffable);
    }

    /// <summary>Walks back to where the suspect was picked up, rather than wandering about in a locked cell.</summary>
    private void Leave(EntityUid uid, LivingNpcComponent npc, LivingNpcSecurityComponent security, TimeSpan leaveBy)
    {
        var shut = true;
        if (security.Suspect is { } suspect
            && !TerminatingOrDeleted(suspect)
            && security.Cell is { } cell
            && TryComp<LivingNpcCellComponent>(cell, out var cellComp))
        {
            if (SlippedOut(security, suspect, (cell, cellComp)))
            {
                Chase(uid, npc, security, suspect);
                return;
            }

            shut = ShutDoors(uid, cell, true);
        }

        // On guard outside until the door is shut.
        if (!shut && _timing.CurTime < leaveBy && _movement.Arrived(uid))
            return;

        if (_timing.CurTime >= leaveBy
            || security.TakenAt is not { } back
            || !back.IsValid(EntityManager)
            || _movement.Arrived(uid)
            || _movement.NoPath(uid))
        {
            End(uid, security);
            return;
        }

        _movement.MoveTo(uid, back);
    }

    /// <summary>
    /// Whether the prisoner got out, or is on the way through an open door, while the officer is still around to see it.
    /// </summary>
    private bool SlippedOut(LivingNpcSecurityComponent security, EntityUid suspect, Entity<LivingNpcCellComponent> cell)
    {
        // Somebody else leads them.
        if (CompOrNull<PullableComponent>(suspect)?.BeingPulled == true)
            return false;

        // Either the escape was written down already, or people let them go.
        if (!HasComp<LivingNpcPrisonerComponent>(suspect))
            return IsOut(suspect, cell) && (security.Record == null || TryGetWanted(suspect, out _, out _));

        return IsOut(suspect, cell) || InDoorway(suspect, cell);
    }

    /// <summary>Whether they are beyond the cell's door, open or not.</summary>
    private bool IsOut(EntityUid prisoner, Entity<LivingNpcCellComponent> cell)
    {
        return !_movement.InRange(prisoner, cell, cell.Comp.Radius) || PastDoor(prisoner, cell, 0.6f, out _);
    }

    /// <summary>Whether they are stepping out through a door that is not shut.</summary>
    private bool InDoorway(EntityUid prisoner, Entity<LivingNpcCellComponent> cell)
    {
        return PastDoor(prisoner, cell, -0.5f, out var door) && door.Comp.State != DoorState.Closed;
    }

    /// <summary>Whether they are further towards the way out than the door is, give or take a margin.</summary>
    private bool PastDoor(EntityUid prisoner, Entity<LivingNpcCellComponent> cell, float margin, out Entity<DoorComponent> door)
    {
        door = default;
        // The nearest one is the cell's own, should the timer work others as well.
        var doorDistance = float.MaxValue;
        FindDoors(cell);
        foreach (var candidate in _cellDoors)
        {
            var distance = _movement.Distance(cell, candidate);
            if (distance >= doorDistance)
                continue;

            door = candidate;
            doorDistance = distance;
        }

        if (doorDistance is < 0.1f or float.MaxValue)
            return false;

        var origin = _transform.GetWorldPosition(cell);
        var way = (_transform.GetWorldPosition(door) - origin) / doorDistance;
        return Vector2.Dot(_transform.GetWorldPosition(prisoner) - origin, way) > doorDistance + margin;
    }

    /// <summary>Goes after a prisoner who slipped out, with the stun gun and no more words.</summary>
    private void Chase(EntityUid uid, LivingNpcComponent npc, LivingNpcSecurityComponent security, EntityUid suspect)
    {
        var reason = EscapeReason(security.Reason);
        if (TryComp<LivingNpcPrisonerComponent>(suspect, out var prisoner))
            Escape((suspect, prisoner));

        _movement.Stop(uid);
        Take(uid, security, suspect);
        security.Reason = reason;
        security.Fled = true;
        Say(uid, npc, security, LivingNpcSpeechKind.ArrestFlee);
        Subdue(uid, npc, security, suspect);
    }

    /// <summary>
    /// Shuts the doors of a cell, on the way out only those the officer is already past. True when none is left open.
    /// </summary>
    private bool ShutDoors(EntityUid uid, EntityUid cell, bool leaving)
    {
        if (!TryComp<LivingNpcCellComponent>(cell, out var cellComp))
            return true;

        FindDoors((cell, cellComp));
        var shut = true;
        foreach (var door in _cellDoors)
        {
            if (door.Comp.State == DoorState.Closed)
                continue;

            shut = false;
            var past = _movement.Distance(uid, door) > 1f
                       && _movement.Distance(uid, cell) > _movement.Distance(door, cell);
            if (door.Comp.State == DoorState.Open && (!leaving || past))
                _doors.TryClose(door, door.Comp, uid);
        }

        return shut;
    }

    /// <summary>The doors the cell's timer works, or the nearest one when it is linked to none.</summary>
    private void FindDoors(Entity<LivingNpcCellComponent> cell)
    {
        _cellDoors.Clear();
        if (FindTimer(cell) is { } timer && TryComp<DeviceLinkSourceComponent>(timer, out var source))
        {
            foreach (var linked in source.LinkedPorts.Keys)
            {
                if (TryComp<DoorComponent>(linked, out var linkedDoor))
                    _cellDoors.Add((linked, linkedDoor));
            }
        }

        if (_cellDoors.Count > 0)
            return;

        _nearbyDoors.Clear();
        _lookup.GetEntitiesInRange(Transform(cell).Coordinates, cell.Comp.Radius, _nearbyDoors);
        Entity<DoorComponent>? nearest = null;
        foreach (var door in _nearbyDoors)
        {
            // Shutters and firelocks are not the way out.
            if (HasComp<FirelockComponent>(door) || !HasComp<AccessReaderComponent>(door))
                continue;

            if (nearest is not { } best || _movement.Distance(cell, door) < _movement.Distance(cell, best))
                nearest = door;
        }

        if (nearest is { } found)
            _cellDoors.Add(found);
    }

    /// <summary>No cell to be had: the suspect stays cuffed on the spot for people to deal with.</summary>
    private void HoldWithoutCell(EntityUid uid, LivingNpcComponent npc, LivingNpcSecurityComponent security, EntityUid suspect)
    {
        Detain(uid, security, suspect);
        Say(uid, npc, security, LivingNpcSpeechKind.ArrestNoCell);
        End(uid, security);
    }

    /// <summary>Writes the arrest down, so that nobody hunts them for the same thing again.</summary>
    private void Detain(EntityUid uid, LivingNpcSecurityComponent security, EntityUid suspect)
    {
        if (security.Record is { } key)
        {
            var officer = MetaData(uid).EntityName;
            _criminal.TryAddHistory(key, Loc.GetString("criminal-records-console-auto-history", ("reason", security.Reason)), officer);
            _criminal.TryChangeStatus(key, SecurityStatus.Detained, null, officer);
        }

        var officers = EntityQueryEnumerator<LivingNpcSecurityComponent, LivingNpcMemoryComponent>();
        while (officers.MoveNext(out _, out _, out var memory))
        {
            _memory.ForgiveHurt(memory, suspect);
        }
    }

    /// <summary>Lets out those whose timer is done, and has those who slipped out of the cell wanted again.</summary>
    private void CheckPrisoner(Entity<LivingNpcPrisonerComponent> ent)
    {
        var record = default(CriminalRecord);
        if (ent.Comp.Record is { } key
            && (!_records.TryGetRecord(key, out record) || record.Status != SecurityStatus.Detained))
        {
            // Pardoned or taken over by people at the console.
            RemComp<LivingNpcPrisonerComponent>(ent);
            return;
        }

        if (TerminatingOrDeleted(ent.Comp.Cell)
            || TerminatingOrDeleted(ent.Comp.Timer)
            || !_timers.IsRunning(ent.Comp.Timer))
        {
            SetStatus(ent.Comp, SecurityStatus.Discharged, null);
            SendOfficer(ent);
            RemComp<LivingNpcPrisonerComponent>(ent);
            return;
        }

        // Led out by somebody is not an escape.
        if (!TryComp<LivingNpcCellComponent>(ent.Comp.Cell, out var cell)
            || !IsOut(ent, (ent.Comp.Cell, cell))
            || CompOrNull<PullableComponent>(ent)?.BeingPulled == true)
            return;

        Escape(ent);
    }

    private void Escape(Entity<LivingNpcPrisonerComponent> ent)
    {
        SetStatus(ent.Comp, SecurityStatus.Wanted, EscapeReason(ent.Comp.Reason));
        if (TryComp<SignalTimerComponent>(ent.Comp.Timer, out var timer))
            _timers.Trigger((ent.Comp.Timer, timer));
        RemComp<LivingNpcPrisonerComponent>(ent);
    }

    /// <summary>What a runaway is wanted for. Running twice does not wrap the reason twice.</summary>
    private string EscapeReason(string reason)
    {
        const string mark = "|";
        var frame = Loc.GetString("living-npc-arrest-reason-escape", ("reason", mark)).Split(mark);
        return frame.Length == 2 && reason.StartsWith(frame[0], StringComparison.Ordinal)
            ? reason
            : Loc.GetString("living-npc-arrest-reason-escape", ("reason", reason));
    }

    private void SetStatus(LivingNpcPrisonerComponent prisoner, SecurityStatus status, string? reason)
    {
        if (prisoner.Record is { } key)
            _criminal.TryChangeStatus(key, status, reason, Loc.GetString("living-npc-arrest-initiator"));
    }
}
