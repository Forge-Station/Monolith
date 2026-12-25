using System.Linq;
using Content.Shared._Onyx.Wounds;
using Content.Shared._Shitmed.Medical.Surgery;
using Content.Shared._WF.Wolfmed.Compat;
using Content.Shared.Body.Systems;
using Content.Shared.Buckle.Components;
using Content.Shared.Damage;
using Content.Shared.FixedPoint;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Shared._Forge.Medicine;

/// <summary>What the Forge surgical reagents do to a body: closing small wounds, holding internal bleeds, easing surgery.</summary>
public sealed partial class ForgeMedicineSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private INetManager _net = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private SharedBodySystem _body = default!;
    [Dependency] private WolfmedDamageableSystem _damage = default!;
    [Dependency] private WoundDamageRoutingSystem _routing = default!;
    [Dependency] private WoundSystem _wounds = default!;

    /// <inheritdoc/>
    public override void Initialize()
    {
        SubscribeLocalEvent<ForgeSurgeryStabilizedComponent, ModifyPainGainEvent>(OnPainGain);
    }

    private void OnPainGain(Entity<ForgeSurgeryStabilizedComponent> ent, ref ModifyPainGainEvent args)
    {
        if (_timing.CurTime < ent.Comp.Until && OnTable(ent))
            args.Multiplier *= ent.Comp.Pain;
    }

    /// <summary>
    /// Takes the given severity, and the damage under it, off every wound on the body milder than
    /// <paramref name="maxSeverity"/>. Leaves what only a surgeon closes (lodged rounds, charring) and mechanical parts.
    /// </summary>
    public void MendMinorWounds(EntityUid body, FixedPoint2 amount, FixedPoint2 maxSeverity)
    {
        if (!_net.IsServer || amount <= FixedPoint2.Zero || !HasComp<WoundHostComponent>(body))
            return;

        foreach (var (part, _) in _body.GetBodyChildren(body).ToArray())
        {
            if (!TryComp(part, out WoundableComponent? woundable) ||
                !_prototypes.TryIndex(woundable.Profile, out var profile) ||
                !profile.TreatmentCapabilities.Contains(TreatmentCapability.Biological))
                continue;

            foreach (var wound in _wounds.GetWounds((part, woundable)).ToArray())
            {
                if (wound.Comp.Severity >= maxSeverity ||
                    HasComp<WoundScarComponent>(wound) ||
                    !_prototypes.TryIndex(wound.Comp.Prototype, out var prototype) ||
                    prototype.HealingMultiplier <= 0f ||
                    prototype.DamageTypes.Count == 0)
                    continue;

                var healed = FixedPoint2.Min(amount, wound.Comp.Severity);
                var attempt = new WoundTreatmentAttemptEvent(part, wound.Owner, healed);
                RaiseLocalEvent(part, ref attempt);
                RaiseLocalEvent(wound.Owner, ref attempt);
                if (attempt.Cancelled)
                    continue;

                HealDamageUnder(body, part, prototype, healed);
                _wounds.ChangeSeverity(wound.Owner, -healed);
            }
        }
    }

    /// <summary>A closed wound must not leave its damage behind, so the first of its damage types the part has goes too.</summary>
    private void HealDamageUnder(EntityUid body, EntityUid part, WoundPrototype prototype, FixedPoint2 amount)
    {
        var damage = _damage.GetAllDamage(part);
        foreach (var (type, settings) in prototype.DamageTypes)
        {
            if (settings.SeverityMultiplier <= 0f ||
                !damage.DamageDict.TryGetValue(type.Id, out var present) ||
                present <= FixedPoint2.Zero)
                continue;

            var heal = new DamageSpecifier();
            heal.DamageDict[type.Id] = -FixedPoint2.Min(present, amount);
            _routing.TryApplyPartDamage(body, part, heal, healWounds: false);
            return;
        }
    }

    /// <summary>
    /// Stops the blood loss of every internal bleed on the body. Doses add up, to no more than
    /// <paramref name="maximum"/> from now.
    /// </summary>
    public void HoldInternalBleeding(EntityUid body, TimeSpan duration, TimeSpan maximum)
    {
        if (!_net.IsServer || !HasComp<WoundHostComponent>(body))
            return;

        var now = _timing.CurTime;
        var hold = EnsureComp<ForgeInternalBleedHoldComponent>(body);
        var until = (hold.Until > now ? hold.Until : now) + duration;
        hold.Until = until < now + maximum ? until : now + maximum;
    }

    /// <summary>Whether a coagulant is holding the body's internal bleeds right now.</summary>
    public bool HoldsInternalBleeding(EntityUid body) =>
        TryComp(body, out ForgeInternalBleedHoldComponent? hold) && _timing.CurTime < hold.Until;

    /// <summary>Eases surgery on the body for the time given.</summary>
    public void Stabilize(EntityUid body, TimeSpan duration, float speed, float pain)
    {
        if (!_net.IsServer)
            return;

        var stabilized = EnsureComp<ForgeSurgeryStabilizedComponent>(body);
        stabilized.Until = _timing.CurTime + duration;
        stabilized.Speed = speed;
        stabilized.Pain = pain;
        Dirty(body, stabilized);
    }

    /// <summary>How much faster a surgery step on this patient goes. 1 without the stabilizer or off the table.</summary>
    /// <param name="inPod">The patient lies in an autodoc, which counts as a table.</param>
    public float GetSurgerySpeed(EntityUid body, bool inPod = false) =>
        TryComp(body, out ForgeSurgeryStabilizedComponent? stabilized) &&
        _timing.CurTime < stabilized.Until && stabilized.Speed > 0f && (inPod || OnTable(body))
            ? stabilized.Speed
            : 1f;

    private bool OnTable(EntityUid body) =>
        TryComp(body, out BuckleComponent? buckle) && buckle.BuckledTo is { } strap &&
        HasComp<OperatingTableComponent>(strap);
}
