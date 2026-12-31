using System.Numerics;
using Content.Server.NPC.Components;
using Content.Server.NPC.HTN;
using Content.Server.Shuttles.Components;
using Content.Shared._Forge.Leviathans.Components;
using Content.Shared.Shuttles.Components;
using Content.Shared.CombatMode;
using Content.Shared.Ghost;
using Content.Shared.Mind.Components;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Movement.Components;
using Content.Shared.Weapons.Ranged.Components;
using Content.Shared.Weapons.Ranged.Events;
using Content.Shared.Weapons.Ranged.Systems;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Player;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._Forge.Leviathans;

/// <summary>
/// Steers AI leviathans at player shuttles and lets them shoot.
/// Owns movement entirely — HTN pathfinding is stripped so they never hang on the shuttle center.
/// </summary>
public sealed partial class LeviathanHuntSystem : EntitySystem
{
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private SharedCombatModeSystem _combat = default!;
    [Dependency] private SharedGunSystem _gun = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        PruneTargetCache();

        var wormQuery = EntityQueryEnumerator<VoidWormComponent, TransformComponent, PhysicsComponent>();
        while (wormQuery.MoveNext(out var uid, out var worm, out var xform, out var physics))
        {
            if (!CanHunt(uid))
                continue;

            SeizeControl(uid);

            if (TryFleeSafeZone(uid, xform, physics, frameTime))
            {
                worm.PassWaypoint = null;
                continue;
            }

            if (!TryGetHuntTarget(uid, worm.HuntRange, out var target, out var dest))
            {
                worm.PassWaypoint = null;
                continue;
            }

            TickWorm(uid, worm, xform, physics, target, dest, frameTime);
            RememberTarget(uid, target);

            var wormOrigin = _transform.GetMapCoordinates(uid, xform);
            var wormDist = wormOrigin.MapId == dest.MapId
                ? (dest.Position - wormOrigin.Position).Length()
                : float.MaxValue;
            if (wormDist <= worm.ShootRange && _timing.CurTime >= worm.NextShot && TryShoot(uid, target, dest))
                worm.NextShot = _timing.CurTime + worm.ShootInterval;
        }

        var drakeQuery = EntityQueryEnumerator<VoidDrakeComponent, TransformComponent, PhysicsComponent>();
        while (drakeQuery.MoveNext(out var uid, out var drake, out var xform, out var physics))
        {
            if (!CanHunt(uid))
                continue;

            SeizeControl(uid);

            if (TryFleeSafeZone(uid, xform, physics, frameTime))
                continue;

            if (!TryGetHuntTarget(uid, drake.HuntRange, out var target, out var dest))
                continue;

            var origin = _transform.GetMapCoordinates(uid, xform);
            var dist = origin.MapId == dest.MapId
                ? (dest.Position - origin.Position).Length()
                : float.MaxValue;

            TickDrake(uid, drake, xform, physics, dest, dist, frameTime);
            RememberTarget(uid, target);

            if (origin.MapId != dest.MapId)
                continue;

            if (dist > drake.ShootRange || _timing.CurTime < drake.NextShot)
                continue;

            if (TryShoot(uid, target, dest))
                drake.NextShot = _timing.CurTime + drake.ShootInterval;
        }

