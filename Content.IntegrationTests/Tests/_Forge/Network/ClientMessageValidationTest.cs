using System.Linq;
using Content.Client._Mono.Radar;
using Content.Server._Mono.Radar;
using Content.Shared._Shitmed.Targeting;
using Content.Shared._Shitmed.Targeting.Events;
using Content.Shared._White.Standing;
using Content.Shared.CCVar;
using Content.Shared.Shuttles.BUIStates;
using Robust.Server.Player;
using Robust.Shared.Configuration;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Forge.Network;

/// <summary>
/// The server must not trust entity ids sent by clients.
/// </summary>
[TestFixture]
public sealed class ClientMessageValidationTest
{
    private static readonly PoolSettings Settings = new() { Connected = true, Dirty = true };

    [Test]
    public async Task PlayerOnlyChangesOwnBody()
    {
        await using var pair = await PoolManager.GetServerClient(Settings);
        var server = pair.Server;
        var client = pair.Client;
        var map = await pair.CreateTestMap();
        var session = server.ResolveDependency<IPlayerManager>().Sessions.Single();
        EntityUid own = default, other = default;

        await server.WaitPost(() =>
        {
            own = server.EntMan.SpawnEntity("MobHuman", map.GridCoords);
            other = server.EntMan.SpawnEntity("MobHuman", map.GridCoords);
            server.PlayerMan.SetAttachedEntity(session, own);
            foreach (var uid in new[] { own, other })
            {
                server.EntMan.EnsureComponent<TargetingComponent>(uid).Target = TargetBodyPart.Torso;
                server.EntMan.EnsureComponent<LayingDownComponent>(uid).AutoGetUp = true;
            }
        });
        await client.WaitPost(() => client.ResolveDependency<IConfigurationManager>().SetCVar(CCVars.AutoGetUp, false));
        await pair.RunTicksSync(10);

        await client.WaitPost(() =>
        {
            foreach (var uid in new[] { own, other })
            {
                var net = server.EntMan.GetNetEntity(uid);
                client.EntMan.EntityNetManager.SendSystemNetworkMessage(new TargetChangeEvent(net, TargetBodyPart.Head));
                client.EntMan.EntityNetManager.SendSystemNetworkMessage(new CheckAutoGetUpEvent(net));
            }
        });
        await pair.RunTicksSync(10);

        await server.WaitAssertion(() =>
        {
            Assert.Multiple(() =>
            {
                Assert.That(server.EntMan.GetComponent<TargetingComponent>(own).Target, Is.EqualTo(TargetBodyPart.Head));
                Assert.That(server.EntMan.GetComponent<TargetingComponent>(other).Target, Is.EqualTo(TargetBodyPart.Torso));
                Assert.That(server.EntMan.GetComponent<LayingDownComponent>(own).AutoGetUp, Is.False);
                Assert.That(server.EntMan.GetComponent<LayingDownComponent>(other).AutoGetUp, Is.True);
            });
        });
        await pair.CleanReturnAsync();
    }

    [TestCase("MobObserver")]
    [TestCase("AdminObserver")]
    [TestCase("SponsorGhostSeraphim")]
    public async Task GhostRadarNeedsOpenWindow(string ghostId)
    {
        await using var pair = await PoolManager.GetServerClient(Settings);
        var server = pair.Server;
        var client = pair.Client;
        var map = await pair.CreateTestMap();
        var session = server.ResolveDependency<IPlayerManager>().Sessions.Single();
        var ui = server.System<SharedUserInterfaceSystem>();
        EntityUid ghost = default, otherRadar = default;

        await server.WaitPost(() =>
        {
            ghost = server.EntMan.SpawnEntity(ghostId, map.GridCoords);
            otherRadar = server.EntMan.SpawnEntity("AdminObserver", map.GridCoords);
            server.PlayerMan.SetAttachedEntity(session, ghost);
            var target = server.EntMan.SpawnEntity("MobHuman", map.GridCoords);
            server.EntMan.EnsureComponent<RadarBlipComponent>(target);
        });
        await pair.RunTicksSync(10);

        Assert.That(await RequestBlips(ghost), Is.Zero, "Closed radar must not answer.");

        await server.WaitAssertion(() =>
            Assert.That(ui.TryOpenUi(ghost, RadarConsoleUiKey.Key, ghost), Is.True));
        await pair.RunTicksSync(10);

        // The open window asks for its own blips on a timer, which would hide what each request below answers.
        // Taking it off the screen stops that; the server still counts the radar as open.
        await client.WaitPost(() =>
            client.ResolveDependency<Robust.Client.UserInterface.IUserInterfaceManager>().WindowRoot.RemoveAllChildren());

        Assert.That(await RequestBlips(otherRadar), Is.Zero, "Someone else's radar must not answer.");
        Assert.That(await RequestBlips(ghost), Is.GreaterThan(0), "The ghost's own open radar must work.");
        await pair.CleanReturnAsync();

        async Task<int> RequestBlips(EntityUid radar)
        {
            var count = 0;
            // Longer than the request throttles on both sides, and than the time after which old blips are dropped.
            await pair.RunSeconds(4);
            await client.WaitPost(() =>
                client.EntMan.EntityNetManager.SendSystemNetworkMessage(
                    new Content.Shared._Mono.Radar.RequestBlipsEvent(server.EntMan.GetNetEntity(radar))));
            await pair.RunTicksSync(10);
            await client.WaitPost(() => count = client.System<RadarBlipsSystem>().GetCurrentBlips().Count);
            return count;
        }
    }
}
