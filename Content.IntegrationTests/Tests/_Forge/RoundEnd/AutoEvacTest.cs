using Content.Server._Forge.RoundEnd;
using Content.Server.GameTicking;
using Content.Server.GameTicking.Rules.Components;
using Content.Server.RoundEnd;
using Content.Shared.CCVar;
using Content.Shared.GameTicking;
using Content.Shared.GameTicking.Prototypes;
using Robust.Shared.Configuration;
using Robust.Shared.Timing;

namespace Content.IntegrationTests.Tests._Forge.RoundEnd;

/// <summary>autoevac off keeps both timed round ends from firing; autoevac on brings them back.</summary>
[TestFixture]
[TestOf(typeof(AutoEvacSystem))]
public sealed class AutoEvacTest
{
    [Test]
    public async Task HoldStopsTimedRoundEnd()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { InLobby = true, Dirty = true });
        var server = pair.Server;
        var ticker = server.System<ServerGameTicker>();
        var roundEnd = server.System<RoundEndSystem>();
        var autoEvac = server.System<AutoEvacSystem>();
        var timing = server.ResolveDependency<IGameTiming>();
        var cfg = server.ResolveDependency<IConfigurationManager>();

        await server.WaitAssertion(() =>
        {
            ticker.StartGameRule("MaxTimeRestart", out var rule);
            server.EntMan.GetComponent<MaxTimeRestartRuleComponent>(rule).RoundMaxTime = TimeSpan.FromSeconds(3);
            ticker.SetGamePreset((GamePresetPrototype) null);
            ticker.StartRound();
            Assert.That(ticker.RunLevel, Is.EqualTo(GameRunLevel.InRound));

            // The auto-call would come within a second as well.
            cfg.SetCVar(CCVars.EmergencyShuttleAutoCallTime, 1);
            roundEnd.AutoCallStartTime = timing.CurTime - TimeSpan.FromSeconds(59);

            Assert.That(autoEvac.SetHeld(true));
            Assert.That(autoEvac.SetHeld(true), Is.False);
        });

        await pair.RunTicksSync(timing.TickRate * 5);
        await server.WaitAssertion(() =>
        {
            Assert.That(ticker.RunLevel, Is.EqualTo(GameRunLevel.InRound), "MaxTimeRestart ended a held shift");
            Assert.That(roundEnd.IsRoundEndRequested(), Is.False, "Evacuation was auto-called in a held shift");

            Assert.That(autoEvac.SetHeld(false));
            Assert.That(timing.CurTime - roundEnd.AutoCallStartTime, Is.LessThan(TimeSpan.FromSeconds(60)),
                "The auto-call clock ran during the hold");
        });

        await pair.RunTicksSync(timing.TickRate * 2);
        await server.WaitAssertion(() =>
            Assert.That(roundEnd.IsRoundEndRequested(), "The auto-call did not come back"));

        await pair.RunTicksSync(timing.TickRate * 2);
        await server.WaitAssertion(() =>
        {
            Assert.That(ticker.RunLevel, Is.EqualTo(GameRunLevel.PostRound), "MaxTimeRestart did not come back");

            // A new round always starts with the timers on.
            autoEvac.SetHeld(true);
            ticker.RestartRound();
            Assert.That(autoEvac.Held, Is.False);
        });

        await pair.CleanReturnAsync();
    }
}
