using Content.Client._WF.Voice;
using Content.Server._Forge.Voice;
using Content.Server.Chat.Systems;
using Content.Shared._Forge.CCVars;
using Content.Shared._Forge.Voice;
using Content.Shared._WF.Voice;
using Content.Shared.Chat;
using Robust.Shared.Configuration;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Forge.Voice;

/// <summary>An NPC is heard as whatever the listener has switched on, and its barks reach the client.</summary>
[TestFixture]
public sealed class SpeechOutputTest
{
    [Test]
    public async Task NpcFollowsListenerSettings()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true });
        var server = pair.Server;
        var client = pair.Client;
        var map = await pair.CreateTestMap();

        var entities = server.EntMan;
        var output = server.System<SpeechOutputSystem>();
        var session = pair.Player!;
        var npc = EntityUid.Invalid;

        await server.WaitPost(() =>
        {
            var listener = entities.SpawnEntity("MobHuman", map.GridCoords);
            npc = entities.SpawnEntity("MobHuman", map.GridCoords);
            server.PlayerMan.SetAttachedEntity(session, listener);
        });
        await pair.RunTicksSync(5);

        // TTS is off on the server by default, so an NPC barks.
        await server.WaitAssertion(() =>
        {
            Assert.That(output.Resolve(session, npc, "привет"), Is.EqualTo(SpeechOutput.Barks));
            server.System<ChatSystem>().TrySendInGameICMessage(npc, "привет", InGameICChatType.Speak, false);
        });
        await pair.RunTicksSync(5);

        await client.WaitAssertion(() =>
        {
            Assert.That(client.System<SpeechVoiceSystem>().ActiveLines, Is.GreaterThan(0));
        });

        await client.WaitPost(() => client.ResolveDependency<IConfigurationManager>()
            .SetCVar(SpeechVoiceCVars.Enabled, false));
        await pair.RunTicksSync(5);

        await server.WaitAssertion(() =>
        {
            Assert.That(output.Resolve(session, npc, "привет"), Is.EqualTo(SpeechOutput.Sound));

            var config = server.ResolveDependency<IConfigurationManager>();
            config.SetCVar(ForgeCCVars.TTSEnabled, true);
            Assert.That(output.Resolve(session, npc, "привет"), Is.EqualTo(SpeechOutput.Tts));
            config.SetCVar(ForgeCCVars.TTSEnabled, false);
        });

        await client.WaitPost(() => client.ResolveDependency<IConfigurationManager>()
            .SetCVar(SpeechVoiceCVars.Enabled, true));
        await pair.RunTicksSync(5);
        await pair.CleanReturnAsync();
    }
}
