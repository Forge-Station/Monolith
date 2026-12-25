using Content.IntegrationTests.Pair;
using Content.Server._Forge.LivingNpc;
using Content.Server.Atmos.Components;
using Content.Server.Body.Components;
using Content.Server.Temperature.Components;
using Content.Server.NPC.HTN;
using Content.Shared._Forge.CCVars;
using Content.Shared._Forge.LivingNpc;
using Content.Shared._Forge.LivingNpc.Components;
using Content.Shared._Forge.LivingNpc.Prototypes;
using Content.Shared.Cuffs.Components;
using Content.Shared.Damage;
using Content.Shared.Damage.Prototypes;
using Content.Shared.FixedPoint;
using Content.Shared.Movement.Components;
using Content.Shared.Nutrition.EntitySystems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;
using Robust.Shared.Prototypes;
using Robust.UnitTesting;

namespace Content.IntegrationTests.Tests._Forge.LivingNpc;

[TestFixture]
public sealed partial class LivingNpcTests
{
    private static readonly string[] LivingNpcPrototypes =
    {
        "MobLivingNpcCivilian",
        "MobLivingNpcBartender",
        "MobLivingNpcJanitor",
        "MobLivingNpcDockworker",
        "MobLivingNpcMerchant",
        "MobLivingNpcSecurity",
        "MobLivingNpcScientist",
        "MobLivingNpcMedic",
        "MobLivingNpcClown",
    };

    [Test]
    public async Task PrototypesLoadAndSpawnWithoutHtn()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var proto = server.ResolveDependency<IPrototypeManager>();
        var entities = server.ResolveDependency<IEntityManager>();
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            Assert.That(proto.HasIndex<LivingNpcPersonalityPrototype>("LivingNpcPersonalityCivilian"), Is.True);
            Assert.That(proto.HasIndex<LivingNpcDialoguePrototype>("LivingNpcDialogueCivilian"), Is.True);

            foreach (var id in LivingNpcPrototypes)
            {
                Assert.That(proto.HasIndex<EntityPrototype>(id), Is.True, $"Missing {id}");
                var uid = entities.SpawnEntity(id, map.GridCoords);
                Assert.Multiple(() =>
                {
                    Assert.That(entities.HasComponent<LivingNpcComponent>(uid), Is.True, $"{id} missing LivingNpc");
                    Assert.That(entities.HasComponent<LivingNpcMemoryComponent>(uid), Is.True, $"{id} missing memory");
                    Assert.That(entities.HasComponent<ActiveLivingNpcComponent>(uid), Is.True, $"{id} should wake on spawn");
                    Assert.That(entities.HasComponent<HTNComponent>(uid), Is.False, $"{id} must not use HTN");
                    var npc = entities.GetComponent<LivingNpcComponent>(uid);
                    Assert.That(npc.HomeSet, Is.True, $"{id} should record a home");
                    Assert.That(npc.Personality.Extraversion, Is.InRange(0f, 1f));
                });
                entities.DeleteEntity(uid);
            }
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task DamageCreatesMemoryAndInterruptsIntent()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.ResolveDependency<IEntityManager>();
        var proto = server.ResolveDependency<IPrototypeManager>();
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var npcUid = entities.SpawnEntity("MobLivingNpcCivilian", map.GridCoords);
            var attacker = entities.SpawnEntity("MobLivingNpcCivilian", map.GridCoords);
            var blunt = proto.Index<DamageTypePrototype>("Blunt");
            var damage = entities.System<DamageableSystem>();

            damage.TryChangeDamage(npcUid, new DamageSpecifier(blunt, FixedPoint2.New(12)), origin: attacker);

            var living = entities.GetComponent<LivingNpcComponent>(npcUid);
            var memory = entities.GetComponent<LivingNpcMemoryComponent>(npcUid);

            Assert.Multiple(() =>
            {
                Assert.That(memory.Entries.ContainsKey(attacker), Is.True);
                Assert.That(memory.Entries[attacker].HurtMe, Is.True);
                Assert.That(memory.Entries[attacker].Reputation, Is.LessThan(0f));
                Assert.That(living.Mood.Fear, Is.GreaterThan(0f));
                Assert.That(living.CurrentIntent, Is.EqualTo(LivingNpcIntent.Flee));
            });

            entities.DeleteEntity(npcUid);
            entities.DeleteEntity(attacker);
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task SocialClassifiesSpeech()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.ResolveDependency<IEntityManager>();
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var uid = entities.SpawnEntity("MobLivingNpcBartender", map.GridCoords);
            var npc = entities.GetComponent<LivingNpcComponent>(uid);
            var social = entities.System<LivingNpcSocialSystem>();

