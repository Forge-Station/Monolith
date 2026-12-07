using System.Numerics;
using Content.Shared.Actions;
using Content.Shared.Camera;
using Content.Shared.Damage.Systems;
using Content.Shared.Stunnable;
using Content.Shared.Throwing;
using Content.Shared.Weapons.Melee;
using Content.Shared.Weapons.Melee.Events;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Network;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Timing;

namespace Content.Shared._WF.BlackFlash;

public sealed partial class BlackFlashSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private INetManager _net = default!;
    [Dependency] private SharedActionsSystem _actions = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedCameraRecoilSystem _recoil = default!;
    [Dependency] private SharedMeleeWeaponSystem _melee = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private ThrowingSystem _throwing = default!;
    [Dependency] private StaminaSystem _stamina = default!;
    [Dependency] private EntityQuery<BlackFlashComponent> _blackFlashQuery = default!;

    public override void Initialize()
    {
        SubscribeLocalEvent<BlackFlashComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<BlackFlashComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<BlackFlashComponent, BlackFlashActionEvent>(OnAction);
        SubscribeLocalEvent<BlackFlashArmedComponent, MeleeHitEvent>(OnMeleeHit);
    }

    private void OnStartup(Entity<BlackFlashComponent> ent, ref ComponentStartup args)
    {
        // Organ effects attach this component at runtime, including after the body has loaded.
        // Only the server creates the action; the client receives it via action replication.
        if (!_net.IsServer)
            return;

        if (!_actions.AddAction(ent, ref ent.Comp.ActionEntity, ent.Comp.Action))
        {
            Log.Warning($"Could not grant {ent.Comp.Action} to {ToPrettyString(ent.Owner)}.");
            return;
        }

        Dirty(ent);
    }

    private void OnShutdown(Entity<BlackFlashComponent> ent, ref ComponentShutdown args)
    {
        if (!_net.IsServer || ent.Comp.ActionEntity is not { } action)
            return;

        _actions.RemoveAction(action);
        QueueDel(action);
        ent.Comp.ActionEntity = null;
    }

    private void OnAction(Entity<BlackFlashComponent> ent, ref BlackFlashActionEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = true;

        if (!_melee.TryGetWeapon(ent, out var weapon, out _))
            return;

        if (HasComp<BlackFlashArmedComponent>(weapon))
        {
            RemComp<BlackFlashArmedComponent>(weapon);
            _actions.SetToggled(ent.Comp.ActionEntity, false);
            return;
        }

        var armed = EnsureComp<BlackFlashArmedComponent>(weapon);
        armed.User = ent;
        Dirty(weapon, armed);

        _actions.SetToggled(ent.Comp.ActionEntity, true);
    }

    private void OnMeleeHit(Entity<BlackFlashArmedComponent> weapon, ref MeleeHitEvent args)
    {
        if (!args.IsHit || args.User != weapon.Comp.User)
            return;

        if (!_blackFlashQuery.TryComp(args.User, out var flash))
            return;

        if (flash.EmptyHandedOnly && args.Weapon != args.User)
            return;

        if (args.HitEntities.Count == 0)
        {
            Lapse(weapon, weapon.Comp, args.Direction);
            return;
        }

        RemComp<BlackFlashArmedComponent>(weapon);

        // WOLFGATE: apply configured flat damage after melee modifiers
        args.PostModifierDamage += flash.Damage;

        var origin = _transform.GetWorldPosition(args.User);
        foreach (var target in args.HitEntities)
        {
            Detonate(args.User, flash, target, Facing(args.User, _transform.GetWorldPosition(target) - origin));
        }

        _actions.SetToggled(flash.ActionEntity, false);
        _actions.SetCooldown(flash.ActionEntity, flash.HitCooldown);
        _audio.PlayPredicted(flash.HitSound, args.User, args.User);
    }

    private void Detonate(EntityUid user, BlackFlashComponent settings, EntityUid target, Vector2 direction)
    {
        _stun.TryParalyze(target, settings.StunTime, false);

        var hitstop = EnsureComp<BlackFlashHitstopComponent>(target);
        hitstop.LaunchAt = _timing.CurTime + settings.Hitstop;
        hitstop.Direction = direction;
        hitstop.Distance = settings.ThrowDistance;
        hitstop.Speed = settings.ThrowSpeed;
        hitstop.User = user;
        Dirty(target, hitstop);

        _recoil.KickCamera(target, direction * 0.35f);
        _recoil.KickCamera(user, direction * 0.2f);

        var frames = EnsureComp<BlackFlashImpactFramesComponent>(user);
        frames.Start = _timing.CurTime;
        Dirty(user, frames);

        SpawnBurst(settings.HitEffect, user, direction);

        _stamina.TakeStaminaDamage(user, settings.StaminaCost);
    }

    private void Lapse(EntityUid weapon, BlackFlashArmedComponent armed, Vector2? direction)
    {
        var user = armed.User;
        RemComp<BlackFlashArmedComponent>(weapon);

        if (!_blackFlashQuery.TryComp(user, out var flash))
            return;

        _actions.SetToggled(flash.ActionEntity, false);
        _actions.SetCooldown(flash.ActionEntity, flash.MissCooldown);

        Fumble(user, flash, direction);
    }

    private void Fumble(EntityUid user, BlackFlashComponent settings, Vector2? direction)
    {
        _audio.PlayPredicted(settings.MissSound, user, user);
        SpawnBurst(settings.MissEffect, user, Facing(user, direction ?? Vector2.Zero));
    }

    private void SpawnBurst(string proto, EntityUid at, Vector2 direction)
    {
        var effect = PredictedSpawnAttachedTo(proto, Transform(at).Coordinates);
        _transform.SetWorldRotation(effect, new Angle(direction));

        var burst = Comp<BlackFlashEffectComponent>(effect);
        burst.Start = _timing.CurTime;
        burst.Seed = (_timing.CurTick.Value * 31u + (uint)Math.Abs(GetNetEntity(at).Id)) % 1000u / 1000f;
        Dirty(effect, burst);
    }

    private Vector2 Facing(EntityUid user, Vector2 direction)
    {
        return direction.LengthSquared() > 0f
            ? direction.Normalized()
            : _transform.GetWorldRotation(user).ToWorldVec();
    }

    public override void Update(float frameTime)
    {
        var now = _timing.CurTime;

        var armed = EntityQueryEnumerator<BlackFlashArmedComponent>();
        while (armed.MoveNext(out var uid, out var comp))
        {
            if (!_blackFlashQuery.TryComp(comp.User, out var flash))
            {
                RemCompDeferred<BlackFlashArmedComponent>(uid);
                continue;
            }

            if (!_melee.TryGetWeapon(comp.User, out var current, out _) || current == uid)
                continue;

            RemCompDeferred<BlackFlashArmedComponent>(uid);
            _actions.SetToggled(flash.ActionEntity, false);
        }

        var frames = EntityQueryEnumerator<BlackFlashImpactFramesComponent>();
        while (frames.MoveNext(out var uid, out var comp))
        {
            if (now >= comp.Start + comp.Total)
                RemCompDeferred<BlackFlashImpactFramesComponent>(uid);
        }

        var frozen = EntityQueryEnumerator<BlackFlashHitstopComponent, PhysicsComponent>();
        while (frozen.MoveNext(out var uid, out var comp, out var body))
        {
            if (now < comp.LaunchAt)
            {
                _physics.SetLinearVelocity(uid, Vector2.Zero, body: body);
                _physics.SetAngularVelocity(uid, 0f, body: body);
                continue;
            }

            RemCompDeferred<BlackFlashHitstopComponent>(uid);
            _throwing.TryThrow(uid, comp.Direction * comp.Distance, comp.Speed, comp.User,
                unanchor: ThrowingUnanchorStrength.Unanchorable);
        }
    }
}
