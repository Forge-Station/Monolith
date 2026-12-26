using Content.Shared._Forge.Weapons; // Forge-Change
using Content.Shared.Damage;
using Content.Shared.Shuttles.Components; // Forge-Change
using Content.Shared.Weapons.Hitscan.Components;
using Content.Shared.Weapons.Hitscan.Events;

namespace Content.Shared.Weapons.Hitscan.Systems;

public sealed partial class HitscanBasicDamageSystem : EntitySystem
{
    [Dependency] private DamageableSystem _damage = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<HitscanBasicDamageComponent, HitscanRaycastFiredEvent>(OnHitscanHit, after: [ typeof(HitscanReflectSystem) ]);
    }

    private void OnHitscanHit(Entity<HitscanBasicDamageComponent> ent, ref HitscanRaycastFiredEvent args)
    {
        if (args.Canceled) // Mono
            return;

        // Forge-Change-Start: damage every struck entity again, so piercing beams, dodges and mining pulses work
        foreach (var hitEntity in args.HitEntities)
        {
            var dmg = ent.Comp.Damage * _damage.UniversalHitscanDamageModifier;

            // mining beams deal reduced damage to ships (hull/armor on shuttle grids)
            if (TryComp<HitscanShipDamageMultiplierComponent>(ent, out var shipMult)
                && Transform(hitEntity).GridUid is { } hitGrid
                && HasComp<ShuttleComponent>(hitGrid))
            {
                dmg *= shipMult.Multiplier;
            }

            // The beam is the tool, for plates, shields and wounds
            var damageDealt = _damage.TryChangeDamage(hitEntity, dmg, origin: args.Gun, armorPenetration: ent.Comp.ArmorPenetration, ignoreResistances: ent.Comp.IgnoreResistances, tool: ent.Owner); // Mono - AP

            if (damageDealt == null)
                continue;

            var damageEvent = new HitscanDamageDealtEvent
            {
                Target = hitEntity,
                DamageDealt = damageDealt,
            };

            RaiseLocalEvent(ent, ref damageEvent);
        }
        // Forge-Change-End
    }
}
