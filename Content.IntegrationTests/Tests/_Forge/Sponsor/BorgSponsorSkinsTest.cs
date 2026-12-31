using System.Linq;
using System.Numerics;
using System.Reflection;
using Content.Client.Silicons.Borgs;
using Robust.Client.GameObjects;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;
using Robust.Shared.Maths;
using Content.Server._Forge.Sponsor;
using Content.Server.GameTicking;
using Content.Server.Station.Systems;
using Content.Shared._Forge.CCVars;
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

                Assert.That(server.CfgMan.GetCVar(ForgeCCVars.DiscordAuthEnabled), Is.False);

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
                Assert.That(ui.TryGetOpenUi<BorgSelectTypeUserInterface>(borg.Value, BorgSwitchableTypeUiKey.SelectBorgType, out var bui), Is.True);
                var menu = (BorgSelectTypeMenu) typeof(BorgSelectTypeUserInterface)
                    .GetField("_menu", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(bui)!;
                var hover = typeof(Control).GetMethod("MouseEntered", BindingFlags.Instance | BindingFlags.NonPublic)!;
                var chassis = menu.FindControl<Control>("SelectionsContainer").Children.OfType<EntityPrototypeView>().ToArray();
                var selector = menu.FindControl<SubtypeSelection>("SubtypeSelection");
                foreach (var type in new[] { "medical", "generic" })
                {
                    var dummy = client.ProtoMan.Index(new ProtoId<BorgTypePrototype>(type)).DummyPrototype;
                    var option = chassis.Single(view => client.EntMan.GetComponent<MetaDataComponent>(view.Entity!.Value.Owner).EntityPrototype!.ID == dummy.Id);
                    hover.Invoke(option, null);

                    var scroll = selector.FindControl<ScrollContainer>("SponsorScroll");
                    var grid = selector.FindControl<GridContainer>("SponsorOptionsContainer");
                    var free = selector.FindControl<GridContainer>("OptionsContainer").Children.OfType<Button>().ToArray();
                    var premium = grid.Children.OfType<Button>().ToArray();
                    var sponsorCount = type == "generic" ? 3 : 2;
                    var freeCount = type == "generic" ? 1 : 9;
                    Assert.That(free, Has.Length.EqualTo(freeCount));
                    Assert.That(premium, Has.Length.EqualTo(sponsorCount));
                    Assert.That(selector.FindControl<Control>("SponsorSection").Visible, Is.True);
                    Assert.That(premium.All(card => card.Disabled == (level < SponsorLevel.Level2)), Is.True);
                    Assert.That(premium.All(card => (card.ToolTip?.Contains("Оружейник") == true) == (level < SponsorLevel.Level2)), Is.True);
                    foreach (var card in premium)
                    {
                        Assert.That(card.Children.OfType<TextureRect>().Any(), Is.EqualTo(level < SponsorLevel.Level2));
                        var view = card.Children.OfType<EntityPrototypeView>().Single();
                        Assert.That(view.Entity, Is.Not.Null);
                        var sprite = view.Entity!.Value;
                        Assert.That(client.System<SpriteSystem>().TryGetLayer((sprite.Owner, sprite.Comp1),
                            BorgVisualLayers.Body, out var body, false), Is.True);
                        Assert.That(body!.ActualRsi?.Path.ToString(), Does.Contain("/_Forge/Mobs/Silicon/Sponsor/"));
                    }
                    // Measure the chooser at the width of the right pane in the default window.
                    var size = new Vector2(380, 96);
                    // The headless test has no actual window layout pass between these synthetic hovers.
                    grid.InvalidateMeasure();
                    grid.InvalidateArrange();
                    scroll.InvalidateMeasure();
                    scroll.InvalidateArrange();
                    scroll.Measure(size);
                    scroll.Arrange(UIBox2.FromDimensions(scroll.Position, size));
                    Assert.That(scroll.Size.X, Is.EqualTo(size.X));
                    var initiallyVisible = premium.Count(card => card.Size.X > 0 &&
                        card.GlobalPosition.X >= scroll.GlobalPosition.X &&
                        card.GlobalPosition.X + card.Size.X <= scroll.GlobalPosition.X + scroll.Size.X + 1);
                    TestContext.Out.WriteLine($"Borg cards {type}, tier {level}: {freeCount} free, {initiallyVisible} premium in initial viewport.");
                    Assert.That(initiallyVisible, Is.EqualTo(sponsorCount),
                        $"Viewport {scroll.Size}, cards: {string.Join(", ", premium.Select(card => (card.Position, card.Size)))}");
                }
                ui.ClientSendUiMessage(borg.Value, BorgSwitchableTypeUiKey.SelectBorgType, new BorgSelectTypeMessage("generic", subtype));
            });
            await pair.RunTicksSync(pair.SecondsToTicks(1f));
            await server.WaitAssertion(() =>
            {
                var borg = session.AttachedEntity!.Value;
                Assert.That(server.EntMan.GetComponent<BorgSwitchableSubtypeComponent>(borg).BorgSubtype?.Id, Is.EqualTo(subtype));
            });
            if (level >= SponsorLevel.Level2)
            {
                await pair.Client.WaitAssertion(() =>
                {
                    var client = pair.Client;
                    var borg = client.ResolveDependency<Robust.Client.Player.IPlayerManager>().LocalEntity!.Value;
                    Assert.That(client.EntMan.GetComponent<BorgSwitchableSubtypeComponent>(borg).BorgSubtype?.Id, Is.EqualTo(subtype));
                    Assert.That(client.System<SpriteSystem>().TryGetLayer(borg, BorgVisualLayers.Body, out var body, false), Is.True);
                    Assert.That(body!.ActualRsi?.Path.ToString(), Does.Contain("/_Forge/Mobs/Silicon/Sponsor/"));
                });
            }
        }
        finally
        {
            await server.WaitPost(() =>
            {
                sponsors.Sponsors.Remove(session.UserId);
                server.System<ServerGameTicker>().RestartRound();
            });
        }
        await pair.RunTicksSync(15);
        await pair.CleanReturnAsync();
    }
}
