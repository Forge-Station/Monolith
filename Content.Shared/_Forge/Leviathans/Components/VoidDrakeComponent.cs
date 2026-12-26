using Content.Shared.Damage;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;

namespace Content.Shared._Forge.Leviathans.Components;

/// <summary>
/// Huge space dragon leviathan with gravity, tempest and solar-flare abilities.
/// Starfire breath is wired separately via ActionGun.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class VoidDrakeComponent : Component
{
    [DataField]
    public float GravityRange = 32f;

    [DataField]
    public float GravityPull = 8f;

    [DataField]
    public DamageSpecifier GravityDamage = new()
    {
        DamageDict = { ["Blunt"] = 45 }
    };

    /// <summary>
    /// Hull bite when the gravity well collapses over a shuttle.
    /// </summary>
    [DataField]
    public DamageSpecifier GravityHullDamage = new()
    {
        DamageDict =
        {
            ["Blunt"] = 120,
            ["Structural"] = 2800
        }
    };

    [DataField]
    public float GravityHullRadius = 14f;

    [DataField]
    public TimeSpan GravityCooldown = TimeSpan.FromSeconds(14);

    [DataField]
    public float TempestRange = 28f;

    [DataField]
    public float TempestThrow = 18f;

    [DataField]
    public TimeSpan TempestStun = TimeSpan.FromSeconds(2.5);

    /// <summary>
    /// How far the wing blast peels plating off a shuttle.
    /// </summary>
    [DataField]
    public float TempestHullRadius = 12f;

    [DataField]
    public DamageSpecifier TempestHullDamage = new()
    {
        DamageDict =
        {
            ["Blunt"] = 90,
            ["Structural"] = 2200
        }
    };

    [DataField]
    public TimeSpan TempestCooldown = TimeSpan.FromSeconds(16);

    [DataField]
    public float FlareRange = 36f;

    [DataField]
    public TimeSpan FlareFlash = TimeSpan.FromSeconds(8);

    [DataField]
    public DamageSpecifier FlareDamage = new()
    {
        DamageDict = { ["Heat"] = 55 }
    };

    /// <summary>
    /// Solar flare scorch applied to shuttle walls and windows.
    /// </summary>
    [DataField]
    public DamageSpecifier FlareHullDamage = new()
    {
        DamageDict =
        {
            ["Heat"] = 160,
            ["Structural"] = 2400
        }
    };

    [DataField]
    public float FlareHullRadius = 16f;

    [DataField]
    public float FlareEmpEnergy = 220000f;

    [DataField]
    public TimeSpan FlareCooldown = TimeSpan.FromSeconds(22);

    [DataField]
    public TimeSpan NpcAbilityRangeCheck = TimeSpan.FromSeconds(1);

    [DataField]
    public float RamRadius = 16f;

    [DataField]
    public TimeSpan RamInterval = TimeSpan.FromSeconds(0.05);

    [DataField]
    public float HuntRange = 2048f;

    [DataField]
    public float HuntSpeed = 78f;

    /// <summary>
    /// Charge speed once the drake is below half health.
    /// </summary>
    [DataField]
    public float EnrageSpeed = 130f;

    /// <summary>
    /// Stage 1 keep-away distance while kiting and shooting.
    /// </summary>
    [DataField]
    public float StandoffRange = 110f;

    [DataField]
    public float EnrageHealthFraction = 0.5f;

    public bool Enraged;

    [DataField]
    public int MinHealth = 500;

    [DataField]
    public int MaxHealth = 1000000;

    [DataField]
    public float ShootRange = 140f;

    [DataField]
    public TimeSpan ShootInterval = TimeSpan.FromSeconds(1.3);

    public TimeSpan NextGravity;
    public TimeSpan NextTempest;
    public TimeSpan NextFlare;
    public TimeSpan NextNpcCheck;
    public TimeSpan NextRam;
    public TimeSpan NextShot;

    [DataField]
    public SoundSpecifier? SoundRoar = new SoundPathSpecifier("/Audio/Animals/space_dragon_roar.ogg")
    {
        Params = AudioParams.Default.WithVolume(4f)
    };

    [DataField]
    public SoundSpecifier? SoundFlare = new SoundPathSpecifier("/Audio/Magic/fireball.ogg");
}
