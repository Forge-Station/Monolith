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
        if (args.Canceled || args.HitEntity == null)
            return;

        var dmg = ent.Comp.Damage * _damage.UniversalHitscanDamageModifier;

        // Forge-Change-Start: mining beams deal reduced damage to ships (hull/armor on shuttle grids)
        if (TryComp<HitscanShipDamageMultiplierComponent>(ent, out var shipMult)
            && Transform(args.HitEntity.Value).GridUid is { } hitGrid
            && HasComp<ShuttleComponent>(hitGrid))
        {
            dmg *= shipMult.Multiplier;
        }
        // Forge-Change-End

        var damageDealt = _damage.TryChangeDamage(args.HitEntity, dmg, origin: args.Gun, armorPenetration: ent.Comp.ArmorPenetration, ignoreResistances: ent.Comp.IgnoreResistances, tool: ent.Owner); // Mono - AP // Forge-Change: the beam is the tool, for plates, shields and wounds

        if (damageDealt == null)
            return;

        var damageEvent = new HitscanDamageDealtEvent
        {
            Target = args.HitEntity.Value,
            DamageDealt = damageDealt,
        };

        RaiseLocalEvent(ent, ref damageEvent);
    }
}
