using System.Collections.Generic;
using System.Numerics;
using Content.IntegrationTests.Pair;
using Content.Server._Forge.LivingNpc.Components;
using Content.Shared._Forge.CCVars;
using Content.Shared._Forge.LivingNpc;
using Content.Shared._Forge.LivingNpc.Components;
using Content.Shared.Rotation;
using Content.Shared.Standing;
using Content.Shared.StationRecords;
using Content.Shared.Stunnable;
using Robust.Shared;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests._Forge.LivingNpc;

public sealed partial class LivingNpcTests
{
    /// <summary>
    /// A body that leaves the view of a client loses its legs there first, which must not lay it down: the server never
    /// sends the standing state again, and the body would lie on that screen for good.
    /// </summary>
    [Test]
    public async Task OutOfSightBodyStaysOnItsFeet()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var server = pair.Server;
        var client = pair.Client;
        var entities = server.EntMan;
        var map = await CreateFloor(pair);

        EntityUid npc = default;
        EntityUid ghost = default;
        await server.WaitPost(() =>
        {
            server.CfgMan.SetCVar(CVars.NetPVS, true);
            npc = SpawnAwake(server, "MobLivingNpcCivilian", map, 0.5f);
            ghost = entities.SpawnEntity("AdminObserver", At(map, 1.5f));
            server.PlayerMan.SetAttachedEntity(pair.Player!, ghost);
        });
        await pair.RunTicksSync(60);

        var clientNpc = pair.ToClientUid(npc);
        await client.WaitAssertion(() => AssertUpright(client.EntMan, clientNpc, "before anyone left"));

        var transform = entities.System<SharedTransformSystem>();
        await server.WaitPost(() => transform.SetCoordinates(ghost, At(map, 400f)));
        await pair.RunTicksSync(60);
        await client.WaitAssertion(() => Assert.That(
            client.EntMan.GetComponent<MetaDataComponent>(clientNpc).Flags.HasFlag(MetaDataFlags.Detached),
            Is.True,
            "Precondition: the body never left the view"));

        await server.WaitPost(() => transform.SetCoordinates(ghost, At(map, 1.5f)));
        await pair.RunTicksSync(60);
        await server.WaitAssertion(() => AssertUpright(entities, npc, "on the server"));
        await client.WaitAssertion(() => AssertUpright(client.EntMan, clientNpc, "after it came back into view"));

