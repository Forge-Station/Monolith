using Content.Shared._Crescent.ShipShields;
using Content.Shared._Forge.Weapons;
using Content.Shared._WF.ShipShields;
using Content.Shared.Weapons.Hitscan.Components;

// Forge: partial of the Crescent shield system, so it keeps that namespace to reach the shared private helpers.
namespace Content.Server._Crescent.ShipShields;

public sealed partial class ShipShieldsSystem
{
    /// <summary>
    /// Hitscan beams are clipped at the shield perimeter by <see cref="WFShipShieldHitscanSystem"/>;
    /// this charges the emitter pool with the beam's damage, the same way projectiles are charged.
    /// </summary>
    private void InitializeForgeHitscan()
    {
        SubscribeLocalEvent<ShipShieldComponent, WFShipShieldHitscanImpactEvent>(OnForgeShieldHitscanImpact);
    }

    private void OnForgeShieldHitscanImpact(EntityUid uid, ShipShieldComponent component, ref WFShipShieldHitscanImpactEvent args)
    {
        if (component.Source is not { } source || !_emitterQuery.TryGetComponent(source, out var emitter))
            return;

        if (!TryComp<HitscanBasicDamageComponent>(args.Hitscan, out var beam))
            return;

        var raw = GetProjectileShieldDamage(emitter, beam.Damage) * emitter.ShieldHitscanMultiplier;
        if (TryComp<HitscanShipDamageMultiplierComponent>(args.Hitscan, out var shipMult))
            raw *= shipMult.Multiplier;
        if (raw <= 0f)
            return;

        var strength = args.Strength > 0f ? args.Strength : 1f;
        var absorb = Math.Clamp(emitter.ShieldProjectileAbsorptionFraction
                                * (1f - emitter.ShieldPassthroughFromStress
                                   * Math.Clamp(emitter.Damage / Math.Max(emitter.DamageLimit, 1f), 0f, 1f)), 0f, 1f);
        var added = raw * absorb / strength;
        if (emitter.ShieldHitDamageCap > 0f)
            added = Math.Min(added, emitter.ShieldHitDamageCap);

        emitter.Damage += added;
        AdjustEmitterLoad(source, emitter);

        ReportWolfgateShieldAttack(component, added, null, args.Gun, args.Shooter);
        var impactStrength = WFShipShieldEffects.ImpactStrength(added,
            WFShipShieldEffects.EffectiveCapacity(emitter.DamageLimit, emitter.MaxDraw, emitter.PowerModifier, emitter.DamageExp));
        WolfgateShieldImpact(uid, args.Position, impactStrength);
    }
}
