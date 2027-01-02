using Content.Server.Shuttles.Components;
using Content.Shared.Shuttles.Components;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Timing;

namespace Content.Server._WG.Planets.Flight;

/// <summary>Plays one engine loop per hull to its crew while any linear thruster is firing.</summary>
public sealed partial class WGThrustAmbienceSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private WGGridAudienceSystem _audience = default!;

    /// <summary>Looping engine sound.</summary>
    public static readonly SoundSpecifier ThrustLoop = new SoundPathSpecifier("/Audio/_WG/Planets/Flight/thrust_loop.ogg");

    // dB: -6 + 20 * log10(0.6).
    private const float ThrustVolume = -10.44f;

    private static readonly TimeSpan SweepInterval = TimeSpan.FromSeconds(0.1);
    private static readonly TimeSpan RecutInterval = TimeSpan.FromSeconds(10);

    private TimeSpan _nextSweep;
    private readonly HashSet<EntityUid> _thrusting = new();
    private readonly List<(EntityUid Grid, WGThrustAmbienceComponent Comp)> _playing = new();

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<WGThrustAmbienceComponent, ComponentShutdown>(OnAmbienceShutdown);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_timing.CurTime < _nextSweep)
            return;

        _nextSweep = _timing.CurTime + SweepInterval;
        _thrusting.Clear();

        var thrusters = EntityQueryEnumerator<ThrusterComponent, TransformComponent>();
        while (thrusters.MoveNext(out var uid, out var thruster, out var xform))
        {
            if (thruster.Type != ThrusterType.Linear || !thruster.Enabled || !thruster.IsOn || !thruster.Firing)
                continue;

            if (xform.GridUid is { } grid && (HasComp<ShuttleComponent>(grid) ||
                TryComp<WGCrashThrustComponent>(uid, out var crashThrust) && crashThrust.Detached))
                _thrusting.Add(grid);
        }

        // Collected first because the loop below removes components.
        _playing.Clear();
        var playing = EntityQueryEnumerator<WGThrustAmbienceComponent>();
        while (playing.MoveNext(out var uid, out var comp))
        {
            _playing.Add((uid, comp));
        }

        foreach (var (grid, comp) in _playing)
        {
            if (_thrusting.Contains(grid))
                continue;

            comp.Stream = _audio.Stop(comp.Stream);
            RemComp<WGThrustAmbienceComponent>(grid);
        }

        foreach (var grid in _thrusting)
        {
            var comp = EnsureComp<WGThrustAmbienceComponent>(grid);

            if (comp.Stream != null && _timing.CurTime < comp.NextRecut)
                continue;

            comp.Stream = _audio.Stop(comp.Stream);
            comp.Stream = _audio.PlayGlobal(ThrustLoop, _audience.Aboard(grid), true, AudioParams.Default.WithLoop(true).WithVolume(ThrustVolume))?.Entity;
            comp.NextRecut = _timing.CurTime + RecutInterval;
        }
    }

    private void OnAmbienceShutdown(EntityUid uid, WGThrustAmbienceComponent component, ComponentShutdown args)
    {
        component.Stream = _audio.Stop(component.Stream);
    }
}

/// <summary>Marks a hull whose thrust loop is playing, and holds the stream.</summary>
[RegisterComponent]
public sealed partial class WGThrustAmbienceComponent : Component
{
    [ViewVariables]
    public EntityUid? Stream;

    [ViewVariables]
    public TimeSpan NextRecut;
}
