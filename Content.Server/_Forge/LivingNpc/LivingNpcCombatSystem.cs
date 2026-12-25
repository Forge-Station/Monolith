using Content.Server._WF.NpcCrew.Systems;
using Content.Server.NPC.Components;
using Content.Shared._Forge.LivingNpc;
using Content.Shared._Forge.LivingNpc.Components;
using Content.Shared._Onyx.Wounds;
using Content.Shared.CombatMode;
using Content.Shared.Damage;
using Content.Shared.Interaction;
using Content.Shared.Mobs.Components;
using Content.Shared.NPC.Systems;
using Content.Shared.Weapons.Melee;
using Robust.Shared.Random;

namespace Content.Server._Forge.LivingNpc;

public sealed partial class LivingNpcCombatSystem : EntitySystem
{
    [Dependency] private LivingNpcArrestSystem _arrest = default!;
    [Dependency] private LivingNpcGearSystem _gear = default!;
    [Dependency] private LivingNpcMemorySystem _memory = default!;
    [Dependency] private LivingNpcMovementSystem _movement = default!;
    [Dependency] private NpcFactionSystem _factions = default!;
    [Dependency] private SharedCombatModeSystem _combat = default!;
    [Dependency] private SharedInteractionSystem _interaction = default!;
    [Dependency] private SharedMeleeWeaponSystem _melee = default!;
    [Dependency] private WFCrewSystem _crew = default!;
    [Dependency] private IRobustRandom _random = default!;

    private const float ShootingRange = 6f;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<LivingNpcComponent, DamageChangedEvent>(OnDamage);
        SubscribeLocalEvent<LivingNpcComponent, PartDamageModifyEvent>(OnPartDamage);
    }

    private void OnDamage(Entity<LivingNpcComponent> ent, ref DamageChangedEvent args)
    {
        if (args.DamageIncreased)
            OnAttacked(ent, args.Origin);
    }

    /// <summary>Bodies with wounds take hits on their parts, and only this event says who dealt them.</summary>
    private void OnPartDamage(Entity<LivingNpcComponent> ent, ref PartDamageModifyEvent args)
    {
        OnAttacked(ent, args.Origin);
    }

    private void OnAttacked(Entity<LivingNpcComponent> ent, EntityUid? attacker)
    {
        if (attacker is not { Valid: true } source)
            return;

        // Hitscan guns blame themselves. Turrets and other machines are nobody to run from or fight.
        var origin = _crew.Wielder(source);
        if (origin == ent.Owner || !HasComp<MobStateComponent>(origin))
            return;

        // Officers do not turn on each other over a stray shot.
        TryComp<LivingNpcSecurityComponent>(ent, out var security);
        if (security != null && HasComp<LivingNpcSecurityComponent>(origin))
            return;

        if (!TryComp<LivingNpcMemoryComponent>(ent, out var memory))
            return;

        _memory.NoteHurt(memory, origin);

        var personality = ent.Comp.Personality;
        ent.Comp.Mood.Fear = Math.Clamp(ent.Comp.Mood.Fear + 0.22f * (1.1f - personality.Bravery), 0f, 1f);
        ent.Comp.Mood.Anger = Math.Clamp(ent.Comp.Mood.Anger + 0.28f * personality.Temper, 0f, 1f);
        ent.Comp.Mood.Happiness = Math.Clamp(ent.Comp.Mood.Happiness - 0.18f, 0f, 1f);

        // Asleep, down or driven by a player: remember it, but do not act.
        if (!HasComp<ActiveLivingNpcComponent>(ent))
            return;

        ent.Comp.QueuedSpeech = null;
        ent.Comp.CurrentTarget = origin;

        // Outright enemies are fought, everybody else is arrested.
        if (security != null && !IsEnemy(ent, origin))
        {
            _arrest.OnAttacked(ent, ent.Comp, security, origin);
            SwitchIntent(ent.Comp, LivingNpcIntent.Arrest);
            return;
        }

        if (ent.Comp.WillFight && personality.Bravery + ent.Comp.Mood.Anger >= 0.85f && ent.Comp.Mood.Fear < 0.7f)
        {
            SwitchIntent(ent.Comp, LivingNpcIntent.Fight);
        }
        else
        {
            LeaveCombat(ent);
            SwitchIntent(ent.Comp, LivingNpcIntent.Flee);
        }
    }

    /// <summary>The same reading of factions as when looking for hostiles around.</summary>
    private bool IsEnemy(EntityUid uid, EntityUid other)
    {
        return _factions.IsHostileFactionMember(uid, other) && !_factions.IsEntityFriendly(uid, other);
    }

    public void TickMelee(EntityUid uid, LivingNpcComponent npc)
    {
        if (npc.CurrentTarget is not { Valid: true } target || TerminatingOrDeleted(target))
            return;

        if (!TryComp<CombatModeComponent>(uid, out var combat))
            return;

        if (!combat.IsInCombatMode)
            _combat.SetInCombatMode(uid, true, combat);

        if (!_melee.TryGetWeapon(uid, out var weaponUid, out var weapon))
            return;

        if (_movement.Distance(uid, target) > weapon.Range)
        {
            _movement.MoveToEntity(uid, target, Math.Max(0.6f, weapon.Range * 0.6f));
            return;
        }

        if (_random.Prob(0.18f))
            _melee.AttemptLightAttackMiss(uid, weaponUid, weapon, Transform(target).Coordinates);
        else
            _melee.AttemptLightAttack(uid, weaponUid, weapon, target);
    }

    /// <summary>
    /// Shoots someone with a carried stun gun or a real one, closing in when there is no clear shot.
    /// False when there is nothing to shoot with.
    /// </summary>
    public bool TickRanged(EntityUid uid, EntityUid target, bool lethal)
    {
        if (!_gear.TryReadyGun(uid, lethal))
            return false;

        _movement.Activate(uid);
        EnsureComp<NPCRangedCombatComponent>(uid).Target = target;

        if (_interaction.InRangeUnobstructed(uid, target, ShootingRange))
            _movement.Stop(uid);
        else
            _movement.MoveToEntity(uid, target, ShootingRange * 0.6f);
        return true;
    }

    public void CeaseFire(EntityUid uid)
    {
        RemComp<NPCRangedCombatComponent>(uid);
        LeaveCombatMode(uid);
    }

    public void LeaveCombat(EntityUid uid)
    {
        CeaseFire(uid);
        if (HasComp<LivingNpcSecurityComponent>(uid))
            _gear.Stow(uid);
    }

    private void LeaveCombatMode(EntityUid uid)
    {
        if (TryComp<CombatModeComponent>(uid, out var combat) && combat.IsInCombatMode)
            _combat.SetInCombatMode(uid, false, combat);
    }

    private static void SwitchIntent(LivingNpcComponent npc, LivingNpcIntent intent)
    {
        npc.CurrentIntent = intent;
        npc.IntentStartedAt = TimeSpan.Zero;
        npc.Destination = null;
        npc.FailedMoves = 0;
    }
}