            Assert.Multiple(() =>
            {
                Assert.That(social.Classify((uid, npc), "Привет"), Is.EqualTo(LivingNpcSpeechKind.Greeting));
                Assert.That(social.Classify((uid, npc), "How are you"), Is.EqualTo(LivingNpcSpeechKind.HowAreYou));
                Assert.That(social.Classify((uid, npc), "спасибо"), Is.EqualTo(LivingNpcSpeechKind.Thanks));
                Assert.That(social.Classify((uid, npc), "help me"), Is.EqualTo(LivingNpcSpeechKind.Help));
                Assert.That(social.Classify((uid, npc), "Привет, идиот"), Is.EqualTo(LivingNpcSpeechKind.Insult));
                Assert.That(social.Classify((uid, npc), "Пока!"), Is.EqualTo(LivingNpcSpeechKind.Farewell));
                Assert.That(social.Classify((uid, npc), "Показалось, там кто-то есть"), Is.EqualTo(LivingNpcSpeechKind.Other));
                Assert.That(social.Classify((uid, npc), "This is it"), Is.EqualTo(LivingNpcSpeechKind.Other));
                Assert.That(social.PickLine(npc, LivingNpcSpeechKind.Greeting, "Alex"), Is.Not.Null.And.Not.Empty);
            });

            entities.DeleteEntity(uid);
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task WalksToWorkSpot()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var map = await CreateFloor(pair);

        EntityUid npc = default;
        EntityUid spot = default;
        await server.WaitPost(() =>
        {
            npc = SpawnAwake(server, "MobLivingNpcDockworker", map, 0.5f);
            spot = entities.SpawnEntity("LivingNpcSpotWork", At(map, 7.5f));
        });

