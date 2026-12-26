using Content.Server._Forge.LivingNpc.Components;
using Content.Server._NF.SectorServices;
using Content.Server.CriminalRecords.Systems;
using Content.Server.StationRecords.Systems;
using Content.Shared._Forge.LivingNpc.Components;
using Content.Shared._WF.Wolfmed.Consciousness;
using Content.Shared.CriminalRecords;
using Content.Shared.Cuffs;
using Content.Shared.Cuffs.Components;
using Content.Shared.Damage.Components;
using Content.Shared.DeviceLinking.Components;
using Content.Shared.DeviceLinking.Systems;
using Content.Shared.Doors.Components;
using Content.Shared.Doors.Systems;
using Content.Shared.Examine;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.IdentityManagement;
using Content.Shared.Interaction;
using Content.Shared.Item.ItemToggle;
using Content.Shared.Mobs.Systems;
using Content.Shared.Movement.Pulling.Components;
using Content.Shared.Movement.Pulling.Systems;
using Content.Shared.Security;
using Content.Shared.Security.Components;
using Content.Shared.StationRecords;
using Content.Shared.Stunnable;
using Robust.Shared.Timing;

namespace Content.Server._Forge.LivingNpc;

/// <summary>
/// How living security NPCs arrest people: an order to stop, the stun gun for those who run, live rounds for those who
/// hit back, then cuffs, a walk to a cell and its timer. Each thought looks at the state the suspect is in rather than
/// at a saved stage, so slipped cuffs or a broken grip put the officer back on the right step by themselves.
/// </summary>
public sealed partial class LivingNpcArrestSystem : EntitySystem
{
    [Dependency] private CriminalRecordsSystem _criminal = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private ExamineSystemShared _examine = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private ItemToggleSystem _toggle = default!;
    [Dependency] private LivingNpcCombatSystem _combat = default!;
    [Dependency] private LivingNpcGearSystem _gear = default!;
    [Dependency] private LivingNpcItemSystem _items = default!;
    [Dependency] private LivingNpcMemorySystem _memory = default!;
    [Dependency] private LivingNpcMovementSystem _movement = default!;
    [Dependency] private LivingNpcSocialSystem _social = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private PullingSystem _pulling = default!;
    [Dependency] private RotateToFaceSystem _rotate = default!;
    [Dependency] private SectorServiceSystem _sector = default!;
    [Dependency] private SharedCuffableSystem _cuffs = default!;
    [Dependency] private SharedDoorSystem _doors = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SignalTimerSystem _timers = default!;
    [Dependency] private StationRecordsSystem _records = default!;

    /// <summary>Handcuffs only go on at arm's length.</summary>
    private const float CuffRange = 0.95f;

    private const float GrabRange = 1.3f;

    /// <summary>How close to the marker the officer has to be to put the prisoner in.</summary>
    private const float CellReach = 0.8f;

    /// <summary>A cuffed suspect who walks off this far is stunned again.</summary>
    private const float CuffedLeash = 4f;

    /// <summary>
    /// A door closing or someone in the way loses the path just like a wall does, so a cell is given up only after a few tries.
    /// </summary>
    private const int CellTries = 3;

    private static readonly TimeSpan PrisonerCheck = TimeSpan.FromSeconds(1);

    private readonly HashSet<Entity<SignalTimerComponent>> _nearbyTimers = new();
    private readonly HashSet<Entity<DoorComponent>> _nearbyDoors = new();
    private readonly List<Entity<DoorComponent>> _cellDoors = new();
    private readonly List<Entity<LivingNpcPrisonerComponent>> _prisoners = new();
    private TimeSpan _nextPrisonerCheck;

    public override void Update(float frameTime)
    {
        if (_timing.CurTime < _nextPrisonerCheck)
            return;

        _nextPrisonerCheck = _timing.CurTime + PrisonerCheck;
        _prisoners.Clear();
        var query = EntityQueryEnumerator<LivingNpcPrisonerComponent>();
        while (query.MoveNext(out var uid, out var prisoner))
        {
            _prisoners.Add((uid, prisoner));
        }

        foreach (var prisoner in _prisoners)
        {
            CheckPrisoner(prisoner);
        }
    }

    #region Offenders

    /// <summary>
    /// Whether an officer has a reason to arrest someone they see: they are wanted under the name they show, or they
    /// recently hurt this very officer.
    /// </summary>
    public bool IsOffender(EntityUid officer, EntityUid other, bool grudge)
    {
        if (HasComp<LivingNpcPrisonerComponent>(other)
            || HasComp<LivingNpcSecurityComponent>(other)
            || TakenByColleague(officer, other))
            return false;

        return grudge || TryGetWanted(other, out _, out _);
    }

