using System.Collections.Generic;
using System.Linq;
using Content.Client._WF.CustomMarkings;
using Content.Server.Chat.Systems;
using Content.Server.Speech;
using Content.Shared._Forge.Protogen;
using Content.Shared._WF.CustomMarkings;
using Content.Shared.Chat;
using Content.Shared.Damage.Systems;
using Content.Shared.Emp;
using Content.Shared.Humanoid;
using Content.Shared.Humanoid.Prototypes;
using Robust.Client.GameObjects;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using SixLabors.ImageSharp.PixelFormats;

namespace Content.IntegrationTests.Tests._Forge.Protogen;

/// <summary>The visor shows the mood's face on every frame, crashes under an EMP and comes back.</summary>
[TestFixture]
public sealed class ProtogenVisorTest
{
    private const string StockFace = "forge-protogen-stock-face";
    private const string StockMouth = "forge-protogen-stock-mouth";

    [Test]
    public async Task EveryFrameShowsTheMood()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true });
        var server = pair.Server;
        var client = pair.Client;
        var map = await pair.CreateTestMap();
        var bodies = new Dictionary<string, EntityUid>();

        await server.WaitPost(() =>
        {
            var protos = server.ResolveDependency<IPrototypeManager>();
            server.PlayerMan.SetAttachedEntity(pair.Player!, server.EntMan.SpawnEntity("MobHuman", map.GridCoords));
            foreach (var species in protos.EnumeratePrototypes<SpeciesPrototype>())
            {
                if (ProtogenFrames.InFamily(protos, species.ID))
                    bodies[species.ID] = Spawn(server.EntMan, species.Prototype, map.GridCoords);
            }
        });
        await pair.RunTicksSync(15);
        Assert.That(bodies, Has.Count.GreaterThan(10));

        await server.WaitAssertion(() =>
        {
            Assert.Multiple(() =>
            {
                foreach (var (species, uid) in bodies)
                {
                    var face = server.EntMan.GetComponent<ProtogenFaceComponent>(uid);
                    Assert.That(face.ActionEntity, Is.Not.Null, $"{species} has no face action");
                    Assert.That(server.System<SharedUserInterfaceSystem>().HasUi(uid, ProtogenFaceUiKey.Key), $"{species} has no face menu");
                    Select(server.EntMan, uid, ProtogenFaceState.Happy);
                    Assert.That(face.State, Is.EqualTo(ProtogenFaceState.Happy), species);
                }
            });

            // Only a frame with an LED face by default has a stock mouth; the plain Protogen does not.
            server.System<ChatSystem>().TrySendInGameICMessage(bodies["ProtoVulp"], "a line that takes a while to say out loud, so the mouth moves", InGameICChatType.Speak, false);
        });

        // Both turns of the mouth go by in this time.
        var mouthSeen = false;
        for (var i = 0; i < 20; i++)
        {
            await pair.RunTicksSync(2);
            await client.WaitPost(() => mouthSeen |= Visible(client.EntMan, pair.ToClientUid(bodies["ProtoVulp"]), StockMouth));
        }

        Assert.That(mouthSeen, "the mouth never opened");

        await client.WaitAssertion(() =>
        {
            Assert.Multiple(() =>
            {
                foreach (var (species, uid) in bodies)
                {
                    var body = pair.ToClientUid(uid);

                    // A frame spawned without a profile only wears an LED face if its species does by default.
                    var led = LedFaces(client.EntMan, body);
                    Assert.That(Visible(client.EntMan, body, StockFace), Is.EqualTo(led.Count > 0), species);
                    Assert.That(led.Any(layer => layer.Visible), Is.False, $"{species} shows two faces at once");
                }
            });
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task OwnFaceStandsInForTheMood()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true });
        var server = pair.Server;
        var client = pair.Client;
        var map = await pair.CreateTestMap();
        var hash = new string('a', CustomMarkingRules.HashLength);
        var uid = EntityUid.Invalid;

        await client.WaitPost(() =>
        {
            var art = new CustomMarkingArt();
            for (var x = 12; x < 20; x++)
            {
                art.SetPixel(0, 0, x, 7, new Rgba32(255, 0, 255, 255));
            }

            client.System<CustomMarkingSystem>().Remember(hash, art);
        });

        await server.WaitPost(() =>
        {
            server.PlayerMan.SetAttachedEntity(pair.Player!, server.EntMan.SpawnEntity("MobHuman", map.GridCoords));
            uid = Spawn(server.EntMan, "MobProtogen", map.GridCoords);
            var humanoid = server.EntMan.GetComponent<HumanoidAppearanceComponent>(uid);
            humanoid.CustomMarkings.Add(new CustomMarking(hash, CustomMarkingPlacement.FaceHappy));
            server.EntMan.Dirty(uid, humanoid);
        });
        await pair.RunTicksSync(15);

        await client.WaitAssertion(() =>
            Assert.That(Visible(client.EntMan, pair.ToClientUid(uid), CustomMarkingSystem.LayerKey(0)), Is.False, "shown outside its mood"));

        await server.WaitPost(() => Select(server.EntMan, uid, ProtogenFaceState.Happy));
        await pair.RunTicksSync(15);

        await client.WaitAssertion(() =>
        {
            var body = pair.ToClientUid(uid);
            Assert.That(Visible(client.EntMan, body, CustomMarkingSystem.LayerKey(0)), "the player's own face is not shown");
            Assert.That(Visible(client.EntMan, body, StockFace), Is.False);
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task EmpCrashesTheVisorForAWhile()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var uid = EntityUid.Invalid;
        const string line = "this is a fairly long line which will not come through whole";

        await server.WaitAssertion(() =>
        {
            uid = Spawn(server.EntMan, "MobProtogen", map.GridCoords);
            var face = server.EntMan.GetComponent<ProtogenFaceComponent>(uid);
            face.MinCrash = face.MaxCrash = TimeSpan.FromSeconds(1);
            Select(server.EntMan, uid, ProtogenFaceState.Sad);

            server.System<SharedEmpSystem>().DoEmpEffects(uid, 0, TimeSpan.FromSeconds(60));
            Assert.That(face.State, Is.EqualTo(ProtogenFaceState.Crash));
            Assert.That(Accent(server.EntMan, uid, line), Is.Not.EqualTo(line));

            // Picking a face does not bring the visor back early.
            Select(server.EntMan, uid, ProtogenFaceState.Angry);
            Assert.That(face.State, Is.EqualTo(ProtogenFaceState.Crash));

            // Neither is a mood that can't be picked taken from a client.
            Select(server.EntMan, uid, ProtogenFaceState.Off);
            Assert.That(face.Picked, Is.EqualTo(ProtogenFaceState.Angry));
        });

        await pair.RunSeconds(1.5f);

        await server.WaitAssertion(() =>
        {
            var face = server.EntMan.GetComponent<ProtogenFaceComponent>(uid);
            Assert.That(face.State, Is.EqualTo(ProtogenFaceState.Angry), "it comes back with the face picked meanwhile");
            Assert.That(Accent(server.EntMan, uid, line), Is.EqualTo(line));
        });

        await pair.CleanReturnAsync();
    }

    /// <summary>The test map has no air, and being hurt shows on the face.</summary>
    private static EntityUid Spawn(IEntityManager entities, string prototype, EntityCoordinates coordinates)
    {
        var uid = entities.SpawnEntity(prototype, coordinates);
        entities.System<SharedGodmodeSystem>().EnableGodmode(uid);
        return uid;
    }

    private static void Select(IEntityManager entities, EntityUid uid, ProtogenFaceState state)
    {
        entities.EventBus.RaiseLocalEvent(uid, new ProtogenFaceSelectMessage(state) { Actor = uid });
    }

    private static string Accent(IEntityManager entities, EntityUid uid, string message)
    {
        var ev = new AccentGetEvent(uid, message);
        entities.EventBus.RaiseLocalEvent(uid, ev);
        return ev.Message;
    }

    private static bool Visible(IEntityManager entities, EntityUid uid, string key)
    {
        var sprite = entities.GetComponent<SpriteComponent>(uid);
        return entities.System<SpriteSystem>().LayerMapTryGet((uid, sprite), key, out var index, false) && sprite[index].Visible;
    }

    private static List<ISpriteLayer> LedFaces(IEntityManager entities, EntityUid uid)
    {
        return entities.GetComponent<SpriteComponent>(uid).AllLayers
            .Where(layer => layer.ActualRsi?.Path.ToString().Contains("led_shapes_face") == true)
            .ToList();
    }
}
