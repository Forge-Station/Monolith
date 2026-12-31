using Content.Shared._Forge.LivingNpc;
using Content.Shared._Forge.LivingNpc.Components;

namespace Content.Server._Forge.LivingNpc;

public sealed partial class LivingNpcBrainSystem
{
    private LivingNpcIntent PickIntent(EntityUid uid, LivingNpcComponent npc, in LivingNpcWorld world, TimeSpan now)
    {
        // The law comes before everything but an outright enemy.
        if (world.Threat == null
            && TryComp<LivingNpcSecurityComponent>(uid, out var security)
            && (security.OnDuty || world.Offender != null))
            return LivingNpcIntent.Arrest;

        // Finish the bite or the bandage, unless someone is coming for them.
        if (world.Threat == null
            && npc.CurrentIntent is LivingNpcIntent.Eat or LivingNpcIntent.Help
            && _items.IsBusy(uid))
            return npc.CurrentIntent;

        var best = LivingNpcIntent.Idle;
        var bestScore = 0.05f;

        void Consider(LivingNpcIntent intent, float score)
        {
            if (score > bestScore)
            {
                best = intent;
                bestScore = score;
            }
        }

        var p = npc.Personality;
        var m = npc.Mood;

        if (world.Threat != null)
        {
            var close = Math.Clamp(1f - world.ThreatDist / Math.Max(npc.VisionRange, 0.1f), 0f, 1f);
            Consider(LivingNpcIntent.Flee, 0.3f + m.Fear * (1.2f - p.Bravery) * (0.45f + close));
            if (npc.WillFight)
                Consider(LivingNpcIntent.Fight, 0.3f + (m.Anger * 0.65f + p.Bravery * 0.55f) * (0.4f + close) * (1.05f - m.Fear * 0.5f));
        }
        else if (!string.IsNullOrEmpty(npc.QueuedSpeech))
        {
            Consider(LivingNpcIntent.Converse, 1.35f);
        }

        if (world.Injured != null)
            Consider(LivingNpcIntent.Help, p.Agreeableness * (1f - m.Fear) * (npc.CanTreat ? 1f : 0.7f));

        if (world.NearbyPerson != null)
        {
            var greeted = TryComp<LivingNpcSocialComponent>(uid, out var social) &&
                          social.Greeted.Contains(world.NearbyPerson.Value);
            var socialScore = p.Extraversion * (0.2f + m.SocialNeed) * (1f - m.Fear * 0.7f);
            if (world.NearbyPersonIsPlayer && !greeted)
                socialScore += 0.25f;
            Consider(LivingNpcIntent.Socialize, socialScore);
        }

        var need = Math.Max(world.Hunger, world.Thirst);
        if (need > 0)
        {
            // With nothing in sight the hunger still nags, but life goes on.
            var eat = need > 1 ? 0.8f : 0.45f;
            Consider(LivingNpcIntent.Eat, world.Meal != null ? eat : eat * 0.3f);
        }

        if (TryComp<LivingNpcRoutineComponent>(uid, out var routine))
        {
            var spot = routine.CurrentSpot != null;
            switch (routine.PreferredSpot)
            {
                case LivingNpcSpotKind.Work:
                case LivingNpcSpotKind.Patrol:
                    Consider(LivingNpcIntent.Work, (0.2f + p.Discipline * 0.35f) * (0.5f + m.Energy * 0.5f) * (spot ? 1f : 0.35f));
                    break;
                case LivingNpcSpotKind.Social when spot:
                    Consider(LivingNpcIntent.Socialize, 0.2f + p.Extraversion * 0.25f);
                    break;
                case LivingNpcSpotKind.Rest:
                    Consider(LivingNpcIntent.Rest, (spot ? 0.3f : 0f) + (1f - m.Energy) * 0.4f);
                    break;
            }
        }

        if (world.Stranger != null)
            Consider(LivingNpcIntent.Investigate, p.Curiosity * 0.4f * (1f - m.Fear));

        Consider(LivingNpcIntent.Wander, 0.12f + (1f - p.Discipline) * 0.18f + (1f - m.Energy) * 0.05f);
        Consider(LivingNpcIntent.Fidget, 0.1f + p.Humor * 0.08f);
        Consider(LivingNpcIntent.Idle, 0.08f + (1f - p.Extraversion) * 0.08f);

        if (best == npc.CurrentIntent)
            return best;

        var minDuration = npc.CurrentIntent is LivingNpcIntent.Fight or LivingNpcIntent.Flee or LivingNpcIntent.Converse
            ? 0.2
            : 0.75;

        if (world.Threat == null && (now - npc.IntentStartedAt).TotalSeconds < minDuration && npc.IntentStartedAt != TimeSpan.Zero)
            return npc.CurrentIntent;

        if (npc.CurrentIntent is not (LivingNpcIntent.Idle or LivingNpcIntent.Fidget) &&
            bestScore < ScoreCurrent(uid, npc, world) * 1.2f + 0.04f)
            return npc.CurrentIntent;

        return best;
    }

    /// <summary>How much the current intent resists being swapped for another. An intent whose reason is gone does not.</summary>
    private float ScoreCurrent(EntityUid uid, LivingNpcComponent npc, in LivingNpcWorld world)
    {
        return npc.CurrentIntent switch
        {
            LivingNpcIntent.Converse when !string.IsNullOrEmpty(npc.QueuedSpeech) && world.Threat == null => 1.2f,
            LivingNpcIntent.Flee when world.Threat != null => 0.7f,
            LivingNpcIntent.Fight when world.Threat != null => 0.7f,
            LivingNpcIntent.Help when world.Injured != null => 0.35f,
            LivingNpcIntent.Eat when world.Meal != null => 0.35f,
            LivingNpcIntent.Work when TryComp<LivingNpcRoutineComponent>(uid, out var routine)
                                      && routine.PreferredSpot is LivingNpcSpotKind.Work or LivingNpcSpotKind.Patrol
                => npc.Personality.Discipline * 0.15f,
            _ => 0f,
        };
    }
}