    private bool TryGetWanted(EntityUid uid, out StationRecordKey key, out string? reason)
    {
        reason = null;
        key = default;
        // The icon follows the record, which spares looking up everyone with a clean one.
        if (!HasComp<CriminalRecordComponent>(uid)
            || !TryGetRecord(uid, out key, out var record)
            || record.Status != SecurityStatus.Wanted)
            return false;

        reason = record.Reason;
        return true;
    }

    /// <summary>The criminal record under the name they show. A mask without an ID hides it from officers too.</summary>
    private bool TryGetRecord(EntityUid uid, out StationRecordKey key, out CriminalRecord record)
    {
        key = default;
        record = default!;
        var sector = _sector.GetServiceEntity();
        if (!sector.IsValid() || _records.GetRecordByName(sector, Identity.Name(uid, EntityManager)) is not { } id)
            return false;

        key = new StationRecordKey(id, sector);
        if (!_records.TryGetRecord<CriminalRecord>(key, out var found))
            return false;

        record = found;
        return true;
    }

    /// <summary>Another officer already leads them away.</summary>
    private bool TakenByColleague(EntityUid officer, EntityUid other)
    {
        return CompOrNull<PullableComponent>(other)?.Puller is { } puller
               && puller != officer
               && HasComp<LivingNpcSecurityComponent>(puller);
    }

    #endregion

    #region Arrest

    /// <summary>Takes on a suspect with a spoken order to stop.</summary>
    public void Begin(EntityUid uid, LivingNpcComponent npc, LivingNpcSecurityComponent security, EntityUid suspect)
    {
        Take(uid, security, suspect);
        if (security.Reason.Length == 0)
            security.Reason = Loc.GetString("living-npc-arrest-reason-assault");

        Say(uid, npc, security, LivingNpcSpeechKind.ArrestOrder);
    }

    /// <summary>
    /// Someone hurt the officer. Hitting back during an arrest is answered with live rounds, an attack out of nowhere
    /// with the stun gun.
    /// </summary>
    public void OnAttacked(EntityUid uid, LivingNpcComponent npc, LivingNpcSecurityComponent security, EntityUid attacker)
    {
        if (security.Suspect == attacker)
        {
            if (security.Lethal)
                return;

            // Whoever swings while being locked up is not in the cell yet.
            security.LeaveBy = null;
            RemComp<LivingNpcPrisonerComponent>(attacker);
            security.Lethal = true;
            security.Resisted = true;
            security.Fled = true;
            Say(uid, npc, security, LivingNpcSpeechKind.ArrestResist);
            return;
        }

        End(uid, security);
        Take(uid, security, attacker);
        var assault = Loc.GetString("living-npc-arrest-reason-assault");
        security.Reason = security.Reason.Length == 0 ? assault : $"{security.Reason}; {assault}";
        security.Fled = true;
        Say(uid, npc, security, LivingNpcSpeechKind.ArrestFlee);
    }

    private void Take(EntityUid uid, LivingNpcSecurityComponent security, EntityUid suspect)
    {
        Reset(security);
        security.Suspect = suspect;
        security.OrderedAt = _timing.CurTime;
        security.LastSeen = _timing.CurTime;
        security.ClosestDistance = _movement.Distance(uid, suspect);

        if (TryGetWanted(suspect, out var key, out var reason))
        {
            security.Record = key;
            security.Reason = CleanReason(reason);
        }
        else if (TryGetRecord(suspect, out key, out _))
        {
            security.Record = key;
        }
    }

    private string CleanReason(string? reason)
    {
        reason = reason?.Trim().TrimEnd('.', '!', ' ');
        return string.IsNullOrEmpty(reason) ? Loc.GetString("living-npc-arrest-reason-unknown") : reason;
    }

    /// <summary>One thought of an officer with a suspect.</summary>
    public void Tick(EntityUid uid, LivingNpcComponent npc, LivingNpcSecurityComponent security)
    {
        if (security.Releasing is { } released)
        {
            SeeOff(uid, npc, security, released);
            return;
        }

        // The cuffs are off and the cell is about to be shut: what is left is to see that they stay in.
        if (security.LeaveBy is { } leaveBy)
        {
            Leave(uid, npc, security, leaveBy);
            return;
        }

        if (security.Suspect is not { } suspect || !StillWorthIt(uid, npc, security, suspect))
        {
            End(uid, security);
            return;
        }

        npc.CurrentTarget = suspect;
        if (_items.IsBusy(uid))
            return;

        if (TryComp<LivingNpcPrisonerComponent>(suspect, out var prisoner) && prisoner.Cell == security.Cell)
        {
            FinishJailing(uid, npc, security, suspect, prisoner.Cell);
            return;
        }

        var distance = _movement.Distance(uid, suspect);
        if (IsCuffed(suspect))
        {
            security.Lethal = false;
            if (distance > CuffedLeash && !IsDown(suspect) && _combat.TickRanged(uid, suspect, false))
                return;

            _combat.CeaseFire(uid);
            Escort(uid, npc, security, suspect, distance);
        }
        else if (IsDown(suspect))
        {
            security.Lethal = false;
            _combat.CeaseFire(uid);
            Cuff(uid, npc, security, suspect, distance);
        }
        else if (security.Fled || security.Lethal)
        {
            Subdue(uid, npc, security, suspect);
        }
        else
        {
            Order(uid, npc, security, suspect, distance);
        }
    }

