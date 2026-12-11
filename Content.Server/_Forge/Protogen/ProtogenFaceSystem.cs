using Content.Server.Chat.Systems;
using Content.Server.Temperature.Components;
using Content.Shared._Forge.Protogen;
using Content.Shared.Bed.Sleep;
using Content.Shared.Damage;
using Content.Shared.Examine;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Movement.Systems;
using Content.Shared.Popups;
using Content.Shared.Verbs;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Timing;

namespace Content.Server._Forge.Protogen;

/// <summary>
/// Drives the mood of a Protogen's LED face: emotes, taking damage, going down or to sleep, and overheating. It also
/// carries the little things that go with a face: the boop verb and the examine line.
/// </summary>
public sealed class ProtogenFaceSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private MovementSpeedModifierSystem _movement = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedPopupSystem _popup = default!;

    private static readonly TimeSpan EmoteMood = TimeSpan.FromSeconds(6);
    private static readonly TimeSpan HurtMood = TimeSpan.FromSeconds(1.5);
    private static readonly TimeSpan BoopMood = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan HeatCheck = TimeSpan.FromSeconds(2);

    private static readonly SoundSpecifier BoopSound = new SoundPathSpecifier("/Audio/Machines/quickbeep.ogg");
    private static readonly SoundSpecifier RebootSound = new SoundPathSpecifier("/Audio/Machines/chime.ogg");

    private static readonly Dictionary<string, ProtogenFaceState> EmoteMoods = new()
    {
        ["Laugh"] = ProtogenFaceState.Happy,
        ["Chuckle"] = ProtogenFaceState.Happy,
        ["Giggle"] = ProtogenFaceState.Happy,
        ["Cheer"] = ProtogenFaceState.Happy,
        ["Cry"] = ProtogenFaceState.Sad,
        ["Whimper"] = ProtogenFaceState.Sad,
        ["Sigh"] = ProtogenFaceState.Sad,
        ["Scream"] = ProtogenFaceState.Angry,
        ["Growl"] = ProtogenFaceState.Angry,
        ["Hiss"] = ProtogenFaceState.Angry,
        ["Snarl"] = ProtogenFaceState.Angry,
        ["Gasp"] = ProtogenFaceState.Alert,
    };

    private TimeSpan _nextHeatCheck;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ProtogenFaceComponent, EmoteEvent>(OnEmote);
        SubscribeLocalEvent<ProtogenFaceComponent, MobStateChangedEvent>(OnMobStateChanged);
        SubscribeLocalEvent<ProtogenFaceComponent, SleepStateChangedEvent>(OnSleepChanged);
        SubscribeLocalEvent<ProtogenFaceComponent, DamageChangedEvent>(OnDamageChanged);
        SubscribeLocalEvent<ProtogenFaceComponent, GetVerbsEvent<InteractionVerb>>(OnGetVerbs);
        SubscribeLocalEvent<ProtogenFaceComponent, ExaminedEvent>(OnExamined);
    }

    /// <summary>Shows a mood for a while, then goes back to the resting one.</summary>
    private void Show(Entity<ProtogenFaceComponent> ent, ProtogenFaceState state, TimeSpan duration)
    {
        // A face that is off stays off whatever the mood: the body is down or asleep.
        if (ent.Comp.Resting == ProtogenFaceState.Off)
            return;

        ent.Comp.State = state;
        ent.Comp.ResetAt = _timing.CurTime + duration;
        Dirty(ent);
    }

    private void SetResting(Entity<ProtogenFaceComponent> ent, ProtogenFaceState state)
    {
        ent.Comp.Resting = state;
        ent.Comp.State = state;
        ent.Comp.ResetAt = null;
        Dirty(ent);
    }

    private void OnEmote(Entity<ProtogenFaceComponent> ent, ref EmoteEvent args)
    {
        if (EmoteMoods.TryGetValue(args.Emote.ID, out var mood))
            Show(ent, mood, EmoteMood);
    }

    private void OnMobStateChanged(EntityUid uid, ProtogenFaceComponent comp, MobStateChangedEvent args)
    {
        Entity<ProtogenFaceComponent> ent = (uid, comp);
        if (args.NewMobState == MobState.Alive)
        {
            var wasDown = ent.Comp.Resting == ProtogenFaceState.Off;
            SetResting(ent, ProtogenFaceState.Neutral);
            if (wasDown && args.OldMobState != MobState.Alive)
                _audio.PlayPvs(RebootSound, ent);
        }
        else
        {
            SetResting(ent, ProtogenFaceState.Off);
        }
    }

    private void OnSleepChanged(Entity<ProtogenFaceComponent> ent, ref SleepStateChangedEvent args)
    {
        SetResting(ent, args.FellAsleep ? ProtogenFaceState.Off : ProtogenFaceState.Neutral);
    }

    private void OnDamageChanged(EntityUid uid, ProtogenFaceComponent comp, DamageChangedEvent args)
    {
        Entity<ProtogenFaceComponent> ent = (uid, comp);
        if (args.DamageIncreased && _mobState.IsAlive(ent))
            Show(ent, ProtogenFaceState.Alert, HurtMood);
    }

    private void OnGetVerbs(Entity<ProtogenFaceComponent> ent, ref GetVerbsEvent<InteractionVerb> args)
    {
        if (!args.CanAccess || !args.CanInteract || args.User == ent.Owner)
            return;

        var target = ent.Owner;
        var user = args.User;
        args.Verbs.Add(new InteractionVerb
        {
            Text = Loc.GetString("forge-protogen-boop-verb"),
            Act = () => Boop(target, user),
        });
    }

    private void Boop(EntityUid target, EntityUid user)
    {
        if (!TryComp<ProtogenFaceComponent>(target, out var face))
            return;

        _audio.PlayPvs(BoopSound, target);
        _popup.PopupEntity(Loc.GetString("forge-protogen-boop-popup", ("user", user), ("target", target)), target, PopupType.Small);
        Show((target, face), ProtogenFaceState.Happy, BoopMood);
    }

    private void OnExamined(EntityUid uid, ProtogenFaceComponent comp, ExaminedEvent args)
    {
        Entity<ProtogenFaceComponent> ent = (uid, comp);
        if (!args.IsInDetailsRange)
            return;

        var key = ent.Comp.Overheated
            ? "forge-protogen-examine-overheated"
            : $"forge-protogen-examine-{ent.Comp.State.ToString().ToLowerInvariant()}";

        if (Loc.TryGetString(key, out var line, ("target", ent.Owner)))
            args.PushMarkup(line);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        var heat = now >= _nextHeatCheck;
        if (heat)
            _nextHeatCheck = now + HeatCheck;

        var query = EntityQueryEnumerator<ProtogenFaceComponent>();
        while (query.MoveNext(out var uid, out var face))
        {
            var ent = (uid, face);

            if (face.ResetAt is { } at && now >= at)
            {
                face.ResetAt = null;
                face.State = face.Resting;
                Dirty(uid, face);
            }

            if (heat)
                CheckHeat(ent);
        }
    }

    private void CheckHeat(Entity<ProtogenFaceComponent> ent)
    {
        if (!TryComp<TemperatureComponent>(ent, out var temperature))
            return;

        var hot = ent.Comp.Overheated
            ? temperature.CurrentTemperature > ent.Comp.OverheatRecoverAt
            : temperature.CurrentTemperature >= ent.Comp.OverheatAt;

        if (hot == ent.Comp.Overheated)
            return;

        ent.Comp.Overheated = hot;
        Dirty(ent);
        _movement.RefreshMovementSpeedModifiers(ent);

        if (hot)
            _popup.PopupEntity(Loc.GetString("forge-protogen-overheat-start"), ent, ent, PopupType.MediumCaution);
        else
            _popup.PopupEntity(Loc.GetString("forge-protogen-overheat-end"), ent, ent);
    }
}
