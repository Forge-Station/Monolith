using Content.Server.Players.PlayTimeTracking;
using Content.Shared._Forge.CCVars;
using Content.Shared._WF.Xenonids;
using Content.Shared._WF.Xenonids.Rank;
using Content.Shared.Mind;
using Content.Shared.NameModifier.EntitySystems;
using Content.Shared.Roles;
using Robust.Shared.Configuration;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server._Forge.Xenonids.Rank;

/// <summary>
/// Gives a player-controlled xenonid its caste job, so playtime is tracked, and ranks it by that playtime.
/// Ported from RMC-14's XenoRoleSystem.
/// </summary>
public sealed partial class XenoRankSystem : EntitySystem
{
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private SharedMindSystem _mind = default!;
    [Dependency] private NameModifierSystem _nameModifier = default!;
    [Dependency] private PlayTimeTrackingManager _playTime = default!;
    [Dependency] private IPrototypeManager _prototype = default!;
    [Dependency] private SharedRoleSystem _role = default!;

    private static readonly ProtoId<JobPrototype> LarvaRole = "CMXenoLarva";

    private TimeSpan _rankTwoTime;
    private TimeSpan _rankThreeTime;
    private TimeSpan _rankFourTime;
    private TimeSpan _rankFiveTime;
    private TimeSpan _rankSixTime;

    private readonly HashSet<EntityUid> _pending = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<XenoComponent, PlayerAttachedEvent>(OnPlayerAttached);

        Subs.CVar(_config, ForgeCCVars.XenoRankTwoHours, v => _rankTwoTime = TimeSpan.FromHours(v), true);
        Subs.CVar(_config, ForgeCCVars.XenoRankThreeHours, v => _rankThreeTime = TimeSpan.FromHours(v), true);
        Subs.CVar(_config, ForgeCCVars.XenoRankFourHours, v => _rankFourTime = TimeSpan.FromHours(v), true);
        Subs.CVar(_config, ForgeCCVars.XenoRankFiveHours, v => _rankFiveTime = TimeSpan.FromHours(v), true);
        Subs.CVar(_config, ForgeCCVars.XenoRankSixHours, v => _rankSixTime = TimeSpan.FromHours(v), true);
    }

    private void OnPlayerAttached(Entity<XenoComponent> xeno, ref PlayerAttachedEvent args)
    {
        // The mind may still be moving over, so handle it next tick.
        _pending.Add(xeno);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        foreach (var uid in _pending)
        {
            if (!TryComp(uid, out XenoComponent? xeno) ||
                !TryComp(uid, out ActorComponent? actor) ||
                !_mind.TryGetMind(uid, out var mindId, out var mind))
            {
                continue;
            }

            _role.MindAddJobRole(mindId, mind, silent: true, jobPrototype: xeno.Role);

            var rank = EnsureComp<XenoRankComponent>(uid);
            rank.Rank = GetRank(GetPlayTime(actor.PlayerSession, xeno.Role));
            Dirty(uid, rank);
            _nameModifier.RefreshNameModifiers(uid);
        }

        _pending.Clear();
    }

    private TimeSpan GetPlayTime(ICommonSession player, ProtoId<JobPrototype> job)
    {
        if (!_playTime.TryGetTrackerTimes(player, out var times))
            return TimeSpan.Zero;

        // A larva has no history of its own, so it is ranked by all time spent as a xenonid.
        if (job == LarvaRole)
        {
            var total = TimeSpan.Zero;
            foreach (var (tracker, time) in times)
            {
                if (tracker.StartsWith("CMJobXeno", StringComparison.Ordinal))
                    total += time;
            }

            return total;
        }

        return _prototype.TryIndex(job, out var proto) && times.TryGetValue(proto.PlayTimeTracker, out var played)
            ? played
            : TimeSpan.Zero;
    }

    private int GetRank(TimeSpan time)
    {
        if (time > _rankSixTime)
            return 6;
        if (time > _rankFiveTime)
            return 5;
        if (time > _rankFourTime)
            return 4;
        if (time > _rankThreeTime)
            return 3;
        if (time > _rankTwoTime)
            return 2;

        return 0;
    }
}
