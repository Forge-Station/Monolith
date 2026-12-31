using Robust.Shared.Audio;

namespace Content.Server._Forge.ShipWeapons;

/// <summary>
/// A burst hitscan gun that winds up before it fires. The burst needs a full magazine, so the beam always comes out whole.
/// </summary>
[RegisterComponent, AutoGenerateComponentPause]
[Access(typeof(ChargedBeamGunSystem))]
public sealed partial class ChargedBeamGunComponent : Component
{
    [DataField]
    public TimeSpan ChargeTime = TimeSpan.FromSeconds(3);

    /// <summary>How long a finished charge waits for a clear shot before it is lost.</summary>
    [DataField]
    public TimeSpan ReleaseWindow = TimeSpan.FromSeconds(3);

    /// <summary>Light energy at full charge.</summary>
    [DataField]
    public float GlowEnergy = 8f;

    [DataField]
    public SoundSpecifier? ChargeSound = new SoundPathSpecifier("/Audio/Effects/PowerSink/charge_fire.ogg")
    {
        Params = AudioParams.Default.WithMaxDistance(40f),
    };

    /// <summary>When the running charge completes, or null while idle.</summary>
    [ViewVariables, AutoPausedField]
    public TimeSpan? ChargedAt;

    [ViewVariables, AutoPausedField]
    public TimeSpan NextGlow;
}
