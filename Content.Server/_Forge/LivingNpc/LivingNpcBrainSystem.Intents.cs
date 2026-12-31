using System.Numerics;
using Content.Shared._Forge.LivingNpc;
using Content.Shared._Forge.LivingNpc.Components;
using Content.Shared.ActionBlocker;
using Content.Shared.Buckle;
using Content.Shared.Buckle.Components;
using Content.Shared.IdentityManagement;
using Content.Shared.Interaction;
using Content.Shared.Movement.Pulling.Components;
using Robust.Shared.Map;
using Robust.Shared.Random;

namespace Content.Server._Forge.LivingNpc;

public sealed partial class LivingNpcBrainSystem
{
    [Dependency] private ActionBlockerSystem _blocker = default!;
    [Dependency] private RotateToFaceSystem _rotate = default!;
    [Dependency] private SharedBuckleSystem _buckle = default!;

    /// <summary>How close counts as standing at a marker.</summary>
    private const float SpotReach = 1.4f;

    /// <summary>How far one can still talk to the person they were talking to.</summary>
    private const float PartnerRange = 6f;

    /// <summary>How long something unreachable or useless is left alone.</summary>
    private static readonly TimeSpan AvoidTime = TimeSpan.FromSeconds(20);

    private static readonly string[] FidgetEmotes = { "Sigh", "Yawn", "Cough", "Laugh" };

    /// <summary>Which way to try running, starting straight away from the danger.</summary>
    private static readonly float[] FleeAngles = { 0f, 35f, -35f, 70f, -70f, 110f, -110f };

    private void ExecuteIntent(EntityUid uid, LivingNpcComponent npc, in LivingNpcWorld world, TimeSpan now)
    {
        if (TryComp<PullableComponent>(uid, out var pullable) && pullable.BeingPulled)
        {
            _movement.Stop(uid);
            return;
        }

        // Whoever has somewhere to be gets up first. If the straps hold, steering simply finds no way to move.
        if (npc.CurrentIntent is not (LivingNpcIntent.Idle or LivingNpcIntent.Fidget or LivingNpcIntent.Rest or LivingNpcIntent.Converse)
            && TryComp<BuckleComponent>(uid, out var buckle) && buckle.Buckled)
        {
            _buckle.TryUnbuckle((uid, buckle), uid, false);
        }

        switch (npc.CurrentIntent)
        {
            case LivingNpcIntent.Idle:
                ExecuteIdle(uid);
                break;
            case LivingNpcIntent.Fidget:
                ExecuteFidget(uid, npc);
                break;
            case LivingNpcIntent.Wander:
                ExecuteWander(uid, npc, now);
                break;
            case LivingNpcIntent.Work:
                ExecuteGoToSpot(uid, npc, LivingNpcSpeechKind.Work, now);
                break;
            case LivingNpcIntent.Rest:
                ExecuteGoToSpot(uid, npc, LivingNpcSpeechKind.Idle, now);
                npc.Mood.Energy = Math.Clamp(npc.Mood.Energy + 0.04f, 0f, 1f);
                break;
            case LivingNpcIntent.Socialize:
                ExecuteSocialize(uid, npc, world, now);
                break;
            case LivingNpcIntent.Converse:
                ExecuteConverse(uid, npc);
                break;
            case LivingNpcIntent.Eat:
                ExecuteEat(uid, npc, world, now);
                break;
            case LivingNpcIntent.Investigate:
                ExecuteInvestigate(uid, npc, world, now);
                break;
            case LivingNpcIntent.Help:
                ExecuteHelp(uid, npc, world, now);
                break;
            case LivingNpcIntent.Flee:
                ExecuteFlee(uid, npc, world);
                break;
            case LivingNpcIntent.Fight:
                ExecuteFight(uid, npc, world);
                break;
            case LivingNpcIntent.Arrest:
                ExecuteArrest(uid, npc, world);
                break;
        }

        MaybeIdleChatter(uid, npc, world, now);
    }

    private void ExecuteIdle(EntityUid uid)
    {
        _movement.Stop(uid);
        if (_random.Prob(0.12f))
            _rotate.TryFaceAngle(uid, _random.NextAngle());
    }

    private void ExecuteFidget(EntityUid uid, LivingNpcComponent npc)
    {
        _movement.Stop(uid);
        if (_random.Prob(0.35f))
            _rotate.TryFaceAngle(uid, _random.NextAngle());

        if (_random.Prob(0.2f))
        {
            var emote = _random.Pick(FidgetEmotes);
            if (emote == "Laugh" && npc.Personality.Humor < 0.35f)
                emote = "Sigh";
            _social.TryEmote(uid, npc, emote);
        }
        else if (_random.Prob(0.15f))
        {
            _social.TryCustomEmote(uid, npc, "living-npc-emote-fidget");
        }
    }

