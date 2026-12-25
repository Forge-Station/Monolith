using Content.IntegrationTests.Pair;
using Content.Server._Forge.LivingNpc;
using Content.Server._Forge.LivingNpc.Components;
using Content.Server._NF.SectorServices;
using Content.Server.CriminalRecords.Systems;
using Content.Server.NPC.Components;
using Content.Server.Power.EntitySystems;
using Content.Server.StationRecords;
using Content.Server.StationRecords.Systems;
using Content.Shared._Forge.LivingNpc;
using Content.Shared._Forge.LivingNpc.Components;
using Content.Shared.CriminalRecords;
using Content.Shared.Cuffs.Components;
using Content.Shared.Damage;
using Content.Shared.Damage.Prototypes;
using Content.Shared.DeviceLinking.Components;
using Content.Shared.DeviceLinking.Systems;
using Content.Shared.FixedPoint;
using Content.Shared.Security;
using Content.Shared.StationRecords;
using Content.Shared.Hands.EntitySystems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;
using Robust.UnitTesting;

namespace Content.IntegrationTests.Tests._Forge.LivingNpc;

public sealed partial class LivingNpcTests
{
    private const string Crime = "stole the captain's hat";

    /// <summary>The whole way of someone who does as told: order, cuffs, a locked cell, the timer, and out again.</summary>
    [Test]
    public async Task WantedIsJailedAndReleased()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var map = await CreateFloor(pair);

        EntityUid officer = default;
        EntityUid suspect = default;
        EntityUid timer = default;
        EntityUid door = default;
        StationRecordKey key = default;
        await server.WaitPost(() =>
        {
            (timer, door) = BuildCell(server, map);
            officer = SpawnAwake(server, "MobLivingNpcSecurity", map, 0.5f);
            suspect = SpawnAwake(server, "MobHuman", map, 3.5f);
            key = MakeWanted(server, suspect);
        });

        // Two steps for the door to be tried from both sides.
        await RunUntil(pair, () => entities.HasComponent<LivingNpcPrisonerComponent>(suspect), 60,
            () => $"The wanted person was never jailed: {Dump(server, officer, suspect)}");

        await server.WaitAssertion(() =>
        {
            var security = entities.GetComponent<LivingNpcSecurityComponent>(officer);
            Assert.Multiple(() =>
            {
                Assert.That(security.Fled, Is.False, "Someone who stood still was treated as a runner");
                Assert.That(entities.GetComponent<LivingNpcPrisonerComponent>(suspect).Reason, Is.EqualTo(Crime));
                Assert.That(entities.System<SignalTimerSystem>().IsRunning(timer), Is.True);
                Assert.That(entities.GetComponent<SignalTimerComponent>(timer).Delay, Is.EqualTo(security.Sentence));
                Assert.That(Record(server, key).Status, Is.EqualTo(SecurityStatus.Detained));
                Assert.That(Record(server, key).History, Is.Not.Empty);
            });

            // What for and for how long is said aloud, and repeated to whoever asks.
            var npc = entities.GetComponent<LivingNpcComponent>(officer);
            var social = entities.System<LivingNpcSocialSystem>();
            foreach (var kind in new[] { LivingNpcSpeechKind.ArrestOrder, LivingNpcSpeechKind.ArrestSentence, LivingNpcSpeechKind.ArrestReason, LivingNpcSpeechKind.ArrestNoCell })
            {
                Assert.That(social.PickLine(npc, kind, ("name", "Urist"), ("reason", Crime), ("minutes", 5)), Does.Contain(Crime), $"{kind}");
            }

            Assert.That(LivingNpcSocialSystem.AsksWhatFor("За что?!"), Is.True);
            Assert.That(entities.System<LivingNpcArrestSystem>().TryExplain(officer, npc, suspect), Is.True);
        });

        // The officer takes the cuffs back and walks out through the locked door on their own.
        await RunUntil(pair, () => entities.GetComponent<CuffableComponent>(suspect).CuffedHandCount == 0, 30,
            () => $"The officer never finished the arrest: {Dump(server, officer, suspect)}");
        await RunUntil(pair, () => X(server, officer) < 7f, 20,
            () => $"The officer stayed in the cell: {Dump(server, officer, suspect)}");
        await server.WaitAssertion(() =>
        {
            Assert.That(entities.HasComponent<LivingNpcPrisonerComponent>(suspect), Is.True);
            entities.System<SignalTimerSystem>().Trigger((timer, entities.GetComponent<SignalTimerComponent>(timer)));
        });

