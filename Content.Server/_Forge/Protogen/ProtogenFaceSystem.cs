using System.Linq;
using System.Text;
using Content.Server.Chat.Systems;
using Content.Server.Speech;
using Content.Server.Temperature.Components;
using Content.Shared._Forge.Protogen;
using Content.Shared.Actions;
using Content.Shared.Bed.Sleep;
using Content.Shared.Damage;
using Content.Shared.Emp;
using Content.Shared.Examine;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Movement.Systems;
using Content.Shared.Popups;
using Content.Shared.Verbs;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._Forge.Protogen;

/// <summary>
/// Drives the mood of a Protogen's LED face: emotes, taking damage, going down or to sleep, overheating,
/// an EMP, and the mood the player picks in the face menu. It also
/// carries the little things that go with a face: the boop verb and the examine line.
/// </summary>
public sealed class ProtogenFaceSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private SharedActionsSystem _actions = default!;
    [Dependency] private SharedUserInterfaceSystem _ui = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private MovementSpeedModifierSystem _movement = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedPopupSystem _popup = default!;

    private static readonly TimeSpan EmoteMood = TimeSpan.FromSeconds(6);
    private static readonly TimeSpan HurtMood = TimeSpan.FromSeconds(1.5);
    private static readonly TimeSpan BoopMood = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan HeatCheck = TimeSpan.FromSeconds(2);

    /// <summary>How long the mouth moves for each character said, and the least and most it moves for one line.</summary>
    private const double TalkPerCharacter = 0.06;
    private const double MinTalk = 0.6;
    private const double MaxTalk = 6;

    private const string GarbleCharacters = "01#%_";

    private static readonly SoundSpecifier BoopSound = new SoundPathSpecifier("/Audio/Machines/quickbeep.ogg");
    private static readonly SoundSpecifier RebootSound = new SoundPathSpecifier("/Audio/Machines/chime.ogg");

    private static readonly SoundSpecifier CrashSound = new SoundPathSpecifier("/Audio/Machines/buzz-two.ogg");

    private static readonly Dictionary<string, ProtogenFaceState> EmoteMoods = new()
    {
        ["Laugh"] = ProtogenFaceState.Happy,
        ["Purr"] = ProtogenFaceState.Happy,
        ["Crying"] = ProtogenFaceState.Sad,
        ["Whine"] = ProtogenFaceState.Sad,
        ["Whimper"] = ProtogenFaceState.Sad,
        ["Sigh"] = ProtogenFaceState.Sad,
        ["Scream"] = ProtogenFaceState.Angry,
        ["Growl"] = ProtogenFaceState.Angry,
        ["Hiss"] = ProtogenFaceState.Angry,
        ["Snarl"] = ProtogenFaceState.Angry,
        ["Gasp"] = ProtogenFaceState.Alert,
        ["Surprise"] = ProtogenFaceState.Alert,
    };

    private TimeSpan _nextHeatCheck;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ProtogenFaceComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<ProtogenFaceComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<ProtogenFaceComponent, ProtogenFaceMenuEvent>(OnMenu);
        SubscribeLocalEvent<ProtogenFaceComponent, ProtogenFaceSelectMessage>(OnSelect);
        SubscribeLocalEvent<ProtogenFaceComponent, EntitySpokeEvent>(OnSpoke);
        SubscribeLocalEvent<ProtogenFaceComponent, AccentGetEvent>(OnAccent);
        SubscribeLocalEvent<ProtogenFaceComponent, EmpPulseEvent>(OnEmpPulse);
        SubscribeLocalEvent<ProtogenFaceComponent, EmoteEvent>(OnEmote);
        SubscribeLocalEvent<ProtogenFaceComponent, MobStateChangedEvent>(OnMobStateChanged);
        SubscribeLocalEvent<ProtogenFaceComponent, SleepStateChangedEvent>(OnSleepChanged);
        SubscribeLocalEvent<ProtogenFaceComponent, DamageChangedEvent>(OnDamageChanged);
        SubscribeLocalEvent<ProtogenFaceComponent, GetVerbsEvent<InteractionVerb>>(OnGetVerbs);
        SubscribeLocalEvent<ProtogenFaceComponent, ExaminedEvent>(OnExamined);
    }

    private void OnMapInit(Entity<ProtogenFaceComponent> ent, ref MapInitEvent args)
    {
        _actions.AddAction(ent, ref ent.Comp.ActionEntity, ent.Comp.Action);

        // Set here and not in the prototypes: several frames list their interfaces anew and would lose it.
        _ui.SetUi(ent.Owner, ProtogenFaceUiKey.Key, new InterfaceData("ProtogenFaceBoundUserInterface"));
    }

    private void OnShutdown(Entity<ProtogenFaceComponent> ent, ref ComponentShutdown args)
    {
        _actions.RemoveAction(ent.Comp.ActionEntity);
    }

    private void OnMenu(Entity<ProtogenFaceComponent> ent, ref ProtogenFaceMenuEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = _ui.TryToggleUi(ent.Owner, ProtogenFaceUiKey.Key, args.Performer);
    }

    private void OnSelect(Entity<ProtogenFaceComponent> ent, ref ProtogenFaceSelectMessage args)
    {
        if (args.Actor != ent.Owner || !ProtogenFaces.Pickable.Contains(args.State))
            return;

        ent.Comp.Picked = args.State;

        // A visor that is off takes the picked mood when it wakes.
        if (ent.Comp.Resting == ProtogenFaceState.Off)
        {
            Dirty(ent);
            return;
        }

        // A crashed one keeps showing the crash and comes back with the new mood.
        if (ent.Comp.State == ProtogenFaceState.Crash)
        {
            ent.Comp.Resting = args.State;
            Dirty(ent);
            return;
        }

        SetResting(ent, args.State);
    }

    private void OnSpoke(Entity<ProtogenFaceComponent> ent, ref EntitySpokeEvent args)
    {
        var length = Math.Clamp(args.Message.Length * TalkPerCharacter, MinTalk, MaxTalk);
        ent.Comp.TalkUntil = _timing.CurTime + TimeSpan.FromSeconds(length);
        Dirty(ent);
    }

    private void OnAccent(Entity<ProtogenFaceComponent> ent, ref AccentGetEvent args)
    {
        if (ent.Comp.State != ProtogenFaceState.Crash)
            return;

        var garbled = new StringBuilder(args.Message.Length);
        foreach (var c in args.Message)
        {
            garbled.Append(char.IsLetter(c) && _random.Prob(0.35f) ? _random.Pick(GarbleCharacters.ToCharArray()) : c);
        }

        args.Message = garbled.ToString();
    }

    private void OnEmpPulse(Entity<ProtogenFaceComponent> ent, ref EmpPulseEvent args)
    {
        if (ent.Comp.Resting == ProtogenFaceState.Off)
            return;

        args.Affected = true;

        var again = ent.Comp.State == ProtogenFaceState.Crash;
        var ticks = Math.Clamp(args.Duration.Ticks, ent.Comp.MinCrash.Ticks, ent.Comp.MaxCrash.Ticks);
        var until = _timing.CurTime + TimeSpan.FromTicks(ticks);
        ent.Comp.ResetAt = again && ent.Comp.ResetAt > until ? ent.Comp.ResetAt : until;
        ent.Comp.State = ProtogenFaceState.Crash;
        Dirty(ent);
        _movement.RefreshMovementSpeedModifiers(ent);

        if (again)
            return;

        _audio.PlayPvs(CrashSound, ent);
        _popup.PopupEntity(Loc.GetString("forge-protogen-crash-start"), ent, ent, PopupType.LargeCaution);
    }

    /// <summary>Shows a mood for a while, then goes back to the resting one.</summary>
    private void Show(Entity<ProtogenFaceComponent> ent, ProtogenFaceState state, TimeSpan duration)
    {
        // A face that is off stays off whatever the mood: the body is down or asleep.
        if (ent.Comp.Resting == ProtogenFaceState.Off || ent.Comp.State == ProtogenFaceState.Crash)
            return;

        ent.Comp.State = state;
        ent.Comp.ResetAt = _timing.CurTime + duration;
        Dirty(ent);
    }

    private void SetResting(Entity<ProtogenFaceComponent> ent, ProtogenFaceState state)
    {
        var crashed = ent.Comp.State == ProtogenFaceState.Crash;
        ent.Comp.Resting = state;
        ent.Comp.State = state;
        ent.Comp.ResetAt = null;
        Dirty(ent);

        if (crashed)
            _movement.RefreshMovementSpeedModifiers(ent);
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
            SetResting(ent, ent.Comp.Picked);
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
        SetResting(ent, args.FellAsleep ? ProtogenFaceState.Off : ent.Comp.Picked);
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
        Show((target, face), ProtogenFaceState.Love, BoopMood);
    }

    private void OnExamined(EntityUid uid, ProtogenFaceComponent comp, ExaminedEvent args)
    {
        Entity<ProtogenFaceComponent> ent = (uid, comp);
        if (!args.IsInDetailsRange)
            return;

        var key = ent.Comp.Overheated && ent.Comp.State != ProtogenFaceState.Crash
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
                var crashed = face.State == ProtogenFaceState.Crash;
                face.ResetAt = null;
                face.State = face.Resting;
                Dirty(uid, face);

                if (crashed)
                {
                    _movement.RefreshMovementSpeedModifiers(uid);
                    _audio.PlayPvs(RebootSound, uid);
                    _popup.PopupEntity(Loc.GetString("forge-protogen-crash-end"), uid, uid);
                }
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