    private bool StillWorthIt(EntityUid uid, LivingNpcComponent npc, LivingNpcSecurityComponent security, EntityUid suspect)
    {
        // Those in crit need a medic, not a cell.
        if (TerminatingOrDeleted(suspect) || _mobState.IsIncapacitated(suspect) || TakenByColleague(uid, suspect))
            return false;

        if (_examine.InRangeUnOccluded(uid, suspect, npc.VisionRange))
        {
            security.LastSeen = _timing.CurTime;
            return true;
        }

        if (_timing.CurTime < security.LastSeen + security.PursuitTime)
            return true;

        Say(uid, npc, security, LivingNpcSpeechKind.ArrestLost);
        return false;
    }

    /// <summary>Walks up to a suspect who was told to stop, and notices when they do not.</summary>
    private void Order(EntityUid uid, LivingNpcComponent npc, LivingNpcSecurityComponent security, EntityUid suspect, float distance)
    {
        var sinceOrder = _timing.CurTime - security.OrderedAt;
        if (sinceOrder < security.OrderGrace)
            security.ClosestDistance = distance;
        security.ClosestDistance = Math.Min(security.ClosestDistance, distance);

        if (distance > security.ClosestDistance + security.FleeDistance || sinceOrder > security.OrderPatience)
        {
            security.Fled = true;
            Say(uid, npc, security, LivingNpcSpeechKind.ArrestFlee);
            Subdue(uid, npc, security, suspect);
            return;
        }

        Cuff(uid, npc, security, suspect, distance);
    }

    private void Subdue(EntityUid uid, LivingNpcComponent npc, LivingNpcSecurityComponent security, EntityUid suspect)
    {
        // Out of live rounds still leaves the stun gun, and without that the baton or fists.
        if (security.Lethal && _combat.TickRanged(uid, suspect, true) || _combat.TickRanged(uid, suspect, false))
            return;

        _combat.CeaseFire(uid);
        if (_gear.TryHold(uid, HasComp<StunbatonComponent>) && _hands.GetActiveItem(uid) is { } baton)
            _toggle.TryActivate(baton, predicted: false);
        _combat.TickMelee(uid, npc);
    }

    private void Cuff(EntityUid uid, LivingNpcComponent npc, LivingNpcSecurityComponent security, EntityUid suspect, float distance)
    {
        if (distance > CuffRange)
        {
            _movement.MoveToEntity(uid, suspect, CuffRange * 0.9f);
            return;
        }

        _movement.Stop(uid);
        Face(uid, suspect);

        if (_gear.TryHold(uid, HasComp<HandcuffComponent>) && _hands.GetActiveItem(uid) is { } cuffs)
            _cuffs.TryCuffing(uid, suspect, cuffs);
        else if (IsDown(suspect))
            // Nothing to tie them with: drag them while they are down.
            Escort(uid, npc, security, suspect, distance);
        else
            security.Fled = true;
    }

    private void Escort(EntityUid uid, LivingNpcComponent npc, LivingNpcSecurityComponent security, EntityUid suspect, float distance)
    {
        if (CompOrNull<PullableComponent>(suspect)?.Puller != uid)
        {
            if (distance > GrabRange)
            {
                _movement.MoveToEntity(uid, suspect, GrabRange * 0.7f);
                return;
            }

            _gear.Stow(uid);
            _movement.Stop(uid);
            _pulling.TryStartPull(uid, suspect);
            return;
        }

        if (security.Cell is not { } cell || TerminatingOrDeleted(cell))
        {
            security.Cell = PickCell(uid, npc, security);
            if (security.Cell is not { } picked)
            {
                HoldWithoutCell(uid, npc, security, suspect);
                return;
            }

            cell = picked;
            security.LostWay = 0;
            security.TakenAt ??= Transform(uid).Coordinates;
            _movement.Stop(uid);
        }

        if (_movement.InRange(uid, cell, CellReach))
        {
            _movement.Stop(uid);
            Jail(uid, npc, security, suspect, cell);
            return;
        }

        if (_movement.NoPath(uid))
        {
            _movement.Stop(uid);
            if (++security.LostWay < CellTries)
                return;

            security.BlockedCells.Add(cell);
            security.Cell = null;
            return;
        }

        _movement.MoveToEntity(uid, cell, CellReach * 0.6f);
    }

