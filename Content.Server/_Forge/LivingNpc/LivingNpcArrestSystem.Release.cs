using Content.Server._Forge.LivingNpc.Components;
using Content.Shared._Forge.LivingNpc;
using Content.Shared._Forge.LivingNpc.Components;
using Content.Shared.Movement.Pulling.Components;
using Robust.Shared.Map;
using Robust.Shared.Player;

namespace Content.Server._Forge.LivingNpc;

public sealed partial class LivingNpcArrestSystem
{
    /// <summary>How close to the way out a released prisoner has to be to be seen off.</summary>
    private const float ReleaseReach = 1.8f;

    /// <summary>A released prisoner who falls behind further than this is fetched.</summary>
    private const float ReleaseLeash = 3.5f;

    /// <summary>One who got this far from the officer, or from the cell before the officer came, has left on their own.</summary>
    private const float ReleaseGone = 12f;

    private static readonly TimeSpan GrabPause = TimeSpan.FromSeconds(5);

    /// <summary>Has the nearest free officer come for a prisoner whose time is up.</summary>
    private void SendOfficer(Entity<LivingNpcPrisonerComponent> prisoner)
    {
        if (TerminatingOrDeleted(prisoner.Comp.Cell)
            || !TryComp<LivingNpcCellComponent>(prisoner.Comp.Cell, out var cell)
            || !_mobState.IsAlive(prisoner)
            || FindExit(prisoner, cell) is not { } exit)
            return;

        Entity<LivingNpcSecurityComponent>? best = null;
        var bestDistance = float.MaxValue;
        var officers = EntityQueryEnumerator<LivingNpcSecurityComponent, LivingNpcComponent>();
        while (officers.MoveNext(out var uid, out var security, out var npc))
        {
            if (!npc.Enabled
                || security.OnDuty
                || cell.Group != null && cell.Group != npc.Group
                || HasComp<ActorComponent>(uid)
                || !_mobState.IsAlive(uid)
                || !_movement.SameGrid(uid, prisoner))
                continue;

            var distance = _movement.Distance(uid, prisoner);
            if (distance >= Math.Min(bestDistance, security.CellRange))
                continue;

            best = (uid, security);
            bestDistance = distance;
        }

        if (best is not { } officer)
            return;

        Reset(officer);
        officer.Comp.Releasing = prisoner;
        officer.Comp.Reason = prisoner.Comp.Reason;
        officer.Comp.Cell = prisoner.Comp.Cell;
        officer.Comp.ReleaseAt = exit;
        officer.Comp.ReleaseBy = _timing.CurTime + officer.Comp.ReleaseTime;
        officer.Comp.NextGrab = TimeSpan.Zero;
    }

    /// <summary>The exit marker nearest to the cell, or else the place they were arrested at.</summary>
    private EntityCoordinates? FindExit(Entity<LivingNpcPrisonerComponent> prisoner, LivingNpcCellComponent cell)
    {
        EntityUid? best = null;
        var bestDistance = float.MaxValue;
        var spots = EntityQueryEnumerator<LivingNpcSpotComponent>();
        while (spots.MoveNext(out var uid, out var spot))
        {
            if (spot.Kind != LivingNpcSpotKind.Exit
                || spot.Group != null && cell.Group != null && spot.Group != cell.Group
                || !_movement.SameGrid(uid, prisoner.Comp.Cell))
                continue;

            var distance = _movement.Distance(uid, prisoner.Comp.Cell);
            if (distance >= bestDistance)
                continue;

            best = uid;
            bestDistance = distance;
        }

        if (best is { } exit)
            return Transform(exit).Coordinates;

        return prisoner.Comp.TakenAt is { } taken && taken.IsValid(EntityManager) ? taken : null;
    }

    /// <summary>One thought of an officer with a released prisoner: come, take them by the arm, walk them out.</summary>
    private void SeeOff(EntityUid uid, LivingNpcComponent npc, LivingNpcSecurityComponent security, EntityUid released)
    {
        if (TerminatingOrDeleted(released)
            || !_mobState.IsAlive(released)
            || security.ReleaseAt is not { } exit
            || !exit.IsValid(EntityManager)
            || _timing.CurTime >= security.ReleaseBy
            || !_movement.SameGrid(uid, released)
            || TakenByColleague(uid, released))
        {
            End(uid, security);
            return;
        }

        npc.CurrentTarget = released;
        if (_items.IsBusy(uid))
            return;

        // The door is open: they may well be out already.
        if (Transform(released).Coordinates.TryDistance(EntityManager, exit, out var left) && left <= ReleaseReach)
        {
            if (_movement.Distance(uid, released) <= npc.VisionRange)
                SayAbout(uid, npc, LivingNpcSpeechKind.ReleaseBye, released, security.Reason);
            End(uid, security);
            return;
        }

        var distance = _movement.Distance(uid, released);
        var gone = security.ReleaseTold
            ? distance > ReleaseGone
            : security.Cell is not { } cell || TerminatingOrDeleted(cell) || !_movement.InRange(released, cell, ReleaseGone);
        if (gone)
        {
            End(uid, security);
            return;
        }

        if (_movement.NoPath(uid))
        {
            _movement.Stop(uid);
            if (++security.LostWay >= CellTries)
                End(uid, security);
            return;
        }

        var held = CompOrNull<PullableComponent>(released)?.Puller == uid;
        if (!held && distance > (security.ReleaseTold ? ReleaseLeash : GrabRange))
        {
            _movement.MoveToEntity(uid, released, GrabRange * 0.7f);
            return;
        }

        if (!security.ReleaseTold)
        {
            security.ReleaseTold = true;
            _movement.Stop(uid);
            Face(uid, released);
            SayAbout(uid, npc, LivingNpcSpeechKind.Release, released, security.Reason);
        }

        // They are free, so whoever pulls loose may walk along by themselves for a while.
        if (!held && distance <= GrabRange && _timing.CurTime >= security.NextGrab)
        {
            security.NextGrab = _timing.CurTime + GrabPause;
            _gear.Stow(uid);
            _pulling.TryStartPull(uid, released);
        }

        _movement.MoveTo(uid, exit, 0.8f);
    }
}
