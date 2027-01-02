#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Content.IntegrationTests.Pair;
using Content.Server._WG.RoundSetup;
using Content.Server.GameTicking;
using Content.Shared._WG.RoundSetup;
using Content.IntegrationTests.Tests._WG.Planets;
using Content.Shared._WG.ShipAccess;
using Content.Shared.CCVar;
using Content.Shared.GameTicking;
using Robust.Shared.GameObjects;
using Robust.Shared.Player;

namespace Content.IntegrationTests.Tests._Forge.RoundSetup;

/// <summary>
/// A crew that readied up for the impossible scenario starts the round together, and a member who did not ready up
/// can still join it afterwards.
/// </summary>
[TestFixture]
[TestOf(typeof(WGRoundSetupSystem))]
public sealed class DoomedCrewRoundStartTest
{
    [Test]
    public async Task WholeCrewSpawnsAtRoundStart()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { InLobby = true, Dirty = true });
        var server = pair.Server;
        var ticker = server.System<ServerGameTicker>();
        await server.WaitPost(() => server.CfgMan.SetCVar(CCVars.GameRoleTimers, false));

        var host = pair.Player!;
        var guests = await server.AddDummySessions(3);
        await pair.RunTicksSync(10);

        await Request(pair, host, new WGRoundSetupRequest(WGRoundSetupAction.Create) { Scenario = WGRoundScenario.Doomed });
        var id = 0;
        await server.WaitAssertion(() =>
        {
            Assert.That(ticker.RunLevel, Is.EqualTo(GameRunLevel.PreRoundLobby));
            id = LobbyIds(server.System<WGRoundSetupSystem>()).Single();
        });

        await Request(pair, host, new WGRoundSetupRequest(WGRoundSetupAction.UpsertRole)
        {
            LobbyId = id, Job = "StationEngineer", RoleName = "Engineer", Capacity = 3,
        });
        await Request(pair, host, new WGRoundSetupRequest(WGRoundSetupAction.Configure)
        {
            LobbyId = id, Access = WGLobbyAccess.Public, AllowLateJoin = true,
        });
        await Request(pair, host, new WGRoundSetupRequest(WGRoundSetupAction.SelectJob) { LobbyId = id, Job = "Contractor" });
        foreach (var guest in guests)
        {
            await Request(pair, guest, new WGRoundSetupRequest(WGRoundSetupAction.Join) { LobbyId = id });
        }

        // The last guest stays unready.
        var ready = guests.Take(2).Append(host).ToArray();
        foreach (var player in ready)
        {
            await Request(pair, player, new WGRoundSetupRequest(WGRoundSetupAction.ConfirmJoin) { LobbyId = id });
        }

        await server.WaitAssertion(() =>
        {
            foreach (var player in ready)
            {
                Assert.That(ticker.PlayerGameStatuses[player.UserId], Is.EqualTo(PlayerGameStatus.ReadyToPlay), player.Name);
            }

            ticker.StartRound(force: true);
            Assert.That(ticker.RunLevel, Is.EqualTo(GameRunLevel.InRound));
        });
        await pair.RunTicksSync(5);

        await server.WaitAssertion(() => Assert.Multiple(() =>
        {
            foreach (var player in ready)
            {
                AssertAboard(server.EntMan, player);
            }

            Assert.That(guests[2].AttachedEntity, Is.Null);
        }));

        await Request(pair, guests[2], new WGRoundSetupRequest(WGRoundSetupAction.ConfirmJoin) { LobbyId = id });
        await server.WaitAssertion(() => AssertAboard(server.EntMan, guests[2]));

        await pair.CleanReturnAsync();
    }

    /// <summary>Whoever starts in the crash owns the ship they crash in.</summary>
    [Test]
    public async Task CrashSurvivorOwnsTheirShip()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true });
        var server = pair.Server;
        await PlanetFixture.EnableFeature(pair);
        await PlanetFixture.BuildOwnedStack(pair);
        const int lobby = 19002;

        await server.WaitAssertion(() =>
        {
            var crash = server.System<WGCrashScenarioSystem>();
            Assert.That(crash.TryPrepare(lobby, out _, out var reason), Is.True, reason);
            Assert.That(crash.TryGetSpawn(lobby, out var spot), Is.True);
            var access = server.EntMan.GetComponent<WGShipAccessComponent>(spot.EntityId);
            Assert.That(access.OwnerUsers, Is.Empty);

            var body = server.EntMan.SpawnEntity("MobHuman", spot);
            server.PlayerMan.SetAttachedEntity(pair.Player!, body);
            crash.NotifyArrival(lobby, pair.Player!);
            Assert.That(access.OwnerUsers, Does.Contain(pair.Player!.UserId));
        });

        await pair.CleanReturnAsync();
    }

    private static void AssertAboard(IEntityManager entMan, ICommonSession player)
    {
        Assert.That(player.AttachedEntity, Is.Not.Null, $"{player.Name} was left in the lobby.");
        if (player.AttachedEntity is not { } body)
            return;

        var grid = entMan.GetComponent<TransformComponent>(body).GridUid;
        Assert.That(entMan.HasComponent<WGDoomedScenarioComponent>(grid), Is.True, $"{player.Name} is not aboard the crew's ship.");
    }

    private static IEnumerable<int> LobbyIds(WGRoundSetupSystem system)
    {
        var lobbies = typeof(WGRoundSetupSystem).GetField("_lobbies", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(system)!;
        return (IEnumerable<int>) lobbies.GetType().GetProperty("Keys")!.GetValue(lobbies)!;
    }

    /// <summary>
    /// Dummy sessions have no client, so requests go straight to the server's handler.
    /// </summary>
    private static async Task Request(TestPair pair, ICommonSession player, WGRoundSetupRequest request)
    {
        var handler = typeof(WGRoundSetupSystem).GetMethod("OnRequest", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await pair.Server.WaitPost(() => handler.Invoke(pair.Server.System<WGRoundSetupSystem>(),
            [request, new EntitySessionEventArgs(player)]));
        // Past the per-player rate limit.
        await pair.RunTicksSync(pair.SecondsToTicks(0.5f));
    }
}
