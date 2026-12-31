using Content.Server.Speech.Components;
using Content.Shared._Shitmed.Targeting;
using Content.Shared._Forge.CCVars;
using Content.Shared._Forge.LivingNpc;
using Content.Shared._Forge.LivingNpc.Components;
using Content.Shared._Forge.LivingNpc.Prototypes;
using Content.Shared.Mind.Components;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared._WF.Wolfmed.Consciousness;
using Content.Shared._White.Standing;
using Content.Shared.Bed.Sleep;
using Content.Shared.Buckle.Components;
using Content.Shared.Standing;
using Content.Shared.Stunnable;
using Content.Shared.Traits.Assorted;
using Robust.Server.Player;
using Robust.Shared.Configuration;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._Forge.LivingNpc;

public sealed partial class LivingNpcBrainSystem : EntitySystem
{
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPlayerManager _players = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private LivingNpcArrestSystem _arrest = default!;
    [Dependency] private LivingNpcCombatSystem _combat = default!;
    [Dependency] private LivingNpcMemorySystem _memory = default!;
    [Dependency] private LivingNpcMovementSystem _movement = default!;
    [Dependency] private LivingNpcSocialSystem _social = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private SharedLayingDownSystem _laying = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private StandingStateSystem _standing = default!;

    private bool _enabled = true;
    private int _maxUpdates = 64;
    private float _pauseDistance = 28f;
    private float _pauseTimer;
    private int _updateCursor;

    public override void Initialize()
    {
        base.Initialize();
        Subs.CVar(_cfg, ForgeCCVars.LivingNpcEnabled, OnEnabledChanged, true);
        Subs.CVar(_cfg, ForgeCCVars.LivingNpcMaxUpdates, v => _maxUpdates = v, true);
        Subs.CVar(_cfg, ForgeCCVars.LivingNpcPauseDistance, v => _pauseDistance = v, true);

        SubscribeLocalEvent<LivingNpcComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<LivingNpcComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<LivingNpcComponent, PlayerAttachedEvent>(OnAttached);
        SubscribeLocalEvent<LivingNpcComponent, PlayerDetachedEvent>(OnDetached);
        SubscribeLocalEvent<LivingNpcComponent, MobStateChangedEvent>(OnMobState);
    }

    private void OnEnabledChanged(bool enabled)
    {
        _enabled = enabled;
        if (enabled)
            return;

        // Steering runs on its own, so a switched off brain has to let go of the legs.
        var query = EntityQueryEnumerator<LivingNpcComponent>();
        while (query.MoveNext(out var uid, out _))
        {
            _movement.Stop(uid);
            _combat.LeaveCombat(uid);
        }
    }

    private void OnMobState(Entity<LivingNpcComponent> ent, ref MobStateChangedEvent args)
    {
        if (args.NewMobState == MobState.Alive)
            Wake(ent);
        else
            Sleep(ent);
    }

    private void OnMapInit(Entity<LivingNpcComponent> ent, ref MapInitEvent args)
    {
        if (ent.Comp.PersonalityId is { } protoId && _prototypes.TryIndex(protoId, out LivingNpcPersonalityPrototype? proto))
            ent.Comp.Personality = proto.Traits.Clone();

        ent.Comp.Personality.Clamp();
        ent.Comp.Mood.Clamp();

        var xform = Transform(ent);
        ent.Comp.Home = xform.Coordinates;
        ent.Comp.HomeSet = true;
        var homeRadius = ent.Comp.HomeRadius;

        var nearest = float.MaxValue;
        var anchorQuery = EntityQueryEnumerator<LivingNpcAnchorComponent, TransformComponent>();
        while (anchorQuery.MoveNext(out _, out var anchor, out var anchorXform))
        {
            if (anchorXform.Coordinates.TryDistance(EntityManager, xform.Coordinates, out var dist) &&
                dist <= anchor.Radius &&
                dist < nearest &&
                (anchor.Group == null || anchor.Group == ent.Comp.Group))
            {
                nearest = dist;
                ent.Comp.Home = anchorXform.Coordinates;
                homeRadius = Math.Max(ent.Comp.HomeRadius, anchor.Radius);
            }
        }

        ent.Comp.HomeRadius = homeRadius;

        // Without a chosen body part the treatment finds the wounded one by itself.
        if (ent.Comp.CanTreat)
            RemComp<TargetingComponent>(ent.Owner);

        EnsureComp<LivingNpcMemoryComponent>(ent.Owner);
        EnsureComp<LivingNpcSocialComponent>(ent.Owner);
        var listener = EnsureComp<ActiveListenerComponent>(ent.Owner);
        listener.Range = ent.Comp.HearRange;

        ent.Comp.NextThink = _timing.CurTime + TimeSpan.FromSeconds(_random.NextFloat(0.1f, 1.2f));
        if (TryComp<LivingNpcSocialComponent>(ent, out var social))
            social.NextIdleChat = _timing.CurTime + TimeSpan.FromSeconds(_random.NextFloat(4f, 18f));

        Wake(ent);
    }

