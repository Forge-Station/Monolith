using System.Linq;
using Content.Server._Forge.Sponsor;
using Content.Server.GameTicking;
using Content.Server.Station.Systems;
using Content.Shared._Forge.Sponsor;
using Content.Shared.GameTicking;
using Content.Shared.Silicons.Borgs;
using Content.Shared.Silicons.Borgs.Components;
using Content.Shared.Station.Components;
using Robust.Shared.Console;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Forge.Sponsor;

[TestFixture]
public sealed class BorgSponsorSkinsTest
{
    [TestCase(SponsorLevel.None)]
    [TestCase(SponsorLevel.Level1)]
    [TestCase(SponsorLevel.Level2)]
    [TestCase(SponsorLevel.Level3)]
    public async Task JoiningAsBorgDoesNotDependOnSponsorLevel(SponsorLevel level)
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { InLobby = true });
        var server = pair.Server;
        var session = pair.Player!;
        var sponsors = server.ResolveDependency<SponsorManager>();

        var subtype = string.Empty;
        NetEntity stationNet = default;
        try
        {
            await server.WaitAssertion(() =>
            {
                var ticker = server.System<ServerGameTicker>();
                ticker.StartRound(force: true);
                Assert.That(ticker.RunLevel, Is.EqualTo(GameRunLevel.InRound));

                // The Empty test map does not normally offer the Borg job.
                var station = server.EntMan.EntityQuery<StationJobsComponent, StationSpawningComponent>()
                    .Single().Item1.Owner;
                Assert.That(server.System<ServerStationJobsSystem>().TrySetJobSlot(station, "Borg", 1, createSlot: true), Is.True);
                if (level != SponsorLevel.None)
                    sponsors.Sponsors[session.UserId] = level;

                stationNet = server.EntMan.GetNetEntity(station);
            });
            await pair.Client.WaitPost(() => pair.Client.ResolveDependency<IConsoleHost>()
                .ExecuteCommand($"joingame Borg {stationNet}"));
            await pair.RunTicksSync(pair.SecondsToTicks(1f));
            await server.WaitAssertion(() =>
            {
                var ticker = server.System<ServerGameTicker>();
                Assert.That(ticker.UserHasJoinedGame(session), Is.True, "The player must leave the lobby before choosing a skin.");
                Assert.That(session.AttachedEntity, Is.Not.Null);
                var borg = session.AttachedEntity!.Value;
                Assert.That(server.EntMan.HasComponent<BorgChassisComponent>(borg), Is.True);
                var ui = server.System<SharedUserInterfaceSystem>();
                Assert.That(ui.TryGetUiState<BorgSelectTypeState>(borg, BorgSwitchableTypeUiKey.SelectBorgType, out var state), Is.True);
                Assert.That(state!.SponsorLevel, Is.EqualTo(level));
                var skins = server.ProtoMan.EnumeratePrototypes<BorgSubtypePrototype>()
                    .Where(skin => skin.ParentBorgType.Id == "generic" && skin.IsAvailableTo(state.SponsorLevel))
                    .ToArray();
                Assert.That(skins.Any(skin => skin.RequiredSponsorLevel == SponsorLevel.None), Is.True);
                Assert.That(skins.Count(skin => skin.RequiredSponsorLevel == SponsorLevel.Level2),
                    Is.EqualTo(level >= SponsorLevel.Level2 ? 3 : 0));
                subtype = skins.First(skin => skin.RequiredSponsorLevel ==
                    (level >= SponsorLevel.Level2 ? SponsorLevel.Level2 : SponsorLevel.None)).ID;
            });

            await pair.RunTicksSync(pair.SecondsToTicks(1f));
            await pair.Client.WaitAssertion(() =>
            {
                var client = pair.Client;
                var borg = client.ResolveDependency<Robust.Client.Player.IPlayerManager>().LocalEntity;
                Assert.That(borg, Is.Not.Null);
                var ui = client.System<SharedUserInterfaceSystem>();
                Assert.That(ui.TryGetUiState<BorgSelectTypeState>(borg!.Value, BorgSwitchableTypeUiKey.SelectBorgType, out var state), Is.True);
                Assert.That(state!.SponsorLevel, Is.EqualTo(level));
                ui.ClientSendUiMessage(borg.Value, BorgSwitchableTypeUiKey.SelectBorgType, new BorgSelectTypeMessage("generic", subtype));
            });
            await pair.RunTicksSync(pair.SecondsToTicks(1f));
            await server.WaitAssertion(() =>
            {
                var borg = session.AttachedEntity!.Value;
                Assert.That(server.EntMan.GetComponent<BorgSwitchableSubtypeComponent>(borg).BorgSubtype?.Id, Is.EqualTo(subtype));
            });
        }
        finally
        {
            await server.WaitPost(() => sponsors.Sponsors.Remove(session.UserId));
        }
    }
}