    private void ExecuteWander(EntityUid uid, LivingNpcComponent npc, TimeSpan now)
    {
        if (!_blocker.CanMove(uid))
            return;

        if (npc.Destination != null)
        {
            if (_movement.Moving(uid))
                return;

            if (_movement.NoPath(uid))
                npc.FailedMoves++;

            // Look around for a while before strolling on.
            _movement.Stop(uid);
            npc.Destination = null;
            npc.NextWander = now + TimeSpan.FromSeconds(_random.NextFloat(1.5f, 6f));

            if (npc.FailedMoves > 4)
                npc.CurrentIntent = LivingNpcIntent.Idle;
            return;
        }

        if (now < npc.NextWander)
        {
            if (_random.Prob(0.12f))
                _rotate.TryFaceAngle(uid, _random.NextAngle());
            return;
        }

        if (PickWanderDestination(uid, npc) is not { } dest)
        {
            npc.NextWander = now + TimeSpan.FromSeconds(3);
            return;
        }

        npc.Destination = dest;
        _movement.MoveTo(uid, dest, 0.9f);
    }

    /// <summary>A place with a floor near home, or null when there is none around.</summary>
    private EntityCoordinates? PickWanderDestination(EntityUid uid, LivingNpcComponent npc)
    {
        var here = Transform(uid).Coordinates;
        // A home left on another grid or map gives no distance and holds nobody back.
        var fromHome = 0f;
        var hasHome = npc.HomeSet && here.TryDistance(EntityManager, npc.Home, out fromHome);
        var tooFar = hasHome && fromHome > npc.HomeRadius * 0.85f;

        for (var attempt = 0; attempt < 8; attempt++)
        {
            var dest = tooFar
                ? npc.Home.Offset(_random.NextVector2(0.5f, Math.Max(1f, npc.HomeRadius * 0.4f)))
                : here.Offset(_random.NextVector2(1.2f, Math.Max(1.5f, npc.WanderRange)));

            if (!tooFar && hasHome && npc.Home.TryDistance(EntityManager, dest, out var dist) && dist > npc.HomeRadius)
                continue;

            if (_movement.HasFloor(uid, dest))
                return dest;
        }

        return null;
    }

    private void ExecuteGoToSpot(EntityUid uid, LivingNpcComponent npc, LivingNpcSpeechKind chatter, TimeSpan now)
    {
        if (!TryComp<LivingNpcRoutineComponent>(uid, out var routine)
            || routine.CurrentSpot is not { } spot
            || TerminatingOrDeleted(spot))
        {
            // Nowhere in particular to do it.
            if (npc.CurrentIntent == LivingNpcIntent.Rest)
                ExecuteIdle(uid);
            else
                ExecuteWander(uid, npc, now);
            return;
        }

        npc.CurrentTarget = spot;
        if (_movement.InRange(uid, spot, SpotReach))
        {
            _movement.Stop(uid);
            if (_random.Prob(0.08f))
                TryChatter(uid, npc, chatter);
            return;
        }

        if (_movement.NoPath(uid))
        {
            // Blocked off: do without the marker until the next shift.
            _movement.Stop(uid);
            routine.CurrentSpot = null;
            return;
        }

        _movement.MoveToEntity(uid, spot, 1.1f);
    }

    /// <summary>
    /// Walks up to something. Returns true once within reach; gives up on the target for a while when there is no way.
    /// </summary>
    private bool Approach(EntityUid uid, LivingNpcComponent npc, EntityUid target, float reach, TimeSpan now)
    {
        var sameTarget = npc.CurrentTarget == target;
        npc.CurrentTarget = target;

        if (_movement.InRange(uid, target, reach))
        {
            _movement.Stop(uid);
            Face(uid, target);
            return true;
        }

        if (sameTarget && _movement.NoPath(uid))
        {
            _movement.Stop(uid);
            Avoid(npc, target, now);
            return false;
        }

        _movement.MoveToEntity(uid, target, reach * 0.75f);
        return false;
    }

    private static void Avoid(LivingNpcComponent npc, EntityUid target, TimeSpan now)
    {
        npc.AvoidTarget = target;
        npc.AvoidUntil = now + AvoidTime;
        npc.CurrentTarget = null;
        npc.CurrentIntent = LivingNpcIntent.Idle;
    }