        await server.WaitPost(() => server.CfgMan.SetCVar(CVars.NetPVS, false));
        await Finish(pair, map);
    }

    [Test]
    public async Task KnockedDownNpcGetsUp()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var map = await CreateFloor(pair);

        EntityUid npc = default;
        await server.WaitAssertion(() =>
        {
            npc = SpawnAwake(server, "MobLivingNpcCivilian", map, 0.5f);
            Assert.That(entities.System<SharedStunSystem>().TryKnockdown(npc, TimeSpan.FromSeconds(1), true), Is.True);
            Assert.That(entities.System<StandingStateSystem>().IsDown(npc), Is.True);
        });
        await RunUntil(pair, () => !entities.System<StandingStateSystem>().IsDown(npc), 10,
            () => "The NPC kept lying after the knockdown wore off");
        await Finish(pair, map);
    }

    /// <summary>Points too far apart to be seen from one another are all part of the round, in no fixed order.</summary>
    [Test]
    public async Task PatrolTakesInEveryPoint()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var map = await CreateFloor(pair, 130);

        const int count = 5;
        EntityUid officer = default;
        await server.WaitPost(() =>
        {
            officer = SpawnAwake(server, "MobLivingNpcSecurity", map, 0.5f);
            for (var i = 0; i < count; i++)
            {
                entities.SpawnEntity("LivingNpcSpotPatrol", At(map, 2.5f + i * 30));
            }

            var routine = entities.GetComponent<LivingNpcRoutineComponent>(officer);
            routine.PreferredSpot = LivingNpcSpotKind.Work;
            routine.NextRoutineSwitch = TimeSpan.FromTicks(1);
        });

        // Carried from point to point, or the walk alone would take minutes.
        var visited = new List<EntityUid>();
        await RunUntil(pair, () =>
        {
            var routine = entities.GetComponent<LivingNpcRoutineComponent>(officer);
            if (routine.PreferredSpot != LivingNpcSpotKind.Patrol
                || routine.CurrentSpot is not { } spot
                || visited.Count > 0 && visited[^1] == spot)
                return false;

            visited.Add(spot);
            entities.System<SharedTransformSystem>().SetCoordinates(officer, entities.GetComponent<TransformComponent>(spot).Coordinates);
            return visited.Count >= count;
        }, 60, () => $"The round stopped after {visited.Count} points");

        Assert.That(visited, Is.Unique);
        await Finish(pair, map);
    }

    /// <summary>The brig is at the other end of the station, behind more floor than a short path search covers.</summary>
    [Test]
    public async Task DistantCellIsReached()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        const int length = 70;
        const int half = 6;
        var map = await CreateFloor(pair, length, half);

        EntityUid officer = default;
        EntityUid suspect = default;
        StationRecordKey key = default;
        await server.WaitPost(() =>
        {
            // Walls with a gap at alternating ends.
            for (var i = 1; i <= 5; i++)
            {
                for (var y = -half; y <= half; y++)
                {
                    if (y != (i % 2 == 0 ? half : -half))
                        entities.SpawnEntity("WallSolid", new EntityCoordinates(map.Grid.Owner, i * 11 + 0.5f, y + 0.5f));
                }
            }

            entities.SpawnEntity("LivingNpcSpotCell", At(map, length - 3.5f));
            entities.SpawnEntity("BrigTimer", At(map, length - 1.5f));
            officer = SpawnAwake(server, "MobLivingNpcSecurity", map, 0.5f);
            suspect = SpawnAwake(server, "MobHuman", map, 3.5f);
            key = MakeWanted(server, suspect);
        });

        await RunUntil(pair, () => entities.HasComponent<LivingNpcPrisonerComponent>(suspect), 150,
            () => $"The prisoner never got to the distant cell: {Dump(server, officer, suspect)}");
        await FinishArrest(pair, map, key);
    }

    /// <summary>Brains rest while no player is near, but nobody is let go halfway to the cell because of that.</summary>
    [Test]
    public async Task UnwatchedArrestGoesOn()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var server = pair.Server;
        var entities = server.EntMan;
        var map = await CreateFloor(pair);

        EntityUid officer = default;
        EntityUid civilian = default;
        EntityUid suspect = default;
        StationRecordKey key = default;
        await server.WaitPost(() =>
        {
            officer = SpawnAwake(server, "MobLivingNpcSecurity", map, 0.5f);
            civilian = SpawnAwake(server, "MobLivingNpcCivilian", map, -2.5f);
            suspect = SpawnAwake(server, "MobHuman", map, 4.5f);
            key = MakeWanted(server, suspect);
        });
        await RunUntil(pair, () => entities.GetComponent<LivingNpcSecurityComponent>(officer).Suspect == suspect, 10,
            () => "The officer did not notice the wanted person");

        await server.WaitPost(() => server.CfgMan.SetCVar(ForgeCCVars.LivingNpcPauseDistance, 28f));
        await RunUntil(pair, () => entities.GetComponent<LivingNpcComponent>(civilian).Asleep, 5,
            () => "Precondition: the brains never rested");
        await server.WaitAssertion(() =>
            Assert.That(entities.GetComponent<LivingNpcComponent>(officer).Asleep, Is.False, "The officer dropped the arrest"));
        await FinishArrest(pair, map, key);
    }

    private static void AssertUpright(IEntityManager entities, EntityUid uid, string when)
    {
        entities.System<SharedAppearanceSystem>().TryGetData(uid, RotationVisuals.RotationState, out RotationState rotation);
        Assert.Multiple(() =>
        {
            Assert.That(entities.GetComponent<StandingStateComponent>(uid).CurrentState, Is.EqualTo(StandingState.Standing), when);
            Assert.That(rotation, Is.EqualTo(RotationState.Vertical), when);
        });
    }
}
