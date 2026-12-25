using System.Numerics;
using Content.Server._Mono.FireControl;
using Content.Server.Weapons.Ranged.Systems;
using Content.Shared.Physics;
using Content.Shared.Weapons.Ranged.Components;
using Content.Shared.Weapons.Ranged.Systems;
using Robust.Server.GameObjects;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Timing;

namespace Content.Server._Forge.ShipWeapons;

/// <summary>
/// Turns the first trigger pull into a wind-up, then releases the burst at the latest aim point.
/// </summary>
public sealed partial class ChargedBeamGunSystem : EntitySystem
{
    private static readonly TimeSpan GlowInterval = TimeSpan.FromSeconds(0.25);
    private const float OwnHullCheckRange = 500f;

    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private FireControlSystem _fireControl = default!;
    [Dependency] private GunSystem _gun = default!;
    [Dependency] private PointLightSystem _light = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<ChargedBeamGunComponent, AttemptShootEvent>(OnAttemptShoot);
        SubscribeLocalEvent<ChargedBeamGunComponent, GunShotEvent>(OnGunShot);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<ChargedBeamGunComponent, GunComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var beam, out var gun, out var xform))
        {
            if (beam.ChargedAt is not { } chargedAt)
                continue;

            if (now < chargedAt)
            {
                UpdateGlow(uid, beam, chargedAt - now);
                continue;
            }

            // The gun system runs the rest of a burst by itself.
            if (gun.BurstActivated)
                continue;

            if (now > chargedAt + beam.ReleaseWindow || !xform.Anchored)
            {
                Reset(uid, beam);
                continue;
            }

            if (gun.ShootCoordinates is not { } target || !target.IsValid(EntityManager))
                continue;

            if (xform.GridUid is { } grid && !_fireControl.CanFireWeapons(grid))
                continue;

            _gun.AttemptShoot(uid, uid, gun, target);
        }
    }

    private void OnAttemptShoot(Entity<ChargedBeamGunComponent> ent, ref AttemptShootEvent args)
    {
        if (args.Cancelled || !TryComp<GunComponent>(ent, out var gun))
            return;

        if (!IsClearOfOwnHull(ent, gun))
        {
            args.Cancelled = true;
            return;
        }

        if (ent.Comp.ChargedAt is { } chargedAt)
        {
            args.Cancelled = _timing.CurTime < chargedAt;
            return;
        }

        args.Cancelled = true;
        if (!TryComp<HitscanBatteryAmmoProviderComponent>(ent, out var ammo) || ammo.Shots < gun.ShotsPerBurstModified)
            return;

        ent.Comp.ChargedAt = _timing.CurTime + ent.Comp.ChargeTime;
        ent.Comp.NextGlow = _timing.CurTime;
        _audio.PlayPvs(ent.Comp.ChargeSound, ent);
        _light.SetEnabled(ent, true);
    }

    private void OnGunShot(Entity<ChargedBeamGunComponent> ent, ref GunShotEvent args)
    {
        if (TryComp<GunComponent>(ent, out var gun) && !gun.BurstActivated)
            Reset(ent, ent.Comp);
    }

    private void Reset(EntityUid uid, ChargedBeamGunComponent beam)
    {
        beam.ChargedAt = null;
        _light.SetEnabled(uid, false);
    }

    private void UpdateGlow(EntityUid uid, ChargedBeamGunComponent beam, TimeSpan remaining)
    {
        if (_timing.CurTime < beam.NextGlow)
            return;

        beam.NextGlow = _timing.CurTime + GlowInterval;
        var progress = 1f - (float) (remaining / beam.ChargeTime);
        _light.SetEnergy(uid, beam.GlowEnergy * Math.Clamp(progress, 0.1f, 1f));
    }

    /// <summary>
    /// Fire control only checks this on the trigger pull, and the ship can turn during the wind-up.
    /// </summary>
    private bool IsClearOfOwnHull(EntityUid uid, GunComponent gun)
    {
        if (gun.ShootCoordinates is not { } target || !target.IsValid(EntityManager))
            return false;

        if (Transform(uid).GridUid is not { } grid)
            return true;

        var origin = _transform.GetMapCoordinates(uid);
        var offset = _transform.ToMapCoordinates(target).Position - origin.Position;
        var distance = offset.Length();
        if (distance <= 0.01f)
            return false;

        var ray = new CollisionRay(origin.Position, offset / distance, (int) (CollisionGroup.Opaque | CollisionGroup.Impassable));
        var hits = _physics.IntersectRayWithPredicate(origin.MapId, ray, uid,
            (hit, self) => hit == self || Transform(hit).GridUid != grid, MathF.Min(distance, OwnHullCheckRange));

        foreach (var _ in hits)
            return false;

        return true;
    }
}