    private void ExecuteSocialize(EntityUid uid, LivingNpcComponent npc, in LivingNpcWorld world, TimeSpan now)
    {
        if (npc.ConversationPartner is { } old &&
            (TerminatingOrDeleted(old) || !_mobState.IsAlive(old) || !_movement.InRange(uid, old, PartnerRange)))
            npc.ConversationPartner = null;

        if ((npc.ConversationPartner ?? world.NearbyPerson) is not { } person)
        {
            // Nobody around: wait for company where people gather.
            if (TryComp<LivingNpcRoutineComponent>(uid, out var routine)
                && routine is { PreferredSpot: LivingNpcSpotKind.Social, CurrentSpot: not null })
                ExecuteGoToSpot(uid, npc, LivingNpcSpeechKind.Idle, now);
            else
                npc.CurrentIntent = LivingNpcIntent.Idle;
            return;
        }

        if (!Approach(uid, npc, person, 2.2f, now))
            return;

        if (TryComp<LivingNpcSocialComponent>(uid, out var social) && social.Greeted.Add(person))
        {
            npc.QueuedSpeech = _social.PickLine(npc, LivingNpcSpeechKind.Greeting, Identity.Name(person, EntityManager, uid));
            npc.CurrentIntent = LivingNpcIntent.Converse;
            return;
        }

        if (_random.Prob(0.25f * npc.Personality.Extraversion))
        {
            var kind = HasComp<LivingNpcComponent>(person)
                ? LivingNpcSpeechKind.NpcChat
                : LivingNpcSpeechKind.SmallTalk;
            TryChatter(uid, npc, kind, person);
        }
        else if (_random.Prob(0.1f))
        {
            _social.TryCustomEmote(uid, npc, "living-npc-emote-wave");
        }
    }

    private void ExecuteConverse(EntityUid uid, LivingNpcComponent npc)
    {
        if (npc.CurrentTarget is { } target && !TerminatingOrDeleted(target))
            Face(uid, target);

        _movement.Stop(uid);

        if (!string.IsNullOrEmpty(npc.QueuedSpeech)
            && _social.TrySay(uid, npc, npc.QueuedSpeech)
            && TryComp<LivingNpcMemoryComponent>(uid, out var memory)
            && npc.CurrentTarget is { } partner && !TerminatingOrDeleted(partner))
            _memory.NoteTalk(uid, memory, partner);

        if (string.IsNullOrEmpty(npc.QueuedSpeech))
            npc.CurrentIntent = LivingNpcIntent.Idle;
    }

    private void ExecuteEat(EntityUid uid, LivingNpcComponent npc, in LivingNpcWorld world, TimeSpan now)
    {
        if (_items.IsBusy(uid))
            return;

        if (world.Meal is not { } meal)
        {
            if (_random.Prob(0.05f))
                TryChatter(uid, npc, LivingNpcSpeechKind.Hunger);
            ExecuteWander(uid, npc, now);
            return;
        }

        if (Approach(uid, npc, meal, 1.2f, now) && !_items.TryConsume(uid, meal))
            Avoid(npc, meal, now);
    }

    private void ExecuteInvestigate(EntityUid uid, LivingNpcComponent npc, in LivingNpcWorld world, TimeSpan now)
    {
        if (world.Stranger is not { } stranger)
        {
            npc.CurrentIntent = LivingNpcIntent.Idle;
            return;
        }

        if (Approach(uid, npc, stranger, 2.4f, now) && _random.Prob(0.2f))
            _social.TryCustomEmote(uid, npc, "living-npc-emote-look");
    }

    private void ExecuteHelp(EntityUid uid, LivingNpcComponent npc, in LivingNpcWorld world, TimeSpan now)
    {
        if (_items.IsBusy(uid))
            return;

        if (world.Injured is not { } injured)
        {
            npc.CurrentIntent = LivingNpcIntent.Idle;
            return;
        }

        if (_random.Prob(0.3f))
            TryChatter(uid, npc, LivingNpcSpeechKind.Help);

        if (!Approach(uid, npc, injured, 1.2f, now) || !npc.CanTreat)
            return;

        // Out of supplies, or nothing a bandage would fix.
        if (!_items.TryTreat(uid, injured))
            Avoid(npc, injured, now);
    }

    private void ExecuteFlee(EntityUid uid, LivingNpcComponent npc, in LivingNpcWorld world)
    {
        var threat = world.Threat ?? npc.CurrentTarget;
        if (threat is not { } danger || TerminatingOrDeleted(danger))
        {
            npc.CurrentIntent = LivingNpcIntent.Idle;
            _movement.Stop(uid);
            return;
        }

        npc.CurrentTarget = danger;
        if (_random.Prob(0.3f))
            TryChatter(uid, npc, LivingNpcSpeechKind.Fear);

        if (npc.Destination != null && _movement.Moving(uid))
            return;

        var blocked = _movement.NoPath(uid);
        npc.Destination = PickFleeDestination(uid, npc, danger, blocked);
        if (npc.Destination is { } dest)
            _movement.MoveTo(uid, dest, 0.8f);
        else
            _movement.Stop(uid);
    }