    /// <summary>Drops the current arrest: lets go of the suspect, puts the weapon away.</summary>
    public void End(EntityUid uid, LivingNpcSecurityComponent security)
    {
        Pause(uid, security);
        Reset(security);
    }

    /// <summary>Lets go without forgetting the suspect, for when something more urgent comes up.</summary>
    public void Pause(EntityUid uid, LivingNpcSecurityComponent security)
    {
        if ((security.Suspect ?? security.Releasing) is { } suspect
            && TryComp<PullableComponent>(suspect, out var pullable)
            && pullable.Puller == uid)
            _pulling.TryStopPull(suspect, pullable);

        _movement.Stop(uid);
        _combat.CeaseFire(uid);
        _gear.Stow(uid);
    }

    private static void Reset(LivingNpcSecurityComponent security)
    {
        security.Suspect = null;
        security.Reason = string.Empty;
        security.Record = null;
        security.Fled = false;
        security.Lethal = false;
        security.Resisted = false;
        security.Cell = null;
        security.LostWay = 0;
        security.TakenAt = null;
        security.LeaveBy = null;
        security.Releasing = null;
        security.ReleaseAt = null;
        security.ReleaseTold = false;
        security.BlockedCells.Clear();
    }

    private bool IsCuffed(EntityUid uid)
    {
        return TryComp<CuffableComponent>(uid, out var cuffable) && _cuffs.IsCuffed((uid, cuffable));
    }

    private bool IsDown(EntityUid uid)
    {
        return HasComp<StunnedComponent>(uid)
               || HasComp<WolfmedDownedComponent>(uid)
               || CompOrNull<StaminaComponent>(uid)?.Critical == true;
    }

    private void Face(EntityUid uid, EntityUid target)
    {
        _rotate.TryFaceCoordinates(uid, _transform.GetWorldPosition(target));
    }

    #endregion

    #region Speech

    private void Say(EntityUid uid, LivingNpcComponent npc, LivingNpcSecurityComponent security, LivingNpcSpeechKind kind, TimeSpan time = default)
    {
        if (security.Suspect is { } suspect)
            SayAbout(uid, npc, kind, suspect, security.Reason, time);
    }

    private void SayAbout(EntityUid uid, LivingNpcComponent npc, LivingNpcSpeechKind kind, EntityUid about, string reason, TimeSpan time = default)
    {
        if (TerminatingOrDeleted(about))
            return;

        // Orders cannot wait for the usual pause between lines.
        if (_social.PickLine(npc, kind,
                ("name", Identity.Name(about, EntityManager, uid)),
                ("reason", reason),
                ("minutes", Math.Max(1, (int) Math.Round(time.TotalMinutes)))) is { } line)
            _social.SayNow(uid, npc, line);
    }

    /// <summary>Tells a suspect or a prisoner who asks what they were arrested for.</summary>
    public bool TryExplain(EntityUid uid, LivingNpcComponent npc, EntityUid asking)
    {
        if (!TryComp<LivingNpcSecurityComponent>(uid, out var security))
            return false;

        string reason;
        if (security.Suspect == asking)
            reason = security.Reason;
        else if (TryComp<LivingNpcPrisonerComponent>(asking, out var prisoner))
            reason = prisoner.Reason;
        else
            return false;

        SayAbout(uid, npc, LivingNpcSpeechKind.ArrestReason, asking, reason);
        return true;
    }

    /// <summary>Answers a suspect or a released prisoner who talks to the officer at work.</summary>
    public void Retort(EntityUid uid, LivingNpcComponent npc, EntityUid speaker, bool insult)
    {
        if (!TryComp<LivingNpcSecurityComponent>(uid, out var security)
            || security.Suspect != speaker && security.Releasing != speaker)
            return;

        if (insult)
            SayAbout(uid, npc, LivingNpcSpeechKind.Insult, speaker, security.Reason);
        else if (security.Suspect == speaker)
            SayAbout(uid, npc, LivingNpcSpeechKind.ArrestHush, speaker, security.Reason);
        else
            SayAbout(uid, npc, LivingNpcSpeechKind.Reply, speaker, security.Reason);
    }

    #endregion
}
