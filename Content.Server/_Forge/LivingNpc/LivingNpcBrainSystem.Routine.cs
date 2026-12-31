using Content.Shared._Forge.LivingNpc;
using Content.Shared._Forge.LivingNpc.Components;
using Robust.Shared.Random;

namespace Content.Server._Forge.LivingNpc;

public sealed partial class LivingNpcBrainSystem
{
    private static readonly LivingNpcSpotKind[] ShiftOrder =
    {
        LivingNpcSpotKind.Work,
        LivingNpcSpotKind.Patrol,
        LivingNpcSpotKind.Social,
        LivingNpcSpotKind.Rest,
    };

    /// <summary>How long to wait before looking for a patrol point again after finding no way to one.</summary>
    private static readonly TimeSpan PatrolRetry = TimeSpan.FromSeconds(3);

    private readonly List<EntityUid> _spotCandidates = new();

    /// <summary>Walks the NPC through its day: work, rounds, company, rest, and back to work.</summary>
    private void TickRoutine(EntityUid uid, LivingNpcComponent npc, TimeSpan now)
    {
        if (!TryComp<LivingNpcRoutineComponent>(uid, out var routine))
            return;

        if (routine.NextRoutineSwitch == TimeSpan.Zero)
        {
            BeginShift(uid, npc, routine, LivingNpcSpotKind.Work, now);
            return;
        }

        // A patrol point may be a long walk away, which is finished before the shift is.
        var underway = routine.PreferredSpot == LivingNpcSpotKind.Patrol
                       && routine.CurrentSpot is { } ahead
                       && !TerminatingOrDeleted(ahead)
                       && routine.NextPatrolPoint == TimeSpan.Zero;
        if (now >= routine.NextRoutineSwitch && !underway)
        {
            BeginShift(uid, npc, routine, NextShift(uid, npc, routine), now);
            return;
        }

        if (routine.CurrentSpot is { } spot && TerminatingOrDeleted(spot))
            routine.CurrentSpot = PickSpot(uid, npc, routine, routine.PreferredSpot);

        // Rounds are walked point by point rather than stood at one marker.
        if (routine.PreferredSpot != LivingNpcSpotKind.Patrol)
            return;

        if (routine.CurrentSpot is not { } point)
        {
            // There was no way to the last one: try another in a while.
            if (routine.NextPatrolPoint == TimeSpan.Zero)
            {
                routine.NextPatrolPoint = now + PatrolRetry;
            }
            else if (now >= routine.NextPatrolPoint)
            {
                routine.NextPatrolPoint = TimeSpan.Zero;
                routine.CurrentSpot = PickSpot(uid, npc, routine, LivingNpcSpotKind.Patrol);
            }

            return;
        }

        if (!_movement.InRange(uid, point, SpotReach))
        {
            routine.NextPatrolPoint = TimeSpan.Zero;
        }
        else if (routine.NextPatrolPoint == TimeSpan.Zero)
        {
            routine.NextPatrolPoint = now + TimeSpan.FromSeconds(_random.NextFloat(3f, 7f));
        }
        else if (now >= routine.NextPatrolPoint)
        {
            routine.NextPatrolPoint = TimeSpan.Zero;
            routine.CurrentSpot = PickSpot(uid, npc, routine, LivingNpcSpotKind.Patrol);
        }
    }

    private void BeginShift(
        EntityUid uid,
        LivingNpcComponent npc,
        LivingNpcRoutineComponent routine,
        LivingNpcSpotKind kind,
        TimeSpan now)
    {
        var length = kind switch
        {
            LivingNpcSpotKind.Work => routine.WorkDuration,
            LivingNpcSpotKind.Patrol => routine.PatrolDuration,
            _ => routine.RestDuration,
        };

        routine.PreferredSpot = kind;
        routine.CurrentSpot = PickSpot(uid, npc, routine, kind);
        routine.NextPatrolPoint = TimeSpan.Zero;
        // Spread shifts out so that a crew does not move in lockstep.
        routine.NextRoutineSwitch = now + length * _random.NextFloat(0.8f, 1.2f);
    }

    /// <summary>Rounds and company need a marker; work and rest happen with or without one.</summary>
    private LivingNpcSpotKind NextShift(EntityUid uid, LivingNpcComponent npc, LivingNpcRoutineComponent routine)
    {
        var current = Array.IndexOf(ShiftOrder, routine.PreferredSpot);
        for (var step = 1; step <= ShiftOrder.Length; step++)
        {
            var kind = ShiftOrder[(current + step) % ShiftOrder.Length];
            if (kind is LivingNpcSpotKind.Work or LivingNpcSpotKind.Rest || HasSpot(uid, npc, routine, kind))
                return kind;
        }

        return LivingNpcSpotKind.Work;
    }

    private bool HasSpot(EntityUid uid, LivingNpcComponent npc, LivingNpcRoutineComponent routine, LivingNpcSpotKind kind)
    {
        FindSpots(uid, npc, routine, kind);
        return _spotCandidates.Count > 0;
    }

    /// <summary>A random marker of the kind in range, other than the current one when there is a choice.</summary>
    private EntityUid? PickSpot(
        EntityUid uid,
        LivingNpcComponent npc,
        LivingNpcRoutineComponent routine,
        LivingNpcSpotKind kind)
    {
        FindSpots(uid, npc, routine, kind);
        if (_spotCandidates.Count > 1 && routine.CurrentSpot is { } current)
            _spotCandidates.Remove(current);

        if (_spotCandidates.Count == 0)
            return null;

        if (kind != LivingNpcSpotKind.Patrol)
            return _random.Pick(_spotCandidates);

        // Picked at random alone, some points would be passed over for long.
        if (_spotCandidates.TrueForAll(routine.Patrolled.Contains))
            routine.Patrolled.Clear();
        else
            _spotCandidates.RemoveAll(routine.Patrolled.Contains);

        var next = _random.Pick(_spotCandidates);
        routine.Patrolled.Add(next);
        return next;
    }

    private void FindSpots(EntityUid uid, LivingNpcComponent npc, LivingNpcRoutineComponent routine, LivingNpcSpotKind kind)
    {
        _spotCandidates.Clear();
        var range = kind == LivingNpcSpotKind.Patrol ? routine.PatrolRange : routine.SpotRange;
        var query = EntityQueryEnumerator<LivingNpcSpotComponent>();
        while (query.MoveNext(out var spotUid, out var spot))
        {
            if (spot.Kind == kind
                && (spot.Group == null || spot.Group == npc.Group)
                && _movement.SameGrid(uid, spotUid)
                && _movement.InRange(uid, spotUid, range))
                _spotCandidates.Add(spotUid);
        }
    }
}
