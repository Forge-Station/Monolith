using Content.Shared._Forge.LivingNpc;
using Content.Shared._Forge.LivingNpc.Components;
using Content.Shared.Damage;
using Content.Shared.Examine;
using Content.Shared.Ghost;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.NPC.Systems;
using Robust.Shared.Player;

namespace Content.Server._Forge.LivingNpc;

public sealed partial class LivingNpcBrainSystem
{
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private ExamineSystemShared _examine = default!;
    [Dependency] private LivingNpcItemSystem _items = default!;
    [Dependency] private NpcFactionSystem _factions = default!;

    private LivingNpcWorld Perceive(EntityUid uid, LivingNpcComponent npc, TimeSpan now)
    {
        var world = new LivingNpcWorld();
        TryComp<LivingNpcMemoryComponent>(uid, out var memory);
        (world.Hunger, world.Thirst) = _items.GetNeeds(uid);
        var range = npc.VisionRange;

        foreach (var other in _lookup.GetEntitiesInRange(uid, range, LookupFlags.Dynamic | LookupFlags.Sundries))
        {
            if (other == uid || TerminatingOrDeleted(other) || HasComp<GhostComponent>(other))
                continue;

            if (other == npc.AvoidTarget && now < npc.AvoidUntil)
                continue;

            var dist = _movement.Distance(uid, other);
            ConsiderPerson(uid, npc, memory, ref world, other, dist, now);
            ConsiderMeal(uid, npc, ref world, other, dist);
        }

        foreach (var hostile in _factions.GetNearbyHostiles(uid, range))
        {
            if (hostile == uid || !_mobState.IsAlive(hostile) || !CanSee(uid, hostile, range))
                continue;

            ConsiderThreat(ref world, hostile, _movement.Distance(uid, hostile));
        }

        return world;
    }

    private bool CanSee(EntityUid uid, EntityUid other, float range)
    {
        return _examine.InRangeUnOccluded(uid, other, range);
    }

    private void ConsiderPerson(
        EntityUid uid,
        LivingNpcComponent npc,
        LivingNpcMemoryComponent? memory,
        ref LivingNpcWorld world,
        EntityUid other,
        float dist,
        TimeSpan now)
    {
        var isPlayer = HasComp<ActorComponent>(other);
        TryComp<LivingNpcComponent>(other, out var otherNpc);
        var isMob = TryComp<MobStateComponent>(other, out var mob);

        if (!isPlayer && otherNpc == null && !isMob)
            return;

        var grudge = memory != null && _memory.HasGrudge(memory, other);
        var needsHelp = !grudge
                        && isMob
                        && (world.Injured == null || dist < world.InjuredDist)
                        && NeedsHelp(npc, other, mob!, isPlayer || otherNpc != null);
        // Checked for bodies without a player too, or logging off would shake off the law.
        var security = HasComp<LivingNpcSecurityComponent>(uid) && _mobState.IsAlive(other);
        var offender = security && _arrest.IsOffender(uid, other, grudge);
        // Workmates seem closer than they are.
        var affinity = otherNpc?.Group != null && otherNpc.Group == npc.Group ? dist * 0.5f : dist;

        // Looking for walls in between is the dear part, so it is spared for those who would change nothing.
        if (!isPlayer && !grudge && !needsHelp && !offender
            && (otherNpc == null
                || world.NearbyPerson != null && (world.NearbyPersonIsPlayer || affinity >= world.NearbyPersonDist)))
            return;

        if (!CanSee(uid, other, npc.VisionRange))
            return;

        if (needsHelp)
        {
            world.Injured = other;
            world.InjuredDist = dist;
        }

        if (security)
        {
            if (offender)
            {
                if (world.Offender == null || dist < world.OffenderDist)
                {
                    world.Offender = other;
                    world.OffenderDist = dist;
                }

                return;
            }

            // Whoever a colleague is dealing with is no threat, grudge or not.
            grudge = false;
        }

        if (!isPlayer && otherNpc == null || !_mobState.IsAlive(other))
            return;

        if (memory != null)
        {
            _memory.NoteSeen(uid, memory, other);

            if (isPlayer && !grudge && _memory.IsStranger(memory, other)
                && (world.Stranger == null || dist < world.StrangerDist))
            {
                world.Stranger = other;
                world.StrangerDist = dist;
            }
        }

        if (grudge)
        {
            ConsiderThreat(ref world, other, dist);
            return;
        }

        if (world.NearbyPerson == null
            || isPlayer && !world.NearbyPersonIsPlayer
            || isPlayer == world.NearbyPersonIsPlayer && affinity < world.NearbyPersonDist)
        {
            world.NearbyPerson = other;
            world.NearbyPersonDist = affinity;
            world.NearbyPersonIsPlayer = isPlayer;
        }
    }

    /// <summary>Anyone in crit needs help; those who can treat wounds also look after the walking hurt.</summary>
    private bool NeedsHelp(LivingNpcComponent npc, EntityUid other, MobStateComponent mob, bool person)
    {
        if (mob.CurrentState == MobState.Critical)
            return true;

        return npc.CanTreat
               && person
               && mob.CurrentState == MobState.Alive
               && TryComp<DamageableComponent>(other, out var damageable)
               && damageable.TotalDamage >= npc.TreatThreshold;
    }

    private static void ConsiderThreat(ref LivingNpcWorld world, EntityUid other, float dist)
    {
        if (world.Threat != null && dist >= world.ThreatDist)
            return;

        world.Threat = other;
        world.ThreatDist = dist;
    }

    private void ConsiderMeal(EntityUid uid, LivingNpcComponent npc, ref LivingNpcWorld world, EntityUid other, float dist)
    {
        if (world.Meal != null && dist >= world.MealDist)
            return;

        if (!(world.Hunger > 0 && _items.IsEdible(uid, other) || world.Thirst > 0 && _items.IsDrinkable(other)))
            return;

        if (!CanSee(uid, other, npc.VisionRange))
            return;

        world.Meal = other;
        world.MealDist = dist;
    }
}

/// <summary>What the NPC notices around it during one thought.</summary>
public struct LivingNpcWorld
{
    public EntityUid? NearbyPerson;
    public float NearbyPersonDist;
    public bool NearbyPersonIsPlayer;
    public EntityUid? Threat;
    public float ThreatDist;
    public EntityUid? Offender;
    public float OffenderDist;
    public EntityUid? Injured;
    public float InjuredDist;
    public EntityUid? Meal;
    public float MealDist;
    public EntityUid? Stranger;
    public float StrangerDist;
    public int Hunger;
    public int Thirst;
}
