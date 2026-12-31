using System.Threading;
using Content.Server.Chat.Managers;
using Content.Server.GameTicking.Rules.Components;
using Content.Shared.GameTicking;
using Content.Shared.GameTicking.Components;
using Content.Shared.GameTicking.Rules;
using Robust.Server.Player;
using Robust.Shared.Player;
using Timer = Robust.Shared.Timing.Timer;

namespace Content.Server.GameTicking.Rules;

public sealed partial class InactivityTimeRestartRuleSystem : GameRuleSystem<InactivityRuleComponent>
{
    [Dependency] private IChatManager _chatManager = default!;
    [Dependency] private IPlayerManager _playerManager = default!;

    private CancellationTokenSource? _restartTimerCancel; // Forge-Change

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<GameRunLevelChangedEvent>(RunLevelChanged);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundRestartCleanup); // Forge-Change
        _playerManager.PlayerStatusChanged += PlayerStatusChanged;
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _playerManager.PlayerStatusChanged -= PlayerStatusChanged;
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

    protected override void Ended(Entity<InactivityRuleComponent> rule, ref GameRuleEndedEvent args)
    {
        base.Ended(rule, ref args);

        StopTimer(rule, rule.Comp);
    }

    public void RestartTimer(EntityUid uid, InactivityRuleComponent? component = null)
    {
        if (!Resolve(uid, ref component))
            return;

        component.TimerCancel.Cancel();
        component.TimerCancel = new CancellationTokenSource();
        Timer.Spawn(component.InactivityMaxTime, () => TimerFired(uid, component), component.TimerCancel.Token);
    }

    public void StopTimer(EntityUid uid, InactivityRuleComponent? component = null)
    {
        if (!Resolve(uid, ref component))
            return;

        component.TimerCancel.Cancel();
    }

    private void TimerFired(EntityUid uid, InactivityRuleComponent? component = null)
    {
        if (!Resolve(uid, ref component))
            return;

        ServerGameTicker.EndRound(Loc.GetString("rule-time-has-run-out"));

        _chatManager.DispatchServerAnnouncement(Loc.GetString("rule-restarting-in-seconds", ("seconds",(int) component.RoundEndDelay.TotalSeconds)));

        // Forge-Change-Start: cancel on RoundRestartCleanup so an early manual restart does not leave an orphan timer
        _restartTimerCancel?.Cancel();
        _restartTimerCancel = new CancellationTokenSource();
        var token = _restartTimerCancel.Token;
        Timer.Spawn(component.RoundEndDelay, () =>
        {
            if (ServerGameTicker.RunLevel == GameRunLevel.PostRound)
                ServerGameTicker.RestartRound();
        }, token);
        // Forge-Change-End
    }

    private void RunLevelChanged(GameRunLevelChangedEvent args)
    {
        var query = QueryActiveRules();
        while (query.MoveNext(out var uid, out var inactivity, out _, out _))
        {
            switch (args.New)
            {
                case GameRunLevel.InRound:
                    RestartTimer(uid, inactivity);
                    break;
                case GameRunLevel.PreRoundLobby:
                case GameRunLevel.PostRound:
                    StopTimer(uid, inactivity);
                    break;
            }
        }
    }

    private void PlayerStatusChanged(object? sender, SessionStatusEventArgs e)
    {
        var query = EntityQueryEnumerator<InactivityRuleComponent, GameRuleComponent>();
        while (query.MoveNext(out var uid, out var inactivity, out var gameRule))
        {
            if (!ServerGameTicker.IsGameRuleActive((uid, gameRule)))
                return;

            if (ServerGameTicker.RunLevel != GameRunLevel.InRound)
            {
                return;
            }

            if (_playerManager.PlayerCount == 0)
            {
                RestartTimer(uid, inactivity);
            }
            else
            {
                StopTimer(uid, inactivity);
            }
        }
    }
}