    private void OnShutdown(Entity<LivingNpcComponent> ent, ref ComponentShutdown args)
    {
        if (TerminatingOrDeleted(ent))
            return;

        _movement.Release(ent);
        RemComp<ActiveLivingNpcComponent>(ent.Owner);
    }

    private void OnAttached(Entity<LivingNpcComponent> ent, ref PlayerAttachedEvent args)
    {
        Sleep(ent);
    }

    private void OnDetached(Entity<LivingNpcComponent> ent, ref PlayerDetachedEvent args)
    {
        if (!TerminatingOrDeleted(ent) && !HasMind(ent))
            Wake(ent);
    }

    private bool HasMind(EntityUid uid)
    {
        return TryComp<MindContainerComponent>(uid, out var mind) && mind.HasMind;
    }

    /// <summary>Starts the brain, unless a player drives the body or the body is down.</summary>
    public void Wake(Entity<LivingNpcComponent> ent)
    {
        if (!ent.Comp.Enabled || _mobState.IsIncapacitated(ent) || HasMind(ent))
            return;

        EnsureComp<ActiveLivingNpcComponent>(ent.Owner);
        ent.Comp.Asleep = false;
    }

    public void Sleep(Entity<LivingNpcComponent> ent)
    {
        if (TryComp<LivingNpcSecurityComponent>(ent, out var security))
            _arrest.End(ent, security);

        _movement.Release(ent);
        _combat.LeaveCombat(ent);
        ent.Comp.QueuedSpeech = null;
        ent.Comp.Destination = null;
        RemComp<ActiveLivingNpcComponent>(ent.Owner);
        ent.Comp.Asleep = true;
    }

    public override void Update(float frameTime)
    {
        if (!_enabled)
            return;

        _pauseTimer += frameTime;
        if (_pauseTimer >= 2f)
        {
            _pauseTimer = 0f;
            RefreshSleep();
        }

        var now = _timing.CurTime;
        var processed = 0;
        var query = EntityQueryEnumerator<ActiveLivingNpcComponent, LivingNpcComponent>();
        var seen = 0;

        while (query.MoveNext(out var uid, out _, out var npc))
        {
            seen++;
            if (seen <= _updateCursor)
                continue;

            if (processed >= _maxUpdates)
            {
                _updateCursor = seen - 1;
                return;
            }

            if (now < npc.NextThink)
                continue;

            Think(uid, npc, now);
            processed++;
        }

        _updateCursor = 0;
    }

