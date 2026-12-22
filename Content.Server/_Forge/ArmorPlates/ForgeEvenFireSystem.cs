using Content.Shared._Forge.CCVars;
using Content.Shared._Onyx.Targeting;
using Content.Shared._Onyx.Wounds;
using Content.Shared._Shitmed.Targeting;
using Content.Shared.Damage;
using Robust.Shared.Configuration;

namespace Content.Server._Forge.ArmorPlates;

/// <summary>
/// Fire burns the whole body: a burning wound host takes each tick of fire damage split evenly over every part, so an
/// incendiary round or a plasma bolt sets the body alight rather than cooking one random limb. The suit's heat
/// protection still cuts it, as for any damage nobody aimed.
/// </summary>
public sealed class ForgeEvenFireSystem : EntitySystem
{
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private WoundDamageRoutingSystem _routing = default!;

    /// <summary>Deals a fire tick evenly over the body's parts. False when the caller should deal it as before.</summary>
    public bool TryBurnEvenly(EntityUid uid, DamageSpecifier damage)
    {
        if (!_config.GetCVar(ForgeCCVars.ArmorEvenFire) || !HasComp<WoundHostComponent>(uid))
            return false;

        return _routing.TryApplyDistributedDamage(uid,
            damage,
            TargetBodyPart.All,
            DamageDistribution.SplitEvenly,
            interruptsDoAfters: false);
    }
}
