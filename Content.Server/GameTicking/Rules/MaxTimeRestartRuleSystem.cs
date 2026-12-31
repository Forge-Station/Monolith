using Content.Shared.GameTicking;
using System.Threading;
using Content.Server.Chat.Managers;
using Content.Server._Forge.RoundEnd; // Forge-Change
using Content.Server.RoundEnd; // Forge-Change
using Content.Server.GameTicking.Rules.Components;
using Content.Shared.CCVar; // Forge-Change
using Content.Shared.GameTicking.Components;
using Robust.Shared.Configuration; // Forge-Change
using Timer = Robust.Shared.Timing.Timer;

namespace Content.Server.GameTicking.Rules;

public sealed partial class MaxTimeRestartRuleSystem : GameRuleSystem<MaxTimeRestartRuleComponent>
{
    [Dependency] private IChatManager _chatManager = default!;
    [Dependency] private IConfigurationManager _cfg = default!; // Forge-Change
    [Dependency] private RoundEndSystem _roundEnd = default!; // Forge-Change
    [Dependency] private AutoEvacSystem _autoEvac = default!; // Forge-Change

    private CancellationTokenSource? _restartTimerCancel; // Forge-Change

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<GameRunLevelChangedEvent>(RunLevelChanged);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundRestartCleanup); // Forge-Change
    }

    public override void Shutdown()
    {
        base.Shutdown();
        // Forge-Change-Start
        _restartTimerCancel?.Cancel();
        _restartTimerCancel = null;
        // Forge-Change-End
    }

    // Forge-Change-Start
    private void OnRoundRestartCleanup(RoundRestartCleanupEvent ev)
    {
        _restartTimerCancel?.Cancel();
        _restartTimerCancel = null;
    }
    // Forge-Change-End

    protected override void Started(EntityUid uid, MaxTimeRestartRuleComponent component, GameRuleComponent gameRule, GameRuleStartedEvent args)
    {
        base.Started(uid, component, gameRule, args);

        if(ServerGameTicker.RunLevel == GameRunLevel.InRound)
            RestartTimer(component);
    }

    protected override void Ended(Entity<MaxTimeRestartRuleComponent> rule, ref GameRuleEndedEvent args)
    {
        base.Ended(rule, ref args);
        var component = rule.Comp;

        StopTimer(component);
    }

    public void RestartTimer(MaxTimeRestartRuleComponent component)
    {
        ConfigureLobbyDuration(component); // Forge-Change
        component.TimerCancel.Cancel();
        component.TimerCancel = new CancellationTokenSource();
        // Forge-Change-start
        // An admin holds the shift open with autoevac; releasing it starts the timer again.
        if (_autoEvac.Held)
            return;

        if (component.RoundMaxTime > TimeSpan.Zero)
        {
            Timer.Spawn(component.RoundMaxTime, () => LegacyTimerFired(component), component.TimerCancel.Token);
            return;
        }

        var now = DateTimeOffset.UtcNow;
        var cycleLeadTime = component.EvacuationCallDuration + component.PostRoundDuration + component.LobbyDuration;
        var startAt = GetNextCycleStart(now, component.RestartInterval, cycleLeadTime, component.UtcSlotAnchorHour); // Forge-Change
        var delay = startAt - now;

        Timer.Spawn(delay, () => TimerFired(component), component.TimerCancel.Token);
        // Forge-Change-end
    }

    public void StopTimer(MaxTimeRestartRuleComponent component)
    {
        component.TimerCancel.Cancel();
    }
    // Forge-Change-start
    private void TimerFired(MaxTimeRestartRuleComponent component)
    {
        if (ServerGameTicker.RunLevel != GameRunLevel.InRound)
        {
            RestartTimer(component);
            return;
        }

        _roundEnd.RequestRoundEnd(component.EvacuationCallDuration, null, false, "round-end-system-shuttle-auto-called-announcement");
        _chatManager.DispatchServerAnnouncement(Loc.GetString("rule-restarting-in-seconds", ("seconds", (int) component.EvacuationCallDuration.TotalSeconds)));

        Timer.Spawn(component.EvacuationCallDuration, () => BeginPostRound(component), component.TimerCancel.Token);
    }

    private void BeginPostRound(MaxTimeRestartRuleComponent component)
    {
        if (ServerGameTicker.RunLevel != GameRunLevel.InRound)
            return;

        _roundEnd.EndRound(component.PostRoundDuration);
    }

    private void LegacyTimerFired(MaxTimeRestartRuleComponent component)
    {
        if (ServerGameTicker.RunLevel != GameRunLevel.InRound)
            return;

        ServerGameTicker.EndRound(Loc.GetString("rule-time-has-run-out"));
        var delay = component.RoundEndDelay == TimeSpan.Zero ? component.PostRoundDuration : component.RoundEndDelay;
        _chatManager.DispatchServerAnnouncement(Loc.GetString("rule-restarting-in-seconds", ("seconds", (int) delay.TotalSeconds)));
        // Do not pass TimerCancel: RunLevelChanged(PostRound) calls StopTimer and would cancel RestartRound.
        // Forge-Change-Start: cancel on RoundRestartCleanup so an early manual restart does not leave an orphan timer
        _restartTimerCancel?.Cancel();
        _restartTimerCancel = new CancellationTokenSource();
        var token = _restartTimerCancel.Token;
        Timer.Spawn(delay, () =>
        {
            if (ServerGameTicker.RunLevel == GameRunLevel.PostRound)
                ServerGameTicker.RestartRound();
        }, token);
        // Forge-Change-End
    }

    /// <summary>
    /// Earliest UTC time to begin the evac sequence so the next round starts on a boundary
    /// (anchor + k·interval hours each UTC day).
    /// </summary>
    private static DateTimeOffset GetNextCycleStart(
        DateTimeOffset nowUtc,
        TimeSpan restartInterval,
        TimeSpan cycleLeadTime,
        int utcSlotAnchorHour)
    {
        var intervalHours = Math.Max(1, (int) Math.Round(restartInterval.TotalHours));
        var anchor = ((utcSlotAnchorHour % intervalHours) + intervalHours) % intervalHours;

        DateTimeOffset NextBoundaryStrictlyAfter(DateTimeOffset t)
        {
            var dayStart = new DateTimeOffset(t.Year, t.Month, t.Day, 0, 0, 0, TimeSpan.Zero);
            for (var h = anchor; h < 24; h += intervalHours)
            {
                var boundary = dayStart.AddHours(h);
                if (boundary > t)
                    return boundary;
            }

            return dayStart.AddDays(1).AddHours(anchor);
        }

        var nextBoundary = NextBoundaryStrictlyAfter(nowUtc);
        var cycleStart = nextBoundary - cycleLeadTime;
        while (cycleStart <= nowUtc)
        {
            nextBoundary = NextBoundaryStrictlyAfter(nextBoundary);
            cycleStart = nextBoundary - cycleLeadTime;
        }

        return cycleStart;
    }

    private void ConfigureLobbyDuration(MaxTimeRestartRuleComponent component)
    {
        var current = _cfg.GetCVar(CCVars.GameLobbyDuration);
        var target = (int) component.LobbyDuration.TotalSeconds;
        if (current != target)
            _cfg.SetCVar(CCVars.GameLobbyDuration, target);
    }
    // Forge-Change-end
    private void RunLevelChanged(GameRunLevelChangedEvent args)
    {
        var query = EntityQueryEnumerator<MaxTimeRestartRuleComponent, GameRuleComponent>();
        while (query.MoveNext(out var uid, out var timer, out var gameRule))
        {
            if (!ServerGameTicker.IsGameRuleActive(uid, gameRule))
                continue; // Forge-Change

            switch (args.New)
            {
                case GameRunLevel.InRound:
                    RestartTimer(timer);
                    break;
                case GameRunLevel.PreRoundLobby:
                case GameRunLevel.PostRound:
                    StopTimer(timer);
                    break;
            }
        }
    }
}
