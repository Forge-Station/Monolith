using Content.Shared._Forge.ArmorPlates;
using Content.Shared.Damage;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.FixedPoint;
using Content.Shared.Inventory;
using Robust.Shared.Containers;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._Forge.ArmorPlates;

/// <summary>
/// A plate contaminated by uranium rounds irradiates whoever wears it, more with every hit it took, so the defender has
/// to swap it mid-fight. The contamination fades slowly on its own.
/// </summary>
public sealed class ForgePlateContaminationSystem : EntitySystem
{
    [Dependency] private SharedContainerSystem _container = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private IGameTiming _timing = default!;

    private static readonly ProtoId<DamageTypePrototype> Radiation = "Radiation";

    /// <summary>Radiation per second the wearer takes per point of contamination.</summary>
    public const float RadiationPerPoint = 0.2f;

    /// <summary>Share of contamination left after each second.</summary>
    public const float DecayPerSecond = 0.995f;

    /// <summary>Contamination below this is gone.</summary>
    public const float Floor = 0.05f;

    private TimeSpan _next;

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_timing.CurTime < _next)
            return;

        _next = _timing.CurTime + TimeSpan.FromSeconds(1);

        var query = EntityQueryEnumerator<ForgeArmorPlateComponent>();
        while (query.MoveNext(out var uid, out var plate))
        {
            if (plate.Contamination <= 0f)
                continue;

            var slotId = _container.TryGetContainingContainer(uid, out var slot) ? slot.ID : null;
            if (slot != null && slotId != null && slotId.StartsWith(ForgeArmorPlateSystem.ContainerPrefix) &&
                _inventory.TryGetContainingEntity(slot.Owner, out var wearer))
            {
                var dose = new DamageSpecifier();
                dose.DamageDict[Radiation] = FixedPoint2.New(plate.Contamination * RadiationPerPoint);
                _damageable.TryChangeDamage(wearer.Value, dose, interruptsDoAfters: false);
            }

            plate.Contamination *= DecayPerSecond;
            if (plate.Contamination < Floor)
                plate.Contamination = 0f;

            Dirty(uid, plate);
        }
    }
}