        await RunUntil(pair, () => entities.System<LivingNpcMovementSystem>().InRange(npc, spot, 1.5f), 20,
            "The NPC never reached its work spot");
        await Finish(pair, map);
    }

    [Test]
    public async Task HungryNpcEats()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var map = await CreateFloor(pair);

        EntityUid npc = default;
        await server.WaitPost(() =>
        {
            npc = SpawnAwake(server, "MobLivingNpcCivilian", map, 0.5f);
            entities.SpawnEntity("FoodBanana", At(map, 4.5f));
            entities.System<SatiationSystem>().SetHunger(npc, 20);
        });

        await RunUntil(pair, () => entities.System<SatiationSystem>().GetHunger(npc) > 20, 40,
            "The hungry NPC never ate the food in front of it");
        await Finish(pair, map);
    }

    [Test]
    public async Task MedicTreatsWounded()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var map = await CreateFloor(pair);

        EntityUid medic = default;
        EntityUid patient = default;
        FixedPoint2 before = default;
        await server.WaitPost(() =>
        {
            medic = SpawnAwake(server, "MobLivingNpcMedic", map, 0.5f);
            patient = SpawnAwake(server, "MobLivingNpcCivilian", map, 3.5f);
            var blunt = server.ProtoMan.Index<DamageTypePrototype>("Blunt");
            entities.System<DamageableSystem>().TryChangeDamage(patient, new DamageSpecifier(blunt, FixedPoint2.New(30)));
            before = entities.GetComponent<DamageableComponent>(patient).TotalDamage;
            Assert.That(before, Is.GreaterThanOrEqualTo(FixedPoint2.New(10)));
        });

        // More than a person mends by themselves in that time.
        await RunUntil(pair, () => entities.GetComponent<DamageableComponent>(patient).TotalDamage < before - 8, 40,
            "The medic never treated the wounded");
        await server.WaitAssertion(() =>
            Assert.That(entities.GetComponent<LivingNpcMemoryComponent>(patient).Entries[medic].HelpedMe, Is.True));
        await Finish(pair, map);
    }

    [Test]
    public async Task SecurityArrestsAttackerAndCivilianRuns()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var map = await CreateFloor(pair);

        EntityUid security = default;
        EntityUid civilian = default;
        EntityUid attacker = default;
        await server.WaitPost(() =>
        {
            attacker = SpawnAwake(server, "MobLivingNpcCivilian", map, 5.5f);
            civilian = SpawnAwake(server, "MobLivingNpcCivilian", map, 6.5f);
            security = SpawnAwake(server, "MobLivingNpcSecurity", map, 4.5f);
            var blunt = new DamageSpecifier(server.ProtoMan.Index<DamageTypePrototype>("Blunt"), FixedPoint2.New(5));
            var damageable = entities.System<DamageableSystem>();
            damageable.TryChangeDamage(civilian, blunt, origin: attacker);
            damageable.TryChangeDamage(security, blunt, origin: attacker);
        });

        var movement = entities.System<LivingNpcMovementSystem>();
        var ran = false;
        var fought = false;
        await RunUntil(pair, () =>
        {
            ran |= movement.Distance(civilian, attacker) > 2.5f;
            fought |= entities.GetComponent<CuffableComponent>(attacker).CuffedHandCount > 0;
            return ran && fought;
        }, 40, "The civilian did not run or the officer did not arrest the attacker");
        await Finish(pair, map);
    }

    [Test]
    public async Task InsultsAreNoThreat()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var map = await CreateFloor(pair);

        await server.WaitAssertion(() =>
        {
            var npc = SpawnAwake(server, "MobLivingNpcSecurity", map, 0.5f);
            var rude = SpawnAwake(server, "MobLivingNpcCivilian", map, 1.5f);
            var living = entities.GetComponent<LivingNpcComponent>(npc);
            var memory = entities.GetComponent<LivingNpcMemoryComponent>(npc);
            for (var i = 0; i < 5; i++)
            {
                entities.System<LivingNpcSocialSystem>().QueueReply((npc, living), memory, rude, LivingNpcSpeechKind.Insult, "Rude");
            }

            Assert.Multiple(() =>
            {
                Assert.That(memory.Entries[rude].Reputation, Is.LessThan(-0.5f));
                Assert.That(entities.System<LivingNpcMemorySystem>().HasGrudge(memory, rude), Is.False);
            });
        });
        await Finish(pair, map);
    }

    /// <summary>A strip of floor to walk on; the usual test map is a single tile.</summary>
    private static async Task<TestMapData> CreateFloor(TestPair pair, int length = 12, int half = 3)
    {
        var map = await pair.CreateTestMap();
        await pair.Server.WaitPost(() =>
        {
            // The test client has no body, so to the brains there is never a player nearby.
            pair.Server.CfgMan.SetCVar(ForgeCCVars.LivingNpcPauseDistance, 0f);
            var maps = pair.Server.EntMan.System<SharedMapSystem>();
            for (var x = -4; x <= length; x++)
            {
                for (var y = -half; y <= half; y++)
                {
                    maps.SetTile(map.Grid.Owner, map.Grid.Comp, new Vector2i(x, y), map.Tile.Tile);
                }
            }
        });
        await pair.RunTicksSync(10);
        return map;
    }

    private static EntityCoordinates At(TestMapData map, float x)
    {
        return new EntityCoordinates(map.Grid.Owner, x, 0.5f);
    }

    /// <summary>The strip has no air, which is not what these tests are about.</summary>
    private static EntityUid SpawnAwake(RobustIntegrationTest.ServerIntegrationInstance server, string id, TestMapData map, float x)
    {
        var uid = server.EntMan.SpawnEntity(id, At(map, x));
        server.EntMan.RemoveComponent<RespiratorComponent>(uid);
        server.EntMan.RemoveComponent<BarotraumaComponent>(uid);
        server.EntMan.RemoveComponent<TemperatureComponent>(uid);
        server.EntMan.EnsureComponent<MovementIgnoreGravityComponent>(uid);
        return uid;
    }

    private static Task RunUntil(TestPair pair, Func<bool> done, int seconds, string message)
    {
        return RunUntil(pair, done, seconds, () => message);
    }

    private static async Task RunUntil(TestPair pair, Func<bool> done, int seconds, Func<string> message, int pollTicks = 15)
    {
        var reached = false;
        for (var i = 0; i < seconds * 30 / pollTicks && !reached; i++)
        {
            await pair.RunTicksSync(pollTicks);
            await pair.Server.WaitPost(() => reached = done());
        }

        var report = string.Empty;
        if (!reached)
            await pair.Server.WaitPost(() => report = message());
        Assert.That(reached, Is.True, report);
    }

    private static async Task Finish(TestPair pair, TestMapData map)
    {
        await pair.Server.WaitPost(() =>
        {
            pair.Server.CfgMan.SetCVar(ForgeCCVars.LivingNpcPauseDistance, ForgeCCVars.LivingNpcPauseDistance.DefaultValue);
            pair.Server.EntMan.DeleteEntity(map.MapUid);
        });
        await pair.CleanReturnAsync();
    }
}
