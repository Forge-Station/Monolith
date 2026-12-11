using System.Linq;
using System.Numerics;
using Content.Shared._Forge.Leviathans;
using Content.Shared._Forge.Leviathans.Components;
using Content.Shared.Damage;
using Content.Shared.FixedPoint;
using Content.Shared.Ghost;
using Content.Shared.Mind.Components;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Popups;
using Content.Shared.Stunnable;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Events;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._Forge.Leviathans;

public sealed partial class VoidWormSystem : EntitySystem
{
    private static readonly TimeSpan PathSyncInterval = TimeSpan.FromMilliseconds(50);

    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private LeviathanHuntSystem _hunt = default!;
    [Dependency] private LeviathanSmashSystem _smash = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private MobThresholdSystem _thresholds = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<VoidWormComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<VoidWormComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<VoidWormComponent, MobStateChangedEvent>(OnMobState);
        SubscribeLocalEvent<VoidWormComponent, DamageModifyEvent>(OnDamageModify);
        SubscribeLocalEvent<VoidWormComponent, VoidWormWarpBreachEvent>(OnWarp);
        SubscribeLocalEvent<VoidWormComponent, VoidWormCoilSmashEvent>(OnCoil);
        SubscribeLocalEvent<VoidWormComponent, VoidWormBroodBurstEvent>(OnBrood);
        SubscribeLocalEvent<VoidWormComponent, StartCollideEvent>(OnRamCollide);
        SubscribeLocalEvent<VoidWormHitboxComponent, BeforeDamageChangedEvent>(OnHitboxBeforeDamage);
        SubscribeLocalEvent<VoidWormHitboxComponent, StartCollideEvent>(OnHitboxRamCollide);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<VoidWormComponent>();
        while (query.MoveNext(out var uid, out var worm))
        {
            if (_mobState.IsDead(uid))
            {
                if (worm.Path.Count > 0 || worm.Hitboxes.Count > 0)
                {
                    ClearBody(worm);
                    Dirty(uid, worm);
                }

                continue;
            }

            UpdateChain(uid, worm);
            SyncHitboxes(uid, worm);
            MaybeDirtyPath(uid, worm);
            PruneBrood(worm);
            if (TryComp(uid, out PhysicsComponent? body))
            {
                worm.LastVelocity = body.LinearVelocity;
                worm.LastSpeed = body.LinearVelocity.Length();
            }

            // Ram/swallow only on real grid contact (HandleRam) — not every tick in empty space.
            TryWrapCrush(uid, worm);

            if (IsPlayerControlled(uid) || _timing.CurTime < worm.NextNpcCheck)
                continue;

            worm.NextNpcCheck = _timing.CurTime + TimeSpan.FromSeconds(1.4);

            // Abilities only when something is actually close — not across the whole hunt range.
            var hunting = _hunt.TryGetHuntTarget(uid, worm.ShootRange, out _, out var dest);
            var hasPrey = TryGetPrey(uid, worm.WarpRange, out var prey);
            if (!hunting && !hasPrey)
                continue;

            var origin = _transform.GetMapCoordinates(uid);
            var engage = hunting
                ? origin.MapId == dest.MapId && (dest.Position - origin.Position).Length() <= worm.ShootRange
                : true;
            if (!engage)
                continue;

            if (_timing.CurTime >= worm.NextCoil)
                TryCoil(uid, worm);

            if (_timing.CurTime >= worm.NextWarp)
            {
                if (hunting)
                    TryWarp(uid, worm, _transform.ToCoordinates(dest));
                else
                    TryWarp(uid, worm, Transform(prey).Coordinates);
            }

            if (_timing.CurTime >= worm.NextBrood)
                TryBrood(uid, worm);
        }
    }

    private void OnMapInit(Entity<VoidWormComponent> ent, ref MapInitEvent args)
    {
        // Fragments keep the HP of the worm they were split from instead of re-rolling.
        if (ent.Comp.IsFragment && ent.Comp.FragmentHealth > 0)
            LeviathanVitals.ApplyHealth(_thresholds, ent, ent.Comp.FragmentHealth);
        else
            LeviathanVitals.RollHealth(_thresholds, _random, ent, ent.Comp.MinHealth, ent.Comp.MaxHealth);

        if (ent.Comp.IsFragment)
        {
            ent.Comp.SegmentCount = CountAlive(ent.Comp);
            SnapChain(ent, ent.Comp, _transform.GetWorldPosition(ent.Owner), _transform.GetWorldRotation(ent.Owner).ToVec());
            SyncHitboxes(ent, ent.Comp);
            Dirty(ent, ent.Comp);
            return;
        }

        RollLength(ent.Comp);
        BuildVirtualChain(ent, ent.Comp);
        SnapChain(ent, ent.Comp, _transform.GetWorldPosition(ent.Owner), _transform.GetWorldRotation(ent.Owner).ToVec());
        SyncHitboxes(ent, ent.Comp);
        Dirty(ent, ent.Comp);
    }

    private void OnShutdown(Entity<VoidWormComponent> ent, ref ComponentShutdown args)
    {
        ClearHitboxes(ent.Comp);
    }

    private void RollLength(VoidWormComponent worm)
    {
        var min = Math.Max(1, Math.Min(worm.MinSegments, worm.MaxSegments));
        var max = Math.Max(min, Math.Max(worm.MinSegments, worm.MaxSegments));
        worm.SegmentCount = _random.Next(min, max + 1);
    }

    private void BuildVirtualChain(EntityUid uid, VoidWormComponent worm)
    {
        ClearHitboxes(worm);
        worm.Path.Clear();
        worm.SegmentHealth.Clear();

        var headPos = _transform.GetWorldPosition(uid);
        var rot = _transform.GetWorldRotation(uid);
        var back = -rot.ToVec();
        var spacing = MathF.Max(0.5f, worm.SegmentSpacing);

        for (var i = 0; i < worm.SegmentCount; i++)
        {
            worm.Path.Add(new VoidWormPathPoint
            {
                Position = headPos + back * spacing * (i + 1),
                Angle = rot,
                Alive = true
            });
            worm.SegmentHealth.Add(LeviathanVitals.RollBell(_random, worm.SegmentMinHealth, worm.SegmentMaxHealth));
        }
    }

    private void OnMobState(Entity<VoidWormComponent> ent, ref MobStateChangedEvent args)
    {
        if (args.NewMobState != MobState.Dead)
            return;

        _audio.PlayPvs(ent.Comp.SoundRoar, ent);
        PromoteRemainder(ent, ent.Comp);
    }

    private void OnDamageModify(Entity<VoidWormComponent> ent, ref DamageModifyEvent args)
    {
        if (args.Damage.GetTotal() <= FixedPoint2.Zero)
            return;

        if (args.Origin is not { } origin || !Exists(origin) || origin == ent.Owner)
            return;

        if (HasComp<VoidWormHitboxComponent>(origin))
            return;

        var originPos = _transform.GetWorldPosition(origin);
        var headPos = _transform.GetWorldPosition(ent);
        if (!TryFindNearestAliveSegment(ent.Comp, originPos, out var idx, out var segPos))
            return;

        var distSeg = (originPos - segPos).Length();
        var distHead = (originPos - headPos).Length();
        if (distSeg > ent.Comp.SegmentHitRadius || distSeg >= distHead - 0.01f)
            return;

        var amount = args.Damage.GetTotal().Float();
        args.Damage *= 0;
        ApplySegmentDamage(ent, idx, amount);
    }

    private void OnHitboxBeforeDamage(Entity<VoidWormHitboxComponent> ent, ref BeforeDamageChangedEvent args)
    {
        if (args.Cancelled || args.Damage.GetTotal() <= FixedPoint2.Zero)
            return;

        if (!Exists(ent.Comp.Worm) || !TryComp(ent.Comp.Worm, out VoidWormComponent? worm))
        {
            args.Cancelled = true;
            return;
        }

        if (_mobState.IsDead(ent.Comp.Worm))
        {
            args.Cancelled = true;
            return;
        }

        var amount = args.Damage.GetTotal().Float();
        args.Cancelled = true;
        ApplySegmentDamage((ent.Comp.Worm, worm), ent.Comp.Index, amount);
    }

    private void ApplySegmentDamage(Entity<VoidWormComponent> ent, int index, float amount)
    {
        var worm = ent.Comp;
        if (index < 0 || index >= worm.Path.Count || index >= worm.SegmentHealth.Count)
            return;

        var point = worm.Path[index];
        if (!point.Alive)
            return;

        worm.SegmentHealth[index] = MathF.Max(0f, worm.SegmentHealth[index] - amount);
        if (worm.SegmentHealth[index] > 0f)
            return;

        point.Alive = false;
        worm.Path[index] = point;
        SplitAt(ent, index);
    }

    private void OnWarp(Entity<VoidWormComponent> ent, ref VoidWormWarpBreachEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = TryWarp(ent, ent.Comp, args.Target);
    }

    private void OnCoil(Entity<VoidWormComponent> ent, ref VoidWormCoilSmashEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = TryCoil(ent, ent.Comp);
    }

    private void OnBrood(Entity<VoidWormComponent> ent, ref VoidWormBroodBurstEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = TryBrood(ent, ent.Comp);
    }

    private void OnRamCollide(Entity<VoidWormComponent> ent, ref StartCollideEvent args)
    {
        HandleRam(ent, args.OtherEntity);
    }

    private void OnHitboxRamCollide(Entity<VoidWormHitboxComponent> ent, ref StartCollideEvent args)
    {
        if (!Exists(ent.Comp.Worm) || !TryComp(ent.Comp.Worm, out VoidWormComponent? worm))
            return;

        HandleRam((ent.Comp.Worm, worm), args.OtherEntity);
    }

    private void HandleRam(Entity<VoidWormComponent> ent, EntityUid other)
    {
        if (_mobState.IsDead(ent) || _timing.CurTime < ent.Comp.NextRam)
            return;

        // Only shuttle/station grids (or anchored hull), not every Damageable in space.
        if (!IsRamTarget(other))
            return;

        var speed = ent.Comp.LastSpeed;
        if (TryComp(ent, out PhysicsComponent? body))
        {
            speed = MathF.Max(speed, body.LinearVelocity.Length());
            if (TryComp(other, out PhysicsComponent? otherBody))
                speed = MathF.Max(speed, (body.LinearVelocity - otherBody.LinearVelocity).Length());
        }

        TryRam(ent, ent.Comp, impactSpeed: speed);
    }

    private bool TryWarp(EntityUid uid, VoidWormComponent worm, EntityCoordinates target)
    {
        if (_mobState.IsDead(uid))
            return false;

        var origin = _transform.GetMapCoordinates(uid);
        var dest = _transform.ToMapCoordinates(target);
        if (origin.MapId != dest.MapId)
            return false;

        var delta = dest.Position - origin.Position;
        var dist = delta.Length();
        if (dist < 0.5f)
            return false;

        if (dist > worm.WarpRange)
            dest = new MapCoordinates(origin.Position + delta / dist * worm.WarpRange, origin.MapId);

        _popup.PopupEntity(Loc.GetString("forge-leviathan-worm-warp"), uid, PopupType.LargeCaution);
        _audio.PlayPvs(worm.SoundWarp, uid);

        var fromCoords = Transform(uid).Coordinates;
        Spawn("EffectFlashBluespace", fromCoords);
        Burst(uid, worm, origin, fromCoords);

        _transform.SetMapCoordinates(uid, dest);
        _transform.AttachToGridOrMap(uid);

        var afterCoords = Transform(uid).Coordinates;
        Spawn("EffectFlashBluespace", afterCoords);
        Burst(uid, worm, dest, afterCoords);

        SnapChain(uid, worm, dest.Position, delta.LengthSquared() > 0.01f ? delta : Vector2.UnitX);
        SyncHitboxes(uid, worm);
        Dirty(uid, worm);
        worm.NextWarp = _timing.CurTime + worm.WarpCooldown;
        return true;
    }

    private bool TryCoil(EntityUid uid, VoidWormComponent worm)
    {
        if (_mobState.IsDead(uid))
            return false;

        _popup.PopupEntity(Loc.GetString("forge-leviathan-worm-coil"), uid, PopupType.LargeCaution);
        _audio.PlayPvs(worm.SoundCoil, uid);

        var hit = new HashSet<EntityUid>();
        BurstAround(uid, _transform.GetMapCoordinates(uid), worm.CoilRange, worm.CoilDamage, worm.CoilStun, hit);
        for (var i = 7; i < worm.Path.Count; i += 8)
        {
            var point = worm.Path[i];
            if (!point.Alive)
                continue;

            BurstAround(
                uid,
                new MapCoordinates(point.Position, Transform(uid).MapID),
                MathF.Min(worm.CoilRange, 4.5f),
                worm.CoilDamage,
                worm.CoilStun,
                hit);
        }

        worm.NextCoil = _timing.CurTime + worm.CoilCooldown;
        return true;
    }

    private void BurstAround(
        EntityUid user,
        MapCoordinates origin,
        float range,
        DamageSpecifier damage,
        TimeSpan stun,
        HashSet<EntityUid> hit
    )
    {
        foreach (var target in _lookup.GetEntitiesInRange(origin, range))
        {
            if (!hit.Add(target) || !CanAffect(user, target))
                continue;

            _damageable.TryChangeDamage(target, damage, origin: user);
            if (HasComp<MobStateComponent>(target))
                _stun.TryParalyze(target, stun, true);
        }
    }

    private bool TryBrood(EntityUid uid, VoidWormComponent worm)
    {
        if (_mobState.IsDead(uid))
            return false;

        PruneBrood(worm);
        if (worm.Brood.Count >= worm.MaxBrood)
            return false;

        _popup.PopupEntity(Loc.GetString("forge-leviathan-worm-brood"), uid, PopupType.MediumCaution);
        _audio.PlayPvs(worm.SoundRoar, uid);

        var origin = Transform(uid).Coordinates;
        var toSpawn = Math.Min(worm.BroodCount, worm.MaxBrood - worm.Brood.Count);
        for (var i = 0; i < toSpawn; i++)
        {
            var offset = _random.NextVector2(0.6f, worm.BroodSpread);
            var spawned = Spawn(worm.BroodPrototype, origin.Offset(offset));
            worm.Brood.Add(spawned);
        }

        worm.NextBrood = _timing.CurTime + worm.BroodCooldown;
        return true;
    }

    private void Burst(EntityUid uid, VoidWormComponent worm, MapCoordinates mapCoords, EntityCoordinates spawnCoords)
    {
        Spawn("EffectEmpBlast", spawnCoords);

        foreach (var target in _lookup.GetEntitiesInRange(mapCoords, worm.WarpBurstRange))
        {
            if (!CanAffect(uid, target))
                continue;

            _damageable.TryChangeDamage(target, worm.WarpDamage, origin: uid);
        }
    }

    private void TryRam(EntityUid uid, VoidWormComponent worm, float? impactSpeed = null)
    {
        if (_timing.CurTime < worm.NextRam)
            return;

        worm.NextRam = _timing.CurTime + worm.RamInterval;
        var coords = _transform.GetMapCoordinates(uid);

        // No hull in range — nothing to chew, nothing to announce.
        if (!HasSmashableGridNear(coords, MathF.Max(worm.SwallowRadius, worm.RamRadius)))
            return;

        var speed = impactSpeed ?? worm.LastSpeed;
        var dir = worm.LastVelocity;
        if (dir.LengthSquared() > 0.01f)
            dir = dir.Normalized();
        else
            dir = Vector2.Zero;
        if (TryComp(uid, out PhysicsComponent? body))
            speed = MathF.Max(speed, body.LinearVelocity.Length());

        if (speed >= worm.SwallowSpeed)
        {
            _smash.Swallow(uid, coords, worm.SwallowRadius);
            if (dir != Vector2.Zero && worm.SwallowReach > 0f)
            {
                var step = MathF.Max(1.6f, worm.SwallowRadius * 0.65f);
                for (var d = step; d <= worm.SwallowReach; d += step)
                {
                    _smash.Swallow(uid,
                        new MapCoordinates(coords.Position + dir * d, coords.MapId),
                        worm.SwallowRadius);
                }
            }

            if (_timing.CurTime >= worm.NextSwallowPopup)
            {
                worm.NextSwallowPopup = _timing.CurTime + TimeSpan.FromSeconds(6);
                _popup.PopupEntity(Loc.GetString("forge-leviathan-worm-swallow"), uid, PopupType.LargeCaution);
                _audio.PlayPvs(worm.SoundRoar, uid);
            }

            return;
        }

        _smash.Chew(uid, coords, worm.RamRadius);
    }

    private bool HasSmashableGridNear(MapCoordinates coords, float radius)
    {
        var grids = new List<Entity<MapGridComponent>>();
        var half = new Vector2(radius, radius);
        _map.FindGridsIntersecting(coords.MapId, new Box2(coords.Position - half, coords.Position + half), ref grids, includeMap: false);
        foreach (var grid in grids)
        {
            if (!LeviathanSafety.IsForbiddenGrid(EntityManager, grid.Owner))
                return true;
        }

        return false;
    }

    private void TryWrapCrush(EntityUid uid, VoidWormComponent worm)
    {
        if (_timing.CurTime < worm.NextCrush)
            return;

        worm.NextCrush = _timing.CurTime + worm.CrushInterval;

        var grids = new Dictionary<EntityUid, WrapTally>();
        var mapId = Transform(uid).MapID;
        TallyWrap(mapId, _transform.GetWorldPosition(uid), worm.WrapMargin, grids);
        foreach (var point in worm.Path)
        {
            if (!point.Alive)
                continue;

            TallyWrap(mapId, point.Position, worm.WrapMargin, grids);
        }

        var minHits = Math.Max(6, (int) MathF.Ceiling(CountAlive(worm) * worm.WrapCoverage));
        foreach (var (gridUid, tally) in grids)
        {
            if (tally.Count < minHits || tally.Quadrants != 0b1111)
                continue;

            if (!HasComp<MapGridComponent>(gridUid))
                continue;

            if (_timing.CurTime >= worm.NextCrushPopup)
            {
                _popup.PopupEntity(Loc.GetString("forge-leviathan-worm-crush"), uid, PopupType.LargeCaution);
                _audio.PlayPvs(worm.SoundCoil, uid);
                worm.NextCrushPopup = _timing.CurTime + TimeSpan.FromSeconds(8);
            }

            CrushAround(uid, _transform.GetMapCoordinates(uid), worm);
            foreach (var point in worm.Path)
            {
                if (!point.Alive)
                    continue;

                CrushAround(uid, new MapCoordinates(point.Position, mapId), worm);
            }

            break;
        }
    }

    private void CrushAround(EntityUid user, MapCoordinates origin, VoidWormComponent worm)
    {
        _smash.Crush(user, origin, worm.CrushRadius, worm.CrushDamage);
    }

    private void TallyWrap(MapId mapId, Vector2 pos, float margin, Dictionary<EntityUid, WrapTally> grids)
    {
        var nearby = new List<Entity<MapGridComponent>>();
        var box = new Box2(pos - new Vector2(margin, margin), pos + new Vector2(margin, margin));
        _map.FindGridsIntersecting(mapId, box, ref nearby, includeMap: false);
        foreach (var found in nearby)
            Accrue(found.Owner, found.Comp, pos, margin, grids);
    }

    private void Accrue(EntityUid gridUid, MapGridComponent grid, Vector2 worldPos, float margin, Dictionary<EntityUid, WrapTally> grids)
    {
        if (!_smash.TryGetGridAabb(gridUid, grid, out var aabb))
            return;

        var expanded = aabb.Enlarged(margin);
        if (!expanded.Contains(worldPos))
            return;

        if (!grids.TryGetValue(gridUid, out var tally))
            tally = new WrapTally();

        tally.Count++;
        var center = aabb.Center;
        if (worldPos.X >= center.X)
            tally.Quadrants |= 0b0001;
        else
            tally.Quadrants |= 0b0010;
        if (worldPos.Y >= center.Y)
            tally.Quadrants |= 0b0100;
        else
            tally.Quadrants |= 0b1000;

        grids[gridUid] = tally;
    }

    private void UpdateChain(EntityUid uid, VoidWormComponent worm)
    {
        FaceMovement(uid);

        var prev = _transform.GetWorldPosition(uid);
        var prevRot = _transform.GetWorldRotation(uid);
        var spacing = MathF.Max(0.5f, worm.SegmentSpacing);

        for (var i = 0; i < worm.Path.Count; i++)
        {
            var point = worm.Path[i];
            if (!point.Alive)
                continue;

            var away = point.Position - prev;
            if (away.LengthSquared() < 0.0001f)
                away = -prevRot.ToVec();

            var pos = prev + away.Normalized() * spacing;
            var towardHead = prev - pos;
            var angle = towardHead.LengthSquared() > 0.0001f
                ? towardHead.ToWorldAngle()
                : prevRot;

            point.Position = pos;
            point.Angle = angle;
            worm.Path[i] = point;

            prev = pos;
            prevRot = angle;
        }
    }

    private void SnapChain(EntityUid uid, VoidWormComponent worm, Vector2 headPos, Vector2 forward)
    {
        if (forward.LengthSquared() < 0.0001f)
            forward = Vector2.UnitX;
        else
            forward = forward.Normalized();

        _transform.SetWorldPosition(uid, headPos);
        _transform.SetWorldRotation(uid, forward.ToWorldAngle());

        var back = -forward;
        var spacing = MathF.Max(0.5f, worm.SegmentSpacing);
        var aliveIndex = 0;
        for (var i = 0; i < worm.Path.Count; i++)
        {
            var point = worm.Path[i];
            if (!point.Alive)
                continue;

            aliveIndex++;
            point.Position = headPos + back * spacing * aliveIndex;
            point.Angle = forward.ToWorldAngle();
            worm.Path[i] = point;
        }
    }

    private void FaceMovement(EntityUid uid)
    {
        if (!TryComp(uid, out PhysicsComponent? physics))
            return;

        var vel = physics.LinearVelocity;
        if (vel.LengthSquared() < 0.04f)
            return;

        _transform.SetWorldRotation(uid, vel.ToWorldAngle());
    }

    private void SplitAt(Entity<VoidWormComponent> head, int deadIndex)
    {
        var worm = head.Comp;
        if (deadIndex < 0 || deadIndex >= worm.Path.Count)
            return;

        var frontPath = new List<VoidWormPathPoint>();
        var frontHealth = new List<float>();
        var backPath = new List<VoidWormPathPoint>();
        var backHealth = new List<float>();

        for (var i = 0; i < worm.Path.Count; i++)
        {
            if (i == deadIndex || !worm.Path[i].Alive)
                continue;

            if (i < deadIndex)
            {
                frontPath.Add(worm.Path[i]);
                frontHealth.Add(i < worm.SegmentHealth.Count ? worm.SegmentHealth[i] : worm.SegmentMinHealth);
            }
            else
            {
                backPath.Add(worm.Path[i]);
                backHealth.Add(i < worm.SegmentHealth.Count ? worm.SegmentHealth[i] : worm.SegmentMinHealth);
            }
        }

        ClearHitboxes(worm);
        worm.Path.Clear();
        worm.SegmentHealth.Clear();
        worm.Path.AddRange(frontPath);
        worm.SegmentHealth.AddRange(frontHealth);
        worm.SegmentCount = worm.Path.Count;
        SyncHitboxes(head, worm);
        Dirty(head, worm);

        _popup.PopupEntity(Loc.GetString("forge-leviathan-worm-split"), head, PopupType.LargeCaution);
        _audio.PlayPvs(worm.SoundRoar, head);

        if (backPath.Count == 0)
            return;

        SpawnFragment(head, worm, backPath, backHealth);
    }

    private void PromoteRemainder(EntityUid deadHead, VoidWormComponent worm)
    {
        CompactAlive(worm);
        if (worm.Path.Count == 0)
        {
            ClearHitboxes(worm);
            Dirty(deadHead, worm);
            return;
        }

        var path = worm.Path.ToList();
        var health = worm.SegmentHealth.ToList();
        while (health.Count < path.Count)
            health.Add(worm.SegmentMinHealth);

        ClearBody(worm);
        Dirty(deadHead, worm);
        SpawnFragment(deadHead, worm, path, health);
    }

    private void SpawnFragment(
        EntityUid sourceUid,
        VoidWormComponent source,
        List<VoidWormPathPoint> path,
        List<float> health
    )
    {
        if (path.Count == 0)
            return;

        var mapId = Transform(sourceUid).MapID;
        if (mapId == MapId.Nullspace)
            return;

        var seed = path[0];
        var coords = new MapCoordinates(seed.Position, mapId);
        var uid = EntityManager.CreateEntityUninitialized(source.HeadPrototype, coords);
        var worm = EnsureComp<VoidWormComponent>(uid);
        worm.IsFragment = true;
        if (_thresholds.TryGetThresholdForState(sourceUid, MobState.Dead, out var sourceDead))
            worm.FragmentHealth = (int) sourceDead.Value;

        // The kill was already announced when the head died / the body split; fragments stay silent.
        RemComp<LeviathanKillAnnounceComponent>(uid);
        worm.HeadPrototype = source.HeadPrototype;
        worm.HitboxPrototype = source.HitboxPrototype;
        worm.SegmentSpacing = source.SegmentSpacing;
        worm.SpriteScale = source.SpriteScale;
        worm.SegmentHitRadius = source.SegmentHitRadius;
        worm.HuntSpeed = source.HuntSpeed;
        worm.HuntAcceleration = source.HuntAcceleration;
        worm.PassMin = source.PassMin;
        worm.PassMax = source.PassMax;
        worm.MinHealth = source.MinHealth;
        worm.MaxHealth = source.MaxHealth;
        worm.SegmentMinHealth = source.SegmentMinHealth;
        worm.SegmentMaxHealth = source.SegmentMaxHealth;
        worm.MinSegments = source.MinSegments;
        worm.MaxSegments = source.MaxSegments;

        worm.Path.Clear();
        worm.SegmentHealth.Clear();
        ClearHitboxes(worm);

        _transform.SetWorldPosition(uid, seed.Position);
        _transform.SetWorldRotation(uid, seed.Angle);

        for (var i = 1; i < path.Count; i++)
        {
            worm.Path.Add(path[i]);
            worm.SegmentHealth.Add(i < health.Count ? health[i] : source.SegmentMinHealth);
        }

        worm.SegmentCount = worm.Path.Count;
        EntityManager.InitializeAndStartEntity(uid);
        Dirty(uid, worm);
    }

    private void SyncHitboxes(EntityUid uid, VoidWormComponent worm)
    {
        while (worm.Hitboxes.Count < worm.Path.Count)
            worm.Hitboxes.Add(EntityUid.Invalid);
        while (worm.Hitboxes.Count > worm.Path.Count)
        {
            var last = worm.Hitboxes[^1];
            worm.Hitboxes.RemoveAt(worm.Hitboxes.Count - 1);
            if (last.IsValid() && Exists(last))
                QueueDel(last);
        }

        var mapId = Transform(uid).MapID;
        for (var i = 0; i < worm.Path.Count; i++)
        {
            var point = worm.Path[i];
            var hitbox = worm.Hitboxes[i];

            if (!point.Alive)
            {
                if (hitbox.IsValid() && Exists(hitbox))
                    QueueDel(hitbox);
                worm.Hitboxes[i] = EntityUid.Invalid;
                continue;
            }

            if (!hitbox.IsValid() || !Exists(hitbox))
            {
                hitbox = Spawn(worm.HitboxPrototype, new MapCoordinates(point.Position, mapId));
                worm.Hitboxes[i] = hitbox;
                var box = EnsureComp<VoidWormHitboxComponent>(hitbox);
                box.Worm = uid;
                box.Index = i;
                Dirty(hitbox, box);
            }
            else if (TryComp(hitbox, out VoidWormHitboxComponent? box))
            {
                if (box.Worm != uid || box.Index != i)
                {
                    box.Worm = uid;
                    box.Index = i;
                    Dirty(hitbox, box);
                }
            }

            _transform.SetWorldPosition(hitbox, point.Position);
            _transform.SetWorldRotation(hitbox, point.Angle);
        }
    }

    private void ClearBody(VoidWormComponent worm)
    {
        ClearHitboxes(worm);
        worm.Path.Clear();
        worm.SegmentHealth.Clear();
        worm.SegmentCount = 0;
    }

    private void ClearHitboxes(VoidWormComponent worm)
    {
        foreach (var hitbox in worm.Hitboxes)
        {
            if (hitbox.IsValid() && Exists(hitbox))
                QueueDel(hitbox);
        }

        worm.Hitboxes.Clear();
    }

    private static void CompactAlive(VoidWormComponent worm)
    {
        var path = new List<VoidWormPathPoint>();
        var health = new List<float>();
        for (var i = 0; i < worm.Path.Count; i++)
        {
            if (!worm.Path[i].Alive)
                continue;

            path.Add(worm.Path[i]);
            health.Add(i < worm.SegmentHealth.Count ? worm.SegmentHealth[i] : 0f);
        }

        worm.Path.Clear();
        worm.SegmentHealth.Clear();
        worm.Path.AddRange(path);
        worm.SegmentHealth.AddRange(health);
        worm.SegmentCount = worm.Path.Count;
    }

    private static int CountAlive(VoidWormComponent worm)
    {
        var count = 0;
        foreach (var point in worm.Path)
        {
            if (point.Alive)
                count++;
        }

        return count;
    }

    private static bool TryFindNearestAliveSegment(
        VoidWormComponent worm,
        Vector2 origin,
        out int index,
        out Vector2 position
    )
    {
        index = -1;
        position = default;
        var best = float.MaxValue;
        for (var i = 0; i < worm.Path.Count; i++)
        {
            var point = worm.Path[i];
            if (!point.Alive)
                continue;

            var dist = (point.Position - origin).LengthSquared();
            if (dist >= best)
                continue;

            best = dist;
            index = i;
            position = point.Position;
        }

        return index >= 0;
    }

    private void MaybeDirtyPath(EntityUid uid, VoidWormComponent worm)
    {
        if (_timing.CurTime < worm.NextPathSync)
            return;

        worm.NextPathSync = _timing.CurTime + PathSyncInterval;
        Dirty(uid, worm);
    }

    private void PruneBrood(VoidWormComponent worm)
    {
        worm.Brood.RemoveAll(ent => !Exists(ent) || Deleted(ent) || _mobState.IsDead(ent));
    }

    private bool TryGetPrey(EntityUid uid, float range, out EntityUid prey)
    {
        prey = default;
        foreach (var target in _lookup.GetEntitiesInRange(uid, range))
        {
            if (!CanAffect(uid, target))
                continue;

            if (!TryComp(target, out MobStateComponent? mob) || mob.CurrentState == MobState.Dead)
                continue;

            prey = target;
            return true;
        }

        return false;
    }

    private bool IsRamTarget(EntityUid uid)
    {
        if (HasComp<MapGridComponent>(uid))
            return !LeviathanSafety.IsForbiddenGrid(EntityManager, uid);

        var xform = Transform(uid);
        if (!xform.Anchored || xform.GridUid is not { } grid)
            return false;

        return !LeviathanSafety.IsForbiddenGrid(EntityManager, grid);
    }

    private bool CanAffect(EntityUid user, EntityUid target)
    {
        if (target == user)
            return false;

        if (HasComp<GhostComponent>(target) ||
            HasComp<MapGridComponent>(target) ||
            HasComp<MapComponent>(target) ||
            HasComp<VoidWormHitboxComponent>(target) ||
            HasComp<VoidWormSegmentComponent>(target) ||
            HasComp<VoidDrakeComponent>(target) ||
            HasComp<VoidWormComponent>(target) ||
            HasComp<VoidMedusaComponent>(target) ||
            HasComp<VoidMedusaPolypComponent>(target) ||
            LeviathanSafety.IsLeviathanKin(EntityManager, target))
            return false;

        var grid = Transform(target).GridUid;
        if (grid != null && LeviathanSafety.IsForbiddenGrid(EntityManager, grid.Value))
            return false;

        return true;
    }

    private bool IsPlayerControlled(EntityUid uid)
    {
        return TryComp(uid, out MindContainerComponent? mind) && mind.HasMind;
    }

    private struct WrapTally
    {
        public int Count;
        public int Quadrants;
    }
}
