using Content.Shared.Damage.Prototypes;
using Content.Shared.FixedPoint;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.ArmorAbsorb;

/// <summary>
/// Worn armour that light rounds stick in: a projectile whose damage of one type is at or under the threshold is
/// stopped and deals nothing. The ricochet's twin (WFArmorDeflect), but the round stays in the armour. Armour-piercing
/// rounds always get through.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class ForgeArmorAbsorbComponent : Component
{
    /// <summary>Damage type that decides whether a round is light enough to stop.</summary>
    [DataField]
    public ProtoId<DamageTypePrototype> DamageType = "Piercing";

    /// <summary>Highest effective damage of that type, per projectile, that the armour stops.</summary>
    [DataField]
    public FixedPoint2 Threshold = 18;

    /// <summary>
    /// A round with at least this much armour penetration always gets through. Steel-core pistol rounds start at 0.235.
    /// </summary>
    [DataField]
    public float PenetratingArmorPenetration = 0.23f;

    [DataField]
    public SoundSpecifier? Sound = new SoundPathSpecifier("/Audio/Weapons/Guns/Hits/bullet_hit.ogg");
}