    /// <summary>Somewhere with a floor away from the danger. After a dead end any side will do.</summary>
    private EntityCoordinates? PickFleeDestination(EntityUid uid, LivingNpcComponent npc, EntityUid danger, bool blocked)
    {
        var origin = _transform.GetMapCoordinates(uid);
        var away = origin.Position - _transform.GetMapCoordinates(danger).Position;
        if (blocked || away.LengthSquared() < 0.05f)
            away = _random.NextAngle().ToVec();

        away = Vector2.Normalize(away) * Math.Max(4f, npc.WanderRange);
        foreach (var degrees in FleeAngles)
        {
            var point = origin.Offset(Angle.FromDegrees(degrees).RotateVec(away));
            var dest = _transform.ToCoordinates(Transform(uid).ParentUid, point);
            if (_movement.HasFloor(uid, dest))
                return dest;
        }

        return null;
    }

    private void ExecuteFight(EntityUid uid, LivingNpcComponent npc, in LivingNpcWorld world)
    {
        var target = world.Threat ?? npc.CurrentTarget;
        if (target is not { } enemy || TerminatingOrDeleted(enemy) || !_mobState.IsAlive(enemy))
        {
            npc.CurrentTarget = null;
            npc.CurrentIntent = LivingNpcIntent.Idle;
            _movement.Stop(uid);
            _combat.LeaveCombat(uid);
            return;
        }

        npc.CurrentTarget = enemy;
        if (_random.Prob(0.3f))
            TryChatter(uid, npc, LivingNpcSpeechKind.Anger);
        Face(uid, enemy);

        if (HasComp<LivingNpcSecurityComponent>(uid))
        {
            if (_combat.TickRanged(uid, enemy, true) || _combat.TickRanged(uid, enemy, false))
                return;
            _combat.CeaseFire(uid);
        }

        _combat.TickMelee(uid, npc);
    }

    private void ExecuteArrest(EntityUid uid, LivingNpcComponent npc, in LivingNpcWorld world)
    {
        if (!TryComp<LivingNpcSecurityComponent>(uid, out var security))
            return;

        if (security.Suspect == null && world.Offender is { } offender)
        {
            // Lets go of whoever was being seen off first.
            _arrest.End(uid, security);
            _arrest.Begin(uid, npc, security, offender);
        }

        _arrest.Tick(uid, npc, security);
    }

    private void MaybeIdleChatter(EntityUid uid, LivingNpcComponent npc, in LivingNpcWorld world, TimeSpan now)
    {
        if (!TryComp<LivingNpcSocialComponent>(uid, out var social))
            return;

        if (now < social.NextIdleChat || npc.CurrentIntent is LivingNpcIntent.Fight or LivingNpcIntent.Flee or LivingNpcIntent.Arrest)
            return;

        social.NextIdleChat = now + TimeSpan.FromSeconds(
            _random.NextFloat((float) social.MinSpeechGap.TotalSeconds, (float) social.MaxSpeechGap.TotalSeconds)
            * (1.4f - npc.Personality.Extraversion));

        if (!_random.Prob(0.35f + npc.Personality.Extraversion * 0.4f))
            return;

        var kind = npc.CurrentIntent switch
        {
            LivingNpcIntent.Work => LivingNpcSpeechKind.Work,
            LivingNpcIntent.Socialize when world.NearbyPerson is { } person => HasComp<LivingNpcComponent>(person)
                ? LivingNpcSpeechKind.NpcChat
                : LivingNpcSpeechKind.SmallTalk,
            _ => npc.Mood.DominantKey() switch
            {
                "fear" => LivingNpcSpeechKind.Fear,
                "anger" => LivingNpcSpeechKind.Anger,
                _ => LivingNpcSpeechKind.Idle,
            },
        };

        TryChatter(uid, npc, kind, world.NearbyPerson);
    }

    private void TryChatter(EntityUid uid, LivingNpcComponent npc, LivingNpcSpeechKind kind, EntityUid? toward = null)
    {
        var name = toward is { } other && !TerminatingOrDeleted(other)
            ? Identity.Name(other, EntityManager, uid)
            : null;
        if (_social.PickLine(npc, kind, name) is { } line)
            _social.TrySay(uid, npc, line);
    }

    private void Face(EntityUid uid, EntityUid target)
    {
        _rotate.TryFaceCoordinates(uid, _transform.GetWorldPosition(target));
    }
}
