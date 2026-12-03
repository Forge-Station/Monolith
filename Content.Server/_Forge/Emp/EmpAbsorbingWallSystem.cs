using System.Numerics;
using Content.Shared._Forge.Emp;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.Emp;
using Content.Shared.Physics;
using Robust.Shared.Map;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Systems;

namespace Content.Server._Forge.Emp;

/// <summary>
/// EMP lattice walls drink pulse energy and cancel EmpAttempt for entities shielded behind them.
/// </summary>
public sealed class EmpAbsorbingWallSystem : EntitySystem
{
    [Dependency] private readonly DamageableSystem _damageable = default!;
    [Dependency] private readonly EntityLookupSystem _lookup = default!;
    [Dependency] private readonly SharedPhysicsSystem _physics = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<BeforeEmpPulseEvent>(OnBeforeEmpPulse);
        SubscribeLocalEvent<EmpProtectionCheckEvent>(OnEmpProtectionCheck);
    }

    private void OnBeforeEmpPulse(ref BeforeEmpPulseEvent args)
    {
        if (args.EnergyConsumption <= 0f || args.Range <= 0f)
            return;

        var energy = args.EnergyConsumption;
        foreach (var uid in _lookup.GetEntitiesInRange(args.Epicenter, args.Range))
        {
            if (!TryComp<EmpAbsorbingWallComponent>(uid, out var wall))
                continue;

            if (energy <= 0f)
                break;

            var absorbed = energy * Math.Clamp(wall.AbsorbFraction, 0f, 1f);
            energy -= absorbed;

            if (absorbed > 0f)
                ApplyAbsorbDamage(uid, wall);
        }

        args.EnergyConsumption = Math.Max(0f, energy);
    }

    private void OnEmpProtectionCheck(ref EmpProtectionCheckEvent args)
    {
        if (args.Cancelled || args.Epicenter == null)
            return;

        var targetXform = Transform(args.Target);
        if (targetXform.GridUid is not { } grid)
            return;

        var epicenter = args.Epicenter.Value;
        var targetMap = _transform.GetMapCoordinates(args.Target, targetXform);
        if (epicenter.MapId != targetMap.MapId)
            return;

        var direction = targetMap.Position - epicenter.Position;
        var distance = direction.Length();
        if (distance < 0.01f)
            return;

        var ray = new CollisionRay(epicenter.Position, direction / distance, (int) CollisionGroup.Impassable);
        var results = _physics.IntersectRay(epicenter.MapId, ray, distance, ignoredEnt: null, returnOnFirstHit: false);

        foreach (var result in results)
        {
            if (!TryComp<EmpAbsorbingWallComponent>(result.HitEntity, out var wall))
                continue;

            if (Transform(result.HitEntity).GridUid != grid)
                continue;

            if (result.Distance + 0.05f >= distance)
                continue;

            args.Cancelled = true;
            ApplyAbsorbDamage(result.HitEntity, wall);
            return;
        }

        // Fallback: adjacent lattice wall roughly between epicenter and target.
        foreach (var uid in _lookup.GetEntitiesInRange(targetMap, 1.6f))
        {
            if (!TryComp<EmpAbsorbingWallComponent>(uid, out _))
                continue;

            if (Transform(uid).GridUid != grid)
                continue;

            var wallMap = _transform.GetMapCoordinates(uid);
            var wallToTarget = targetMap.Position - wallMap.Position;
            if (wallToTarget.LengthSquared() > 2.5f)
                continue;

            var epicenterToTarget = Vector2.Normalize(direction);
            var epicenterToWall = wallMap.Position - epicenter.Position;
            if (epicenterToWall.LengthSquared() < 0.01f)
                continue;

            if (Vector2.Dot(Vector2.Normalize(epicenterToWall), epicenterToTarget) > 0.55f)
            {
                args.Cancelled = true;
                return;
            }
        }
    }

    private void ApplyAbsorbDamage(EntityUid uid, EmpAbsorbingWallComponent wall)
    {
        if (wall.AbsorbDamage.GetTotal() <= 0)
            return;

        _damageable.TryChangeDamage(uid, wall.AbsorbDamage, ignoreResistances: true);
    }
}