        await RunUntil(pair, () => !entities.HasComponent<LivingNpcPrisonerComponent>(suspect), 5,
            () => "The prisoner was not released when the timer ended");
        await server.WaitAssertion(() => Assert.That(Record(server, key).Status, Is.EqualTo(SecurityStatus.Discharged)));
        await FinishArrest(pair, map, key);
    }

    [Test]
    public async Task RunnerIsStunnedNotShot()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var map = await CreateFloor(pair);

        EntityUid officer = default;
        EntityUid suspect = default;
        StationRecordKey key = default;
        await server.WaitPost(() =>
        {
            officer = SpawnAwake(server, "MobLivingNpcSecurity", map, -2.5f);
            suspect = SpawnAwake(server, "MobHuman", map, 0.5f);
            key = MakeWanted(server, suspect);
        });

        await RunUntil(pair, () => entities.GetComponent<LivingNpcSecurityComponent>(officer).Suspect == suspect, 10,
            () => "The officer did not notice the wanted person");
        await pair.RunSeconds(0.5f);
        await server.WaitAssertion(() =>
        {
            var security = entities.GetComponent<LivingNpcSecurityComponent>(officer);
            Assert.That(security.Fled, Is.False, "The gun came out before the suspect could obey");
            // Past the grace period they are suddenly far away: that is running. Too far to be caught up with before the
            // officer thinks again, since a runner who is simply caught gets the cuffs without a shot.
            security.OrderedAt -= security.OrderGrace;
            entities.System<SharedTransformSystem>().SetCoordinates(suspect, At(map, 11.5f));
        });

        var stunGun = false;
        var lethalGun = false;
        await RunUntil(pair, () =>
        {
            var held = entities.System<SharedHandsSystem>().GetActiveItem(officer);
            var gear = entities.System<LivingNpcGearSystem>();
            stunGun |= held is { } gun && gear.IsStunGun(gun);
            lethalGun |= held is { } other && gear.IsLethalGun(other);
            return entities.GetComponent<CuffableComponent>(suspect).CuffedHandCount > 0;
        }, 40, () => $"The runner was never caught: {Dump(server, officer, suspect)}", pollTicks: 2);

        Assert.Multiple(() =>
        {
            Assert.That(stunGun, Is.True);
            Assert.That(lethalGun, Is.False);
        });
        await FinishArrest(pair, map, key);
    }

    [Test]
    public async Task ResistingIsAnsweredWithLiveRounds()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var map = await CreateFloor(pair);

        EntityUid officer = default;
        EntityUid suspect = default;
        StationRecordKey key = default;
        await server.WaitPost(() =>
        {
            officer = SpawnAwake(server, "MobLivingNpcSecurity", map, -0.5f);
            suspect = SpawnAwake(server, "MobHuman", map, 4.5f);
            key = MakeWanted(server, suspect);
        });

        await RunUntil(pair, () => entities.GetComponent<LivingNpcSecurityComponent>(officer).Suspect == suspect, 10,
            () => "The officer did not notice the wanted person");
        await server.WaitPost(() =>
        {
            var blunt = new DamageSpecifier(server.ProtoMan.Index<DamageTypePrototype>("Blunt"), FixedPoint2.New(5));
            entities.System<DamageableSystem>().TryChangeDamage(officer, blunt, origin: suspect);
            Assert.That(entities.GetComponent<LivingNpcSecurityComponent>(officer).Lethal, Is.True);
        });

        var lethalGun = false;
        await RunUntil(pair, () =>
        {
            lethalGun |= entities.System<SharedHandsSystem>().GetActiveItem(officer) is { } gun
                         && entities.System<LivingNpcGearSystem>().IsLethalGun(gun);
            return lethalGun && entities.GetComponent<DamageableComponent>(suspect).TotalDamage > 15;
        }, 20, () => $"The officer never opened fire: {Dump(server, officer, suspect)}");
        await FinishArrest(pair, map, key);
    }

    [Test]
    public async Task EscapeMakesWantedAgain()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var map = await CreateFloor(pair);

        EntityUid officer = default;
        EntityUid suspect = default;
        StationRecordKey key = default;
        await server.WaitPost(() =>
        {
            BuildCell(server, map);
            officer = SpawnAwake(server, "MobLivingNpcSecurity", map, 0.5f);
            suspect = SpawnAwake(server, "MobHuman", map, 2.5f);
            key = MakeWanted(server, suspect);
        });

        await RunUntil(pair, () => entities.HasComponent<LivingNpcPrisonerComponent>(suspect), 60,
            () => $"The wanted person was never jailed: {Dump(server, officer, suspect)}");
        await server.WaitPost(() =>
        {
            entities.DeleteEntity(officer);
            entities.System<SharedTransformSystem>().SetCoordinates(suspect, At(map, -2.5f));
        });
        await RunUntil(pair, () => Record(server, key).Status == SecurityStatus.Wanted, 5,
            () => "Slipping out of the cell went unnoticed");
        await server.WaitAssertion(() => Assert.That(Record(server, key).Reason, Does.Contain(Crime)));
        await FinishArrest(pair, map, key);
    }

    /// <summary>A walled off end of the strip with a door that only opens to the brig staff.</summary>
    private static (EntityUid Timer, EntityUid Door) BuildCell(RobustIntegrationTest.ServerIntegrationInstance server, TestMapData map)
    {
        var entities = server.EntMan;
        for (var y = -3; y <= 3; y++)
        {
            if (y != 0)
                entities.SpawnEntity("WallSolid", new EntityCoordinates(map.Grid.Owner, 8.5f, y + 0.5f));
        }

        var door = entities.SpawnEntity("WindoorSecureBrigLocked", new EntityCoordinates(map.Grid.Owner, 8.5f, 0.5f));
        entities.System<SharedTransformSystem>().SetLocalRotation(door, Angle.FromDegrees(90));
        // Nothing powers the strip, and a dead windoor opens to nobody.
        entities.System<PowerReceiverSystem>().SetNeedsPower(door, false);
        entities.SpawnEntity("LivingNpcSpotCell", At(map, 10.5f));
        var timer = entities.SpawnEntity("BrigTimer", new EntityCoordinates(map.Grid.Owner, 8.5f, 1.5f));
        return (timer, door);
    }

    /// <summary>Files a record under the name they show and has them wanted.</summary>
    private static StationRecordKey MakeWanted(RobustIntegrationTest.ServerIntegrationInstance server, EntityUid suspect)
    {
        var entities = server.EntMan;
        var records = entities.System<StationRecordsSystem>();
        // In a round the station brings the sector-wide records; it goes away with the test map.
        if (!entities.System<SectorServiceSystem>().GetServiceEntity().IsValid())
            entities.AddComponent<StationSectorServiceHostComponent>(entities.SpawnEntity(null, entities.GetComponent<TransformComponent>(suspect).Coordinates));

        var sector = entities.System<SectorServiceSystem>().GetServiceEntity();
        entities.EnsureComponent<StationRecordsComponent>(sector);

        // The face they show catches up with the name a tick later, and is looked up in the records then.
        const string name = "Urist McCrook";
        entities.System<MetaDataSystem>().SetEntityName(suspect, name);
        var key = records.AddRecordEntry(sector, new GeneralStationRecord { Name = name });
        records.AddRecordEntry(key, new CriminalRecord());
        var criminal = entities.System<CriminalRecordsSystem>();
        Assert.That(criminal.TryChangeStatus(key, SecurityStatus.Wanted, Crime, "Test"), Is.True);
        return key;
    }

    private static CriminalRecord Record(RobustIntegrationTest.ServerIntegrationInstance server, StationRecordKey key)
    {
        Assert.That(server.EntMan.System<StationRecordsSystem>().TryGetRecord<CriminalRecord>(key, out var record), Is.True);
        return record;
    }

    private static float X(RobustIntegrationTest.ServerIntegrationInstance server, EntityUid uid)
    {
        return server.EntMan.GetComponent<TransformComponent>(uid).LocalPosition.X;
    }

    private static string Dump(RobustIntegrationTest.ServerIntegrationInstance server, EntityUid officer, EntityUid suspect)
    {
        var entities = server.EntMan;
        var security = entities.GetComponent<LivingNpcSecurityComponent>(officer);
        var held = entities.System<SharedHandsSystem>().GetActiveItem(officer);
        return $"intent={entities.GetComponent<LivingNpcComponent>(officer).CurrentIntent} suspect={security.Suspect} fled={security.Fled} "
               + $"lethal={security.Lethal} cell={security.Cell} blocked={security.BlockedCells.Count} held={entities.ToPrettyString(held)} "
               + $"officer={entities.GetComponent<TransformComponent>(officer).LocalPosition} "
               + $"suspectAt={entities.GetComponent<TransformComponent>(suspect).LocalPosition} "
               + $"cuffed={entities.GetComponent<CuffableComponent>(suspect).CuffedHandCount} "
               + $"ammo={(held is { } gun ? entities.System<LivingNpcGearSystem>().AmmoCount(gun) : 0)} "
               + $"shooting={entities.GetComponentOrNull<NPCRangedCombatComponent>(officer)?.Status} "
               + $"damage={entities.GetComponent<DamageableComponent>(suspect).TotalDamage}";
    }

    /// <summary>The records outlive the map, and the next test would find them under the same name.</summary>
    private static async Task FinishArrest(TestPair pair, TestMapData map, StationRecordKey key)
    {
        await pair.Server.WaitPost(() => pair.Server.EntMan.System<StationRecordsSystem>().RemoveRecord(key));
        await Finish(pair, map);
    }
}
