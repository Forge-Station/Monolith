using Content.Shared.Damage;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using System.Numerics;

namespace Content.Shared._Forge.Leviathans.Components;

/// <summary>
/// Colossal space worm: one entity with a virtual segment chain for visuals, crush, HP and Terraria-style splits.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class VoidWormComponent : Component
{
    [DataField]
    public EntProtoId HeadPrototype = "MobForgeVoidWorm";

    /// <summary>Body links behind the head, including the tail. Rolled on spawn.</summary>
    [DataField, AutoNetworkedField]
    public int SegmentCount = 20;

    /// <summary>
    /// World-unit gap between segment centers. Tuned for space_worm.rsi so lobe joints nest.
    /// </summary>
    [DataField]
    public float SegmentSpacing = 1.7f;

    /// <summary>Inclusive minimum segment count rolled on spawn (body only, not the head).</summary>
    [DataField]
    public int MinSegments = 12;

    /// <summary>Inclusive maximum segment count rolled on spawn (body only, not the head).</summary>
    [DataField]
    public int MaxSegments = 36;

    /// <summary>Sprite scale used by the client body overlay (matches YAML Sprite scale).</summary>
    [DataField, AutoNetworkedField]
    public float SpriteScale = 1.5f;

    /// <summary>How close an attack origin must be to a path point to hit that virtual segment.</summary>
    [DataField]
    public float SegmentHitRadius = 3.5f;

    /// <summary>Synced path for client overlay and for server crush/hit tests.</summary>
    [DataField, AutoNetworkedField]
    public List<VoidWormPathPoint> Path = new();

    /// <summary>Server-only HP parallel to <see cref="Path"/>.</summary>
    [ViewVariables]
    public List<float> SegmentHealth = new();

    /// <summary>Server-only invisible hit proxies parallel to <see cref="Path"/>.</summary>
    [ViewVariables]
    public List<EntityUid> Hitboxes = new();

    [DataField]
    public EntProtoId HitboxPrototype = "MobForgeVoidWormHitbox";

    [DataField]
    public EntProtoId BroodPrototype = "MobForgeVoidWormling";

    [DataField]
    public int BroodCount = 3;

    [DataField]
    public int MaxBrood = 6;

    [DataField]
    public float BroodSpread = 2.2f;

    [DataField]
    public TimeSpan BroodCooldown = TimeSpan.FromSeconds(45);

    [DataField]
    public float WarpRange = 28f;

    [DataField]
    public DamageSpecifier WarpDamage = new()
    {
        DamageDict =
        {
            ["Blunt"] = 60,
            ["Structural"] = 900
        }
    };

    [DataField]
    public float WarpBurstRange = 6f;

    [DataField]
    public TimeSpan WarpCooldown = TimeSpan.FromSeconds(12);

    [DataField]
    public float CoilRange = 8f;

    [DataField]
    public TimeSpan CoilStun = TimeSpan.FromSeconds(3);

    [DataField]
    public DamageSpecifier CoilDamage = new()
    {
        DamageDict =
        {
            ["Blunt"] = 80,
            ["Structural"] = 1600
        }
    };

    [DataField]
    public TimeSpan CoilCooldown = TimeSpan.FromSeconds(18);

    [DataField]
    public float RamRadius = 3.4f;

    [DataField]
    public TimeSpan RamInterval = TimeSpan.FromSeconds(0.05);

    [DataField]
    public float SwallowSpeed = 50f;

    [DataField]
    public float SwallowRadius = 4.6f;

    [DataField]
    public float SwallowReach = 8f;

    public TimeSpan NextSwallowPopup;
    public float LastSpeed;
    public Vector2 LastVelocity;

    [DataField]
    public float WrapMargin = 8f;

    [DataField]
    public float WrapCoverage = 0.28f;

    [DataField]
    public float CrushRadius = 3.2f;

    [DataField]
    public TimeSpan CrushInterval = TimeSpan.FromSeconds(0.55);

    [DataField]
    public DamageSpecifier CrushDamage = new()
    {
        DamageDict =
        {
            ["Blunt"] = 70,
            ["Structural"] = 750
        }
    };

    [DataField]
    public float HuntRange = 2048f;

    [DataField]
    public float HuntSpeed = 60f;

    [DataField]
    public float HuntAcceleration = 22f;

    [DataField]
    public float PassMin = 200f;

    [DataField]
    public float PassMax = 300f;

    [DataField]
    public float PassArrive = 32f;

    [DataField]
    public int PassesBeforeBreakaway = 3;

    [DataField]
    public TimeSpan BreakawayDuration = TimeSpan.FromSeconds(14);

    [DataField]
    public float BreakawayMin = 420f;

    [DataField]
    public float BreakawayMax = 680f;

    [DataField]
    public float PierceHullFraction = 0.85f;

    public Vector2? PassWaypoint;
    public Vector2 PassDirection;
    public Vector2 PassAnchor;
    public Vector2 PassPierce;
    public EntityUid PassTarget;
    public int PassesCompleted;
    public TimeSpan BreakawayUntil;
    public Vector2? BreakawayPoint;
    public bool PassDiving;

    [DataField]
    public float ApproachMin = 160f;

    [DataField]
    public float ApproachMax = 280f;

    [DataField]
    public float ShootRange = 90f;

    [DataField]
    public TimeSpan ShootInterval = TimeSpan.FromSeconds(3.5);

    [DataField]
    public int MinHealth = 500;

    [DataField]
    public int MaxHealth = 1000000;

    [DataField]
    public int SegmentMinHealth = 250;

    [DataField]
    public int SegmentMaxHealth = 100000;

    /// <summary>True when this worm was created by a split and already has a body path.</summary>
    [DataField]
    public bool IsFragment;

    /// <summary>Head HP inherited from the source worm when split off; 0 means roll normally.</summary>
    public int FragmentHealth;

    public TimeSpan NextWarp;
    public TimeSpan NextCoil;
    public TimeSpan NextBrood;
    public TimeSpan NextNpcCheck;
    public TimeSpan NextRam;
    public TimeSpan NextCrush;
    public TimeSpan NextCrushPopup;
    public TimeSpan NextShot;
    public TimeSpan NextPathSync;

    public readonly List<EntityUid> Brood = new();

    [DataField]
    public SoundSpecifier? SoundRoar = new SoundPathSpecifier("/Audio/Effects/demon_consume.ogg")
    {
        Params = AudioParams.Default.WithVolume(3f)
    };

    [DataField]
    public SoundSpecifier? SoundWarp = new SoundPathSpecifier("/Audio/Magic/blink.ogg");

    [DataField]
    public SoundSpecifier? SoundCoil = new SoundPathSpecifier("/Audio/Weapons/smash.ogg");
}