        var medusaQuery = EntityQueryEnumerator<VoidMedusaComponent, TransformComponent, PhysicsComponent>();
        while (medusaQuery.MoveNext(out var uid, out var medusa, out var xform, out var physics))
        {
            if (!CanHunt(uid))
                continue;

            SeizeControl(uid);

            if (TryFleeSafeZone(uid, xform, physics, frameTime))
            {
                medusa.LatchedGrid = null;
                continue;
            }

            if (!TryGetHuntTarget(uid, medusa.HuntRange, out var target, out var dest))
                continue;

            var origin = _transform.GetMapCoordinates(uid, xform);
            var dist = origin.MapId == dest.MapId
                ? (dest.Position - origin.Position).Length()
                : float.MaxValue;

            TickMedusa(uid, medusa, xform, physics, dest, dist, frameTime);
            RememberTarget(uid, target);

            if (origin.MapId != dest.MapId)
                continue;

            if (dist > medusa.ShootRange || _timing.CurTime < medusa.NextShot)
                continue;

            if (TryShoot(uid, target, dest))
                medusa.NextShot = _timing.CurTime + medusa.ShootInterval;
        }
    }

    /// <summary>How often the (expensive) nearest-target scan runs per hunter.</summary>
    private static readonly TimeSpan TargetRefresh = TimeSpan.FromSeconds(1);

    private readonly Dictionary<EntityUid, (TimeSpan Next, EntityUid Target)> _targetCache = new();
    private TimeSpan _nextCachePrune;

    /// <summary>
    /// Nearest hunt target within <paramref name="range"/>. The target entity is rescanned at most once per
    /// <see cref="TargetRefresh"/>; its aim point is recomputed on every call so steering stays accurate.
    /// </summary>
    public bool TryGetHuntTarget(EntityUid hunter, float range, out EntityUid target, out MapCoordinates dest)
    {
        target = default;
        dest = default;

        var origin = _transform.GetMapCoordinates(hunter);
        var hasCache = _targetCache.TryGetValue(hunter, out var cached);
        if (!hasCache ||
            _timing.CurTime >= cached.Next ||
            (cached.Target.IsValid() && !TryResolveAim(cached.Target, hunter, origin.MapId, out _)))
        {
            ScanHuntTarget(hunter, float.MaxValue, out var scanned, out _);
            cached = (_timing.CurTime + TargetRefresh, scanned);
            _targetCache[hunter] = cached;
        }

        if (!cached.Target.IsValid() || !TryResolveAim(cached.Target, hunter, origin.MapId, out var aim))
            return false;

        if ((aim - origin.Position).Length() > range)
            return false;

        target = cached.Target;
        dest = new MapCoordinates(aim, origin.MapId);
        return true;
    }

    private bool TryResolveAim(EntityUid target, EntityUid hunter, MapId mapId, out Vector2 aim)
    {
        aim = default;
        if (target == hunter || TerminatingOrDeleted(target))
            return false;

        var xform = Transform(target);
        if (xform.MapID != mapId)
            return false;

        if (HasComp<MapGridComponent>(target))
        {
            if (LeviathanSafety.IsForbiddenGrid(EntityManager, target))
                return false;

            aim = _lookup.GetWorldAABB(target).Center;
        }
        else
        {
            if (!HasComp<ActorComponent>(target) ||
                HasComp<GhostComponent>(target) ||
                !TryComp<MobStateComponent>(target, out var mob) ||
                mob.CurrentState == MobState.Dead)
                return false;

            if (xform.GridUid is { } grid && HasComp<MapGridComponent>(grid))
            {
                if (LeviathanSafety.IsForbiddenGrid(EntityManager, grid))
                    return false;

                aim = _lookup.GetWorldAABB(grid).Center;
            }
            else
            {
                aim = _transform.GetWorldPosition(xform);
            }
        }

        return !LeviathanSafety.IsInsideSafeZone(aim);
    }

    private void PruneTargetCache()
    {
        if (_timing.CurTime < _nextCachePrune)
            return;

        _nextCachePrune = _timing.CurTime + TimeSpan.FromSeconds(30);
        var stale = new List<EntityUid>();
        foreach (var hunter in _targetCache.Keys)
        {
            if (TerminatingOrDeleted(hunter))
                stale.Add(hunter);
        }

        foreach (var hunter in stale)
            _targetCache.Remove(hunter);
    }

    private bool ScanHuntTarget(EntityUid hunter, float range, out EntityUid target, out MapCoordinates dest)
    {
        target = default;
        dest = default;

        var origin = _transform.GetMapCoordinates(hunter);
        var best = float.MaxValue;
        var found = false;

        var players = EntityQueryEnumerator<ActorComponent, TransformComponent, MobStateComponent>();
        while (players.MoveNext(out var player, out _, out var pxform, out var mob))
        {
            if (player == hunter ||
                HasComp<GhostComponent>(player) ||
                mob.CurrentState == MobState.Dead)
                continue;

            if (pxform.MapID != origin.MapId)
                continue;

            EntityUid? grid = pxform.GridUid;
            Vector2 aim;
            if (grid != null && HasComp<MapGridComponent>(grid.Value))
            {
                if (LeviathanSafety.IsForbiddenGrid(EntityManager, grid.Value))
                    continue;

                aim = _lookup.GetWorldAABB(grid.Value).Center;
            }
            else
            {
                aim = _transform.GetWorldPosition(player);
            }

            // Central safe zone around map origin — leviathans ignore everyone inside.
            if (LeviathanSafety.IsInsideSafeZone(aim))
                continue;

            var dist = (aim - origin.Position).Length();
            if (dist > range || dist >= best)
                continue;

            best = dist;
            target = player;
            dest = new MapCoordinates(aim, origin.MapId);
            found = true;
        }

        if (found)
            return true;

        var shuttles = EntityQueryEnumerator<ShuttleComponent, TransformComponent, MapGridComponent>();
        while (shuttles.MoveNext(out var shuttle, out _, out var sxform, out _))
        {
            if (sxform.MapID != origin.MapId)
                continue;

            if (LeviathanSafety.IsForbiddenGrid(EntityManager, shuttle))
                continue;

            var gridPos = _lookup.GetWorldAABB(shuttle).Center;
            if (LeviathanSafety.IsInsideSafeZone(gridPos))
                continue;

            var dist = (gridPos - origin.Position).Length();
            if (dist > range || dist >= best)
                continue;

            best = dist;
            target = shuttle;
            dest = new MapCoordinates(gridPos, origin.MapId);
            found = true;
        }

        return found;
    }

    /// <summary>
    /// If the leviathan is inside the central safe zone, bolt radially out to FleeDistance at FleeSpeed.
    /// </summary>
    private bool TryFleeSafeZone(
        EntityUid uid,
        TransformComponent xform,
        PhysicsComponent physics,
        float frameTime)
    {
        var origin = _transform.GetMapCoordinates(uid, xform);
        if (!LeviathanSafety.IsInsideSafeZone(origin.Position))
            return false;

        var flee = LeviathanSafety.GetFleePoint(origin.Position, uid.GetHashCode());
        Steer(
            uid,
            xform,
            physics,
            new MapCoordinates(flee, origin.MapId),
            LeviathanSafety.FleeSpeed,
            frameTime);
        return true;
    }

    public bool IsForbiddenGrid(EntityUid grid)
    {
        return LeviathanSafety.IsForbiddenGrid(EntityManager, grid);
    }

    /// <summary>
    /// Dive through a random part of the shuttle hull, overshoot, then pick a new line.
    /// Breaks away after several pierces or once thrusters/consoles are gone.
    /// </summary>
    private void TickWorm(
        EntityUid uid,
        VoidWormComponent worm,
        TransformComponent xform,
        PhysicsComponent physics,
        EntityUid target,
        MapCoordinates dest,
        float frameTime)
    {
        var origin = _transform.GetMapCoordinates(uid, xform);
        if (origin.MapId != dest.MapId)
            return;

        // Breakaway: orbit far out, then resume with a fresh attack bearing.
        if (_timing.CurTime < worm.BreakawayUntil)
        {
            if (!worm.BreakawayPoint.HasValue)
                worm.BreakawayPoint = PickBreakawayPoint(dest.Position, worm);

            var breakDist = (worm.BreakawayPoint.Value - origin.Position).Length();
            if (breakDist <= 48f)
                worm.BreakawayPoint = PickBreakawayPoint(dest.Position, worm);

            Steer(
                uid,
                xform,
                physics,
                new MapCoordinates(worm.BreakawayPoint.Value, dest.MapId),
                worm.HuntSpeed * 1.15f,
                frameTime,
                worm.HuntAcceleration);
            return;
        }

        if (worm.BreakawayPoint.HasValue)
        {
            worm.BreakawayPoint = null;
            worm.PassWaypoint = null;
        }

        if (worm.PassTarget != target || !worm.PassWaypoint.HasValue)
        {
            BeginWormPass(worm, origin.Position, dest.Position, target, varied: true);
        }
        else
        {
            // Keep the dive line glued to a moving shuttle instead of constantly re-planning.
            var drift = dest.Position - worm.PassAnchor;
            if (drift.LengthSquared() > 0.01f)
            {
                worm.PassWaypoint = worm.PassWaypoint.Value + drift;
                worm.PassPierce += drift;
                worm.PassAnchor = dest.Position;
            }
        }

        var waypoint = worm.PassWaypoint!.Value;
        var wayDist = (waypoint - origin.Position).Length();

        if (!worm.PassDiving)
        {
            // Reached the flank staging point — now dive through the chosen hull slice.
            if (wayDist <= worm.PassArrive * 1.4f)
                CommitWormDive(worm);
        }
        else if (wayDist <= worm.PassArrive)
        {
            worm.PassesCompleted++;

            if (ShouldWormBreakAway(worm, target))
            {
                StartWormBreakaway(worm, dest.Position);
                return;
            }

            // New flank + new pierce — never retrace the same center line.
            BeginWormPass(worm, origin.Position, dest.Position, target, varied: true, reverse: true);
        }

        if (!worm.PassWaypoint.HasValue)
            return;

        Steer(
            uid,
            xform,
            physics,
            new MapCoordinates(worm.PassWaypoint.Value, dest.MapId),
            worm.HuntSpeed,
            frameTime,
            worm.HuntAcceleration);
    }

    private void BeginWormPass(
        VoidWormComponent worm,
        Vector2 origin,
        Vector2 shuttleCenter,
        EntityUid target,
        bool varied,
        bool reverse = false)
    {
        // Dive bearing: swing hard off the last line / radial so radar tracks don't stack.
        Vector2 dir;
        if (reverse && worm.PassDirection.LengthSquared() > 0.01f)
        {
            // 70°–160° off previous dive — new quadrant, not a hairpin retrace.
            var swing = _random.NextFloat(1.22f, 2.8f) * (_random.Prob(0.5f) ? 1f : -1f);
            dir = (worm.PassDirection.ToWorldAngle() + swing).ToVec();
        }
        else
        {
            // Pick a fresh attack bearing around the ship (not "wherever I am → center").
            if (varied)
            {
                dir = _random.NextAngle().ToVec();
            }
            else
            {
                var delta = shuttleCenter - origin;
                dir = delta.LengthSquared() > 1f
                    ? delta.Normalized()
                    : _random.NextAngle().ToVec();
            }
        }

        // Pierce a random deck/flank — biased away from AABB center and from the last hit.
        var pierce = PickPiercePoint(worm, target, shuttleCenter, dir);

        // Dive axis is locked through that pierce point.
        var overshoot = _random.NextFloat(worm.PassMin, worm.PassMax);
        var approachDist = _random.NextFloat(worm.ApproachMin, worm.ApproachMax);

        worm.PassDirection = dir;
        worm.PassAnchor = shuttleCenter;
        worm.PassPierce = pierce;
        worm.PassTarget = target;
        worm.PassDiving = false;
        // Stage on the near side of the pierce, then CommitWormDive sends us out the far side.
        worm.PassWaypoint = pierce - dir * approachDist;
    }

    private void CommitWormDive(VoidWormComponent worm)
    {
        var overshoot = _random.NextFloat(worm.PassMin, worm.PassMax);
        worm.PassDiving = true;
        worm.PassWaypoint = worm.PassPierce + worm.PassDirection * overshoot;
    }

    private Vector2 PickPiercePoint(
        VoidWormComponent worm,
        EntityUid target,
        Vector2 shuttleCenter,
        Vector2 diveDir)
    {
        var tangent = new Vector2(-diveDir.Y, diveDir.X);
        if (tangent.LengthSquared() < 0.01f)
            tangent = Vector2.UnitX;
        else
            tangent = tangent.Normalized();

        if (!TryResolveHuntGrid(target, out var grid))
        {
            var lateral = AvoidCenterBand(_random.NextFloat(-36f, 36f), 36f);
            return shuttleCenter + tangent * lateral;
        }

        var aabb = _lookup.GetWorldAABB(grid);
        var half = aabb.Size * 0.5f * worm.PierceHullFraction;
        half = new Vector2(MathF.Max(half.X, 8f), MathF.Max(half.Y, 8f));
        var extent = MathF.Max(half.X, half.Y);

        Vector2 candidate = aabb.Center;
        var bestScore = float.MinValue;

        // Try several hull samples; keep the one farthest from center AND from the last pierce.
        for (var i = 0; i < 8; i++)
        {
            // Lateral rake across the beam + shallow offset along the dive (bow/stern).
            var lateral = AvoidCenterBand(_random.NextFloat(-extent, extent), extent);
            var along = _random.NextFloat(-extent * 0.55f, extent * 0.55f);
            var sample = aabb.Center + tangent * lateral + diveDir * along;

            // Clamp into the AABB so we still clip real plating. A hull under 2 m wide has no room for
            // the 1 m margins, so the bounds are capped at the center to keep min <= max.
            sample = new Vector2(
                Math.Clamp(sample.X, MathF.Min(aabb.Left + 1f, aabb.Center.X), MathF.Max(aabb.Right - 1f, aabb.Center.X)),
                Math.Clamp(sample.Y, MathF.Min(aabb.Bottom + 1f, aabb.Center.Y), MathF.Max(aabb.Top - 1f, aabb.Center.Y)));

            var fromCenter = (sample - aabb.Center).Length();
            var fromLast = worm.PassPierce.LengthSquared() > 0.01f
                ? (sample - worm.PassPierce).Length()
                : extent;
            var score = fromCenter * 1.1f + fromLast;
            if (score <= bestScore)
                continue;

            bestScore = score;
            candidate = sample;
        }

        return candidate;
    }

    /// <summary>Push offsets out of the dead center strip so every pass rakes a flank.</summary>
    private float AvoidCenterBand(float value, float extent)
    {
        var band = extent * 0.28f;
        if (MathF.Abs(value) >= band)
            return value;

        var sign = MathF.Abs(value) < 0.01f
            ? (_random.Prob(0.5f) ? 1f : -1f)
            : (value >= 0f ? 1f : -1f);
        return sign * MathHelper.Lerp(band, extent * 0.92f, MathF.Abs(value) / MathF.Max(band, 0.01f));
    }

    private Vector2 PickBreakawayPoint(Vector2 shuttleCenter, VoidWormComponent worm)
    {
        var angle = _random.NextAngle();
        var dist = _random.NextFloat(worm.BreakawayMin, worm.BreakawayMax);
        return shuttleCenter + angle.ToVec() * dist;
    }

    private void StartWormBreakaway(VoidWormComponent worm, Vector2 shuttleCenter)
    {
        worm.PassesCompleted = 0;
        worm.PassWaypoint = null;
        worm.BreakawayPoint = PickBreakawayPoint(shuttleCenter, worm);
        worm.BreakawayUntil = _timing.CurTime + worm.BreakawayDuration;
    }

    private bool ShouldWormBreakAway(VoidWormComponent worm, EntityUid target)
    {
        if (worm.PassesCompleted >= worm.PassesBeforeBreakaway)
            return true;

        if (!TryResolveHuntGrid(target, out var grid))
            return false;

        // Propulsion / helm gutted — peel off instead of chewing the same wreck forever.
        return IsShuttleDriveCrippled(grid);
    }

    private bool IsShuttleDriveCrippled(EntityUid grid)
    {
        var thrusters = 0;
        var thrusterQuery = EntityQueryEnumerator<ThrusterComponent, TransformComponent>();
        while (thrusterQuery.MoveNext(out _, out _, out var xform))
        {
            if (xform.GridUid != grid)
                continue;

            thrusters++;
            if (thrusters >= 2)
                return false;
        }

        // Propulsion gutted (0–1 thruster left) — peel off instead of looping the wreck.
        return true;
    }

    private bool TryResolveHuntGrid(EntityUid target, out EntityUid grid)
    {
        if (HasComp<MapGridComponent>(target))
        {
            grid = target;
            return true;
        }

        var xform = Transform(target);
        if (xform.GridUid is { } g && HasComp<MapGridComponent>(g))
        {
            grid = g;
            return true;
        }

        grid = default;
        return false;
    }

    /// <summary>
    /// Stage 1: kite at standoff range and shoot. Stage 2 (half HP): charge the hull.
    /// </summary>
    private void TickDrake(
        EntityUid uid,
        VoidDrakeComponent drake,
        TransformComponent xform,
        PhysicsComponent physics,
        MapCoordinates dest,
        float dist,
        float frameTime)
    {
        var origin = _transform.GetMapCoordinates(uid, xform);
        if (origin.MapId != dest.MapId)
            return;

        if (drake.Enraged)
        {
            var delta = dest.Position - origin.Position;
            var through = dest;
            if (delta.LengthSquared() > 1f)
                through = new MapCoordinates(dest.Position + delta.Normalized() * 48f, dest.MapId);

            Steer(uid, xform, physics, through, drake.EnrageSpeed, frameTime, weave: true);
            return;
        }

        var standoff = drake.StandoffRange;
        var radial = origin.Position - dest.Position;
        if (radial.LengthSquared() < 0.01f)
            radial = _transform.GetWorldRotation(uid).ToVec();
        radial = radial.Normalized();
        var tangent = new Vector2(-radial.Y, radial.X);

        // Always aim at a point on the standoff ring — never at the shuttle center.
        Vector2 ringPoint;
        if (dist < standoff - 10f)
        {
            ringPoint = origin.Position + radial * 64f;
        }
        else
        {
            var wave = MathF.Sin((float)_timing.CurTime.TotalSeconds * 0.55f + uid.Id * 0.11f);
            ringPoint = dest.Position + radial * standoff + tangent * (36f + wave * 18f);
        }

        Steer(
            uid,
            xform,
            physics,
            new MapCoordinates(ringPoint, dest.MapId),
            drake.HuntSpeed,
            frameTime,
            weave: false);
    }

    /// <summary>
    /// While latched: circle the shuttle. After hold expires the medusa rests, then repeats.
    /// </summary>
    private void TickMedusa(
        EntityUid uid,
        VoidMedusaComponent medusa,
        TransformComponent xform,
        PhysicsComponent physics,
        MapCoordinates dest,
        float dist,
        float frameTime)
    {
        var latched = medusa.LatchedGrid != null;
        var resting = _timing.CurTime < medusa.LatchRestUntil;
        var origin = _transform.GetMapCoordinates(uid, xform);
        if (origin.MapId != dest.MapId)
            return;

        if (latched)
        {
            var radial = origin.Position - dest.Position;
            if (radial.LengthSquared() < 0.01f)
                radial = Vector2.UnitX;
            radial = radial.Normalized();
            var tangent = new Vector2(-radial.Y, radial.X);
            var circle = dest.Position + radial * medusa.HoverRange + tangent * 28f;
            Steer(
                uid,
                xform,
                physics,
                new MapCoordinates(circle, dest.MapId),
                medusa.HuntSpeed,
                frameTime,
                weave: false,
                orbit: true,
                rotate: false);
            return;
        }

        if (resting || dist < medusa.HoverRange)
        {
            if (dist < medusa.HoverRange * 0.55f)
            {
                var away = origin.Position - dest.Position;
                if (away.LengthSquared() < 0.01f)
                    away = Vector2.UnitX;
                var flee = new MapCoordinates(origin.Position + away.Normalized() * 40f, dest.MapId);
                Steer(uid, xform, physics, flee, medusa.HuntSpeed, frameTime, weave: false, rotate: false);
                return;
            }

            Steer(uid, xform, physics, dest, medusa.HuntSpeed, frameTime, weave: false, orbit: true, rotate: false);
            return;
        }

        Steer(
            uid,
            xform,
            physics,
            dest,
            medusa.HuntSpeed,
            frameTime,
            weave: false,
            orbit: dist < medusa.ShootRange && dist > medusa.HoverRange,
            rotate: false);
    }

    private void Steer(
        EntityUid uid,
        TransformComponent xform,
        PhysicsComponent physics,
        MapCoordinates dest,
        float speed,
        float frameTime,
        float acceleration = 0f,
        bool weave = false,
        bool orbit = false,
        bool rotate = true)
    {
        var origin = _transform.GetMapCoordinates(uid, xform);
        if (origin.MapId != dest.MapId)
            return;

        var delta = dest.Position - origin.Position;
        var dist = delta.Length();

        Vector2 dir;
        if (dist < 0.35f)
        {
            // Never freeze in place — keep coasting along current / facing direction.
            dir = physics.LinearVelocity.LengthSquared() > 1f
                ? physics.LinearVelocity.Normalized()
                : _transform.GetWorldRotation(uid).ToVec();
        }
        else
        {
            dir = delta / dist;
            if (orbit)
            {
                var tangent = new Vector2(-dir.Y, dir.X);
                dir = (dir * 0.12f + tangent * 0.99f).Normalized();
            }
            else if (weave)
            {
                var tangent = new Vector2(-dir.Y, dir.X);
                var wave = MathF.Sin((float)_timing.CurTime.TotalSeconds * 0.7f + uid.Id * 0.13f) * 0.72f;
                dir = (dir + tangent * wave).Normalized();
            }
        }

        var desired = dir * speed;
        Vector2 vel;
        if (acceleration <= 0f)
        {
            vel = desired;
        }
        else
        {
            var current = physics.LinearVelocity;
            var change = desired - current;
            var maxStep = acceleration * MathF.Max(frameTime, 0.001f);
            vel = change.Length() <= maxStep
                ? desired
                : current + change.Normalized() * maxStep;
        }

        _physics.SetLinearVelocity(uid, vel, body: physics);

        // Prevent InputMover / leftover NPC steering from overwriting hunt velocity this tick.
        if (TryComp<InputMoverComponent>(uid, out var mover))
        {
            mover.CurTickWalkMovement = Vector2.Zero;
            mover.CurTickSprintMovement = Vector2.Zero;
            mover.WishDir = Vector2.Zero;
        }

        if (!rotate)
            return;

        var face = vel.LengthSquared() > 1f ? vel : dir;
        _transform.SetWorldRotation(uid, face.ToWorldAngle());
    }

    private bool TryShoot(EntityUid uid, EntityUid target, MapCoordinates dest)
    {
        if (!TryComp<ActionGunComponent>(uid, out var actionGun) ||
            actionGun.Gun is not { } gunUid ||
            !TryComp<GunComponent>(gunUid, out var gun))
            return false;

        if (TryComp<CombatModeComponent>(uid, out var combat))
            _combat.SetInCombatMode(uid, true, combat);

        var ammo = new GetAmmoCountEvent();
        RaiseLocalEvent(gunUid, ref ammo);
        if (ammo.Count <= 0)
            return false;

        var to = _transform.ToCoordinates(dest);
        _gun.AttemptShoot(uid, gunUid, gun, to, target);
        return true;
    }

    private void RememberTarget(EntityUid uid, EntityUid target)
    {
        if (!TryComp<HTNComponent>(uid, out var htn) || htn.Blackboard.ReadOnly)
            return;

        // Only the combat target — never MovementTarget, or HTN will park on the shuttle center.
        htn.Blackboard.SetValue("Target", target);
    }

    /// <summary>
    /// Strip HTN pathfinding so leviathan hunt owns locomotion.
    /// </summary>
    private void SeizeControl(EntityUid uid)
    {
        if (HasComp<HTNComponent>(uid))
            RemComp<HTNComponent>(uid);

        if (HasComp<NPCSteeringComponent>(uid))
            RemComp<NPCSteeringComponent>(uid);
    }

    private bool CanHunt(EntityUid uid)
    {
        if (_mobState.IsDead(uid) || HasComp<ActorComponent>(uid))
            return false;

        return !HasComp<MindContainerComponent>(uid) || !Comp<MindContainerComponent>(uid).HasMind;
    }
}
