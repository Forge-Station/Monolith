using Content.Shared._Forge.ArmorPlates;
using Content.Shared._Onyx.Wounds;
using Content.Shared._WF.Wolfmed.Wounds;
using Content.Shared.Damage;
using Content.Shared.Examine;
using Content.Shared.FixedPoint;
using Content.Shared.Inventory;
using Content.Shared.Popups;
using Content.Shared.Projectiles;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Network;

namespace Content.Shared._Forge.ArmorAbsorb;

/// <summary>
/// Stops light rounds in <see cref="ForgeArmorAbsorbComponent"/> armour: the whole hit is taken off before plates and
/// the body see it.
/// </summary>
public sealed class ForgeArmorAbsorbSystem : EntitySystem
{
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private INetManager _net = default!;
    [Dependency] private SharedPopupSystem _popup = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<ForgeArmorAbsorbComponent, ExaminedEvent>(OnExamined);
        SubscribeLocalEvent<ForgeArmorAbsorbComponent, InventoryRelayedEvent<PartDamageModifyEvent>>(OnPartDamageModify,
            before: [typeof(ForgeArmorPlateSystem)]);
    }

    private void OnExamined(Entity<ForgeArmorAbsorbComponent> ent, ref ExaminedEvent args)
    {
        args.PushMarkup(Loc.GetString("forge-armor-absorb-examine", ("threshold", ent.Comp.Threshold.Int())));
    }

    private void OnPartDamageModify(Entity<ForgeArmorAbsorbComponent> ent, ref InventoryRelayedEvent<PartDamageModifyEvent> args)
    {
        var ev = args.Args;
        if (ev.Tool is not { } tool || !TryComp(tool, out ProjectileComponent? projectile) ||
            !IsLightRound(ent.Comp, projectile) ||
            !WolfmedArmorCoverage.Covers(EntityManager, ent.Owner, ev.Part))
            return;

        ev.Damage = new DamageSpecifier();

        if (!_net.IsServer)
            return;

        _audio.PlayPvs(ent.Comp.Sound, ev.Body);
        _popup.PopupEntity(Loc.GetString("forge-armor-absorb-popup", ("target", ev.Body)), ev.Body);
    }

    /// <summary>
    /// Whether a round is light enough to stop. Armour-piercing rounds never are; soft rounds (hollow points, RIP)
    /// carry negative armour penetration and count for that much less, as for the ricochet. The whole round counts, not
    /// the share of it that reached one part.
    /// </summary>
    public static bool IsLightRound(ForgeArmorAbsorbComponent armor, ProjectileComponent projectile)
    {
        if (projectile.IgnoreResistances || projectile.ArmorPenetration >= armor.PenetratingArmorPenetration ||
            !projectile.Damage.DamageDict.TryGetValue(armor.DamageType, out var raw) || raw <= FixedPoint2.Zero)
            return false;

        var effective = raw * (1f + MathF.Min(projectile.ArmorPenetration, 0f));
        return effective <= armor.Threshold;
    }
}
