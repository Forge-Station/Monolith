using System.Threading;
using Content.Client.Lobby;
using Content.Server._Forge.Sponsor;
using Content.Server.Database;
using Content.Server.Preferences.Managers;
using Content.Shared._Forge.Sponsor;
using Content.Shared.Preferences;
using Robust.Shared.Maths;
using Robust.Shared.Network;

namespace Content.IntegrationTests.Tests._Forge.Sponsor;

[TestFixture]
public sealed class SponsorPreferencesTest
{
    [Test]
    public async Task SavingGhostSkinPersistsAndSurvivesCharacterSelect()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true });
        var server = pair.Server;
        var client = pair.Client;
        var session = pair.Player!;
        var sponsors = server.ResolveDependency<SponsorManager>();
        var prefsMan = server.ResolveDependency<IServerPreferencesManager>();

        await server.WaitPost(() => sponsors.Sponsors[session.UserId] = SponsorLevel.Level4);

        await client.WaitPost(() =>
        {
            client.ResolveDependency<IClientNetManager>().ClientSendMessage(new MsgUpdateSponsorPreferences
            {
                OOCColor = Color.FromHex("#112233"),
                LOOCColor = Color.FromHex("#445566"),
                GhostSkin = "SponsorGhostSeraphim",
            });
        });
        await pair.RunTicksSync(15);

        await server.WaitAssertion(() =>
        {
            var prefs = prefsMan.GetPreferences(session.UserId);
            Assert.That(prefs.SponsorGhostSkin, Is.EqualTo("SponsorGhostSeraphim"));
            Assert.That(prefs.SponsorOOCColor, Is.EqualTo(Color.FromHex("#112233")));
            Assert.That(prefs.SponsorLOOCColor, Is.EqualTo(Color.FromHex("#445566")));
        });

        await client.WaitPost(() =>
        {
            var clientPrefs = client.ResolveDependency<IClientPreferencesManager>();
            clientPrefs.SelectCharacter(clientPrefs.Preferences!.SelectedCharacterIndex);
        });
        await pair.RunTicksSync(15);

        await server.WaitAssertion(() =>
        {
            var prefs = prefsMan.GetPreferences(session.UserId);
            Assert.That(prefs.SponsorGhostSkin, Is.EqualTo("SponsorGhostSeraphim"),
                "Selecting a character must keep the saved ghost skin.");
        });

        await server.WaitPost(() => sponsors.Sponsors.Remove(session.UserId));
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task DatabaseStoresSponsorGhostSkin()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true });
        var db = pair.Server.ResolveDependency<IServerDbManager>();
        var userId = pair.Player!.UserId;

        await db.SaveSponsorPreferencesAsync(userId, Color.FromHex("#abcdef"), Color.Transparent, "SponsorGhostRobast");
        var prefs = await db.GetPlayerPreferencesAsync(userId, CancellationToken.None);

        Assert.That(prefs, Is.Not.Null);
        Assert.That(prefs!.SponsorGhostSkin, Is.EqualTo("SponsorGhostRobast"));
        Assert.That(prefs.SponsorOOCColor, Is.EqualTo(Color.FromHex("#abcdef")));
        Assert.That(prefs.SponsorLOOCColor, Is.EqualTo(Color.Transparent));

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task LockedGhostSkinIsRejected()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true });
        var server = pair.Server;
        var client = pair.Client;
        var session = pair.Player!;
        var sponsors = server.ResolveDependency<SponsorManager>();
        var prefsMan = server.ResolveDependency<IServerPreferencesManager>();

        await server.WaitPost(() => sponsors.Sponsors[session.UserId] = SponsorLevel.Level1);

        await client.WaitPost(() =>
        {
            client.ResolveDependency<IClientNetManager>().ClientSendMessage(new MsgUpdateSponsorPreferences
            {
                OOCColor = Color.White,
                LOOCColor = Color.White,
                GhostSkin = "SponsorGhostSeraphim",
            });
        });
        await pair.RunTicksSync(15);

        await server.WaitAssertion(() =>
        {
            var prefs = prefsMan.GetPreferences(session.UserId);
            Assert.That(prefs.SponsorGhostSkin, Is.EqualTo(string.Empty));
        });

        await server.WaitPost(() => sponsors.Sponsors.Remove(session.UserId));
        await pair.CleanReturnAsync();
    }
}
