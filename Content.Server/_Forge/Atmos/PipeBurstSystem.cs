using Content.Server.Administration.Logs;
using Content.Server.Atmos.Piping.Components;
using Content.Server.Explosion.EntitySystems;
using Content.Server.NodeContainer.Nodes;
using Content.Server.Popups;
using Content.Shared._Forge.CCVars;
using Content.Shared.Atmos;
using Content.Shared.Atmos.Components;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Database;
using Content.Shared.Examine;
using Content.Shared.Item;
using Content.Shared.NodeContainer;
using Content.Shared.NodeContainer.NodeGroups;
using Content.Shared.Popups;
using Content.Shared.Tag;
using Robust.Server.Audio;
using Robust.Shared.Audio;
using Robust.Shared.Configuration;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Server._Forge.Atmos;

/// <summary>
/// Bursts a pipe in any pipe net that stays over the burst pressure for too long. One pipe per net strains at a time.
/// The strain is kept on the pipe, so rebuilding the net elsewhere does not start the countdown again.
/// </summary>
public sealed partial class PipeBurstSystem : EntitySystem
{
    [Dependency] private IAdminLogManager _adminLog = default!;
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private AudioSystem _audio = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private ExplosionSystem _explosion = default!;
    [Dependency] private PopupSystem _popup = default!;
    [Dependency] private TagSystem _tag = default!;

    private static readonly ProtoId<TagPrototype> PipeTag = "Pipe";
    private static readonly ProtoId<DamageTypePrototype> BurstDamageType = "Blunt";
    private static readonly SoundSpecifier StrainSound = new SoundPathSpecifier("/Audio/Effects/metal_scrape1.ogg");

    private const float CheckInterval = 1f;

    /// <summary>Seconds between warnings while a pipe strains.</summary>
    private const float WarningInterval = 10f;

    /// <summary>Exactly enough to break a pipe, which leaks its gas. Twice this destroys it, gas and all.</summary>
    private const int BurstDamage = 100;

    // Hurts whoever stands on it, but does not open the hull.
    private const string ExplosionType = "Default";
    private const float ExplosionIntensity = 30f;
    private const float ExplosionSlope = 3f;
    private const float ExplosionMaxTileIntensity = 5f;

    private float _timer;
    private readonly List<(EntityUid Uid, StrainedPipeComponent Pipe)> _strained = new();
    private readonly List<IPipeNet> _overloaded = new();
    private readonly List<EntityUid> _candidates = new();

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<StrainedPipeComponent, ExaminedEvent>(OnExamined);
    }

    private void OnExamined(Entity<StrainedPipeComponent> ent, ref ExaminedEvent args)
    {
        args.PushMarkup(Loc.GetString("forge-pipe-burst-examine"));
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        _timer += frameTime;
        if (_timer < CheckInterval)
            return;

        _timer -= CheckInterval;

        var limit = _cfg.GetCVar(ForgeCCVars.PipeBurstPressure);
        UpdateStrained(limit);

        if (limit > 0f)
            FindOverloaded(limit);
    }

    private void UpdateStrained(float limit)
    {
        _strained.Clear();
        var query = EntityQueryEnumerator<StrainedPipeComponent>();
        while (query.MoveNext(out var uid, out var strained))
            _strained.Add((uid, strained));

        foreach (var (uid, strained) in _strained)
        {
            // A pipe that burst a moment ago may have taken this one with it.
            if (TerminatingOrDeleted(uid))
                continue;

            var pressure = GetPressure(uid);
            if (limit <= 0f || pressure <= limit)
            {
                RemComp<StrainedPipeComponent>(uid);
                continue;
            }

            var before = strained.Strain;
            strained.Strain += CheckInterval;

            if (strained.Strain >= _cfg.GetCVar(ForgeCCVars.PipeBurstTime))
                Burst(uid, pressure);
            else if ((int) (before / WarningInterval) != (int) (strained.Strain / WarningInterval))
                Warn(uid);
        }
    }

    private void FindOverloaded(float limit)
    {
        _overloaded.Clear();
        var query = EntityQueryEnumerator<GridAtmosphereComponent>();
        while (query.MoveNext(out _, out var atmosphere))
        {
            foreach (var net in atmosphere.PipeNets)
            {
                if (net.Air.Pressure > limit)
                    _overloaded.Add(net);
            }
        }

        foreach (var net in _overloaded)
            StrainOne(net);
    }

    private void StrainOne(IPipeNet net)
    {
        _candidates.Clear();
        foreach (var node in net.Nodes)
        {
            if (HasComp<StrainedPipeComponent>(node.Owner))
                return;

            if (CanBurst(node.Owner))
                _candidates.Add(node.Owner);
        }

        if (_candidates.Count == 0)
            return;

        var pipe = _random.Pick(_candidates);
        AddComp<StrainedPipeComponent>(pipe);
        Warn(pipe);
    }

    /// <summary>
    /// Plain pipes only: machines, and the ports built into reactors and turbines, hold. Generator circulators and
    /// gaslocks carry the pipe tag too, but only a pipe is also an item.
    /// </summary>
    private bool CanBurst(EntityUid uid)
    {
        return !TerminatingOrDeleted(uid)
               && _tag.HasTag(uid, PipeTag)
               && HasComp<ItemComponent>(uid)
               && HasComp<AtmosUnsafeUnanchorComponent>(uid)
               && HasComp<DamageableComponent>(uid)
               && !HasComp<GodmodeComponent>(uid);
    }

    private float GetPressure(EntityUid uid)
    {
        var pressure = 0f;
        if (!TryComp<NodeContainerComponent>(uid, out var container))
            return pressure;

        foreach (var node in container.Nodes.Values)
        {
            if (node is PipeNode pipe)
                pressure = MathF.Max(pressure, pipe.Air.Pressure);
        }

        return pressure;
    }

    private void Warn(EntityUid uid)
    {
        // By coordinates: the pipe itself is usually hidden under the floor.
        var coordinates = Transform(uid).Coordinates;
        _popup.PopupCoordinates(Loc.GetString("forge-pipe-burst-warning"), coordinates, PopupType.LargeCaution);
        _audio.PlayPvs(StrainSound, coordinates);
    }

    private void Burst(EntityUid uid, float pressure)
    {
        var coordinates = Transform(uid).Coordinates;
        _adminLog.Add(LogType.Explosion, LogImpact.High,
            $"{ToPrettyString(uid)} burst at {pressure:F0} kPa at {coordinates}");

        RemComp<StrainedPipeComponent>(uid);

        // Broken first, so that its gas leaks out before the blast can destroy it.
        var damage = new DamageSpecifier();
        damage.DamageDict.Add(BurstDamageType, BurstDamage);
        _damageable.TryChangeDamage(uid, damage, ignoreResistances: true, ignoreGlobalModifiers: true);

        _explosion.QueueExplosion(coordinates, ExplosionType, ExplosionIntensity, ExplosionSlope,
            ExplosionMaxTileIntensity, cause: null, canCreateVacuum: false);
    }
}