    private void RefreshSleep()
    {
        var query = EntityQueryEnumerator<LivingNpcComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var npc, out var xform))
        {
            // Bodies that are down or driven by a player were put to sleep already.
            if (!npc.Enabled || HasComp<ActorComponent>(uid) || HasMind(uid) || _mobState.IsIncapacitated(uid))
                continue;

            var nearby = AnyPlayerNearby(uid, xform, npc);
            // Nobody is let go halfway to the cell because the last onlooker left, nor kept in it past their time.
            var duty = CompOrNull<LivingNpcSecurityComponent>(uid)?.OnDuty == true;
            if ((nearby || duty) && npc.Asleep)
                Wake((uid, npc));
            else if (!nearby && !duty && !npc.Asleep)
                Sleep((uid, npc));
        }
    }

    private bool AnyPlayerNearby(EntityUid uid, TransformComponent xform, LivingNpcComponent npc)
    {
        // Keep brains awake on empty servers, tests, and mapping sessions.
        if (_pauseDistance <= 0 || _players.PlayerCount == 0)
            return true;

        var origin = _transform.GetWorldPosition(xform);
        var range = Math.Max(_pauseDistance, npc.VisionRange + 4f);
        var rangeSq = range * range;

        foreach (var session in _players.Sessions)
        {
            if (session.AttachedEntity is not { Valid: true } player)
                continue;
            if (!TryComp(player, out TransformComponent? playerXform) || playerXform.MapID != xform.MapID)
                continue;
            if ((_transform.GetWorldPosition(playerXform) - origin).LengthSquared() <= rangeSq)
                return true;
        }

        return false;
    }

    private void Think(EntityUid uid, LivingNpcComponent npc, TimeSpan now)
    {
        npc.NextThink = now + TimeSpan.FromSeconds(npc.ThinkInterval + _random.NextFloat(0f, npc.ThinkJitter));

        if (!_mobState.IsAlive(uid) || TerminatingOrDeleted(uid))
            return;

        GetUp(uid);
        TickRoutine(uid, npc, now);
        var world = Perceive(uid, npc, now);
        TickMood(npc, world);
        var intent = PickIntent(uid, npc, world, now);

        if (intent != npc.CurrentIntent)
        {
            OnIntentChanged(uid, npc, npc.CurrentIntent, intent);
            npc.CurrentIntent = intent;
            npc.IntentStartedAt = now;
            npc.FailedMoves = 0;
        }

        ExecuteIntent(uid, npc, world, now);
    }

    /// <summary>Players press a key to get up after a knockdown, and nothing else does it for a body without one.</summary>
    private void GetUp(EntityUid uid)
    {
        if (!_standing.IsDown(uid)
            || HasComp<KnockedDownComponent>(uid)
            || HasComp<WolfmedDownedComponent>(uid)
            || HasComp<SleepingComponent>(uid)
            || HasComp<LegsParalyzedComponent>(uid)
            || CompOrNull<BuckleComponent>(uid)?.Buckled == true)
            return;

        _laying.TryStandUp(uid);
    }

    private void TickMood(LivingNpcComponent npc, in LivingNpcWorld world)
    {
        var p = npc.Personality;
        var m = npc.Mood;

        // Drift toward a personality baseline.
        m.Fear = Approach(m.Fear, 0.05f * (1f - p.Bravery), 0.04f);
        m.Anger = Approach(m.Anger, 0.08f * p.Temper, 0.03f);
        m.Happiness = Approach(m.Happiness, 0.45f + p.Humor * 0.2f, 0.02f);
        m.Energy = Approach(m.Energy, 0.55f + p.Discipline * 0.15f, 0.015f);
        // Company satisfies for a while: the wish to talk comes back over a minute or two.
        m.SocialNeed = Approach(m.SocialNeed, 0.25f + p.Extraversion * 0.4f, 0.003f);

        // Has to outweigh the drift above to show.
        if (world.Hunger > 0)
        {
            m.Happiness -= 0.015f * world.Hunger;
            m.Energy -= 0.01f * world.Hunger;
        }

        if (world.Thirst > 0)
            m.Happiness -= 0.015f * world.Thirst;

        // Danger in sight keeps the timid scared and the hot-headed angry.
        if (world.Threat != null)
        {
            m.Fear += 0.15f * (1.1f - p.Bravery);
            m.Anger += 0.1f * p.Temper;
        }

        m.Clamp();
    }

    private static float Approach(float value, float target, float delta)
    {
        if (value < target)
            return Math.Min(target, value + delta);
        if (value > target)
            return Math.Max(target, value - delta);
        return value;
    }

    private void OnIntentChanged(EntityUid uid, LivingNpcComponent npc, LivingNpcIntent from, LivingNpcIntent to)
    {
        if (from == LivingNpcIntent.Fight && to != LivingNpcIntent.Fight)
            _combat.LeaveCombat(uid);

        if (from == LivingNpcIntent.Arrest && TryComp<LivingNpcSecurityComponent>(uid, out var security))
            _arrest.Pause(uid, security);

        _movement.Stop(uid);
        npc.Destination = null;
    }
}
