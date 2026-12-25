using System.Numerics;
using Content.Server._Forge.Leviathans;
using Content.Server.Explosion.EntitySystems;
using Content.Server.Shuttles.Components;
using Content.Shared._Crescent.ShipShields;
using Content.Shared.Projectiles;
using Content.Shared.Shuttles.Components;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Systems;

namespace Content.Server._Forge.ShipWeapons;

public sealed partial class GridRepulseOnTriggerSystem : EntitySystem
{
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<GridRepulseOnTriggerComponent, TriggerEvent>(OnTrigger);
    }

    private void OnTrigger(Entity<GridRepulseOnTriggerComponent> ent, ref TriggerEvent args)
    {
        if (ent.Comp.Spent || args.User is not { } hit || TerminatingOrDeleted(hit) || HasComp<ShipShieldComponent>(hit))
            return;

        // Same rule as the leviathans: stations, POIs and anchored outposts are never moved.
        if (Transform(hit).GridUid is not { } grid || !HasComp<ShuttleComponent>(grid) ||
            LeviathanSafety.IsForbiddenGrid(EntityManager, grid) ||
            !TryComp<PhysicsComponent>(grid, out var body) || body.BodyType != BodyType.Dynamic || body.Mass <= 0f)
            return;

        var origin = _transform.GetWorldPosition(ent);
        if (TryComp<ProjectileComponent>(ent, out var projectile) && projectile.Weapon is { } weapon && !TerminatingOrDeleted(weapon))
        {
            if (Transform(weapon).GridUid == grid)
                return;

            origin = _transform.GetWorldPosition(weapon);
        }

        var away = _lookup.GetWorldAABB(grid).Center - origin;
        if (away.LengthSquared() < 0.01f)
            return;

        ent.Comp.Spent = true;
        var direction = Vector2.Normalize(away);
        var room = ent.Comp.MaxSpeed - Vector2.Dot(body.LinearVelocity, direction);
        if (room <= 0f)
            return;

        var gain = MathF.Min(ent.Comp.Impulse / body.Mass, room);
        _physics.ApplyLinearImpulse(grid, direction * gain * body.Mass, body: body);
    }
}
