using Content.Shared._Forge.Shuttles.Components;
using Content.Shared._Mono.Company;
using Content.Shared._WF.ShipAccess;
using Content.Shared.Access;
using Content.Shared.Access.Components;
using Content.Shared.Access.Systems;
using Content.Shared.Inventory;
using Content.Shared.Mind;
using Content.Shared.Players;
using Content.Shared.StationRecords;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Forge.Company;

/// <summary>A faction base keeps the job access mapped on its lockers while its own company holds it.</summary>
[TestFixture]
public sealed class FactionBaseAccessTest
{
    [Test]
    public async Task RecruitCannotOpenTheCommandLocker()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var map = await pair.CreateTestMap();
        var readers = entMan.System<AccessReaderSystem>();
        var access = entMan.System<SharedAccessSystem>();
        var session = server.PlayerMan.GetSessionById(pair.Client.Session!.UserId);

        EntityUid body = default;
        await server.WaitPost(() =>
        {
            entMan.System<SharedMindSystem>().WipeMind(session.ContentData()?.Mind);
            body = entMan.SpawnEntity("MobHuman", map.GridCoords);
            var mind = entMan.System<SharedMindSystem>().CreateMind(session.UserId).Owner;
            entMan.System<SharedMindSystem>().TransferTo(mind, body);
        });
        await pair.RunTicksSync(5);

        EntityUid locker = default;
        await server.WaitPost(() =>
        {
            entMan.AddComponent(map.Grid.Owner, new PoiCaptureRoundstartComponent
            {
                OwnerCompanyId = "TSF",
                OwnerFactionId = "TSF",
                ZoneRadius = 32f,
            });
            var meta = entMan.GetComponent<MetaDataComponent>(map.Grid);
            if (meta.EntityLifeStage < EntityLifeStage.MapInitialized)
                entMan.RunMapInit(map.Grid, meta);

            locker = entMan.SpawnEntity("LockerNfsdSheriff", map.GridCoords);
            Assert.That(entMan.System<SharedTransformSystem>().AnchorEntity(locker), Is.True);

            var company = entMan.EnsureComponent<CompanyComponent>(body);
            company.CompanyName = "TSF";

            var card = entMan.SpawnEntity("PassengerIDCard", map.GridCoords);
            entMan.EnsureComponent<StationRecordKeyStorageComponent>(card);
            entMan.System<StationRecordKeyStorageSystem>().AssignKey(card, new StationRecordKey(1, map.MapUid));
            Assert.That(access.TrySetTags(card, new ProtoId<AccessLevelPrototype>[] { "Captain", "Security", "Maintenance" }), Is.True);
            Assert.That(entMan.System<InventorySystem>().TryEquip(body, card, "id", force: true), Is.True);
        });

        // The POI door sync runs every two seconds and would otherwise write this card onto the locker.
        await pair.RunTicksSync(90);

        await server.WaitAssertion(() =>
        {
            Assert.That(readers.IsAllowed(body, locker), Is.False,
                "A TSF recruit must not open the commanding officer's locker.");
            Assert.That(entMan.HasComponent<WFShipAccessComponent>(map.Grid.Owner), Is.False,
                "A faction base held by its own company must keep its mapped access.");

            Assert.That(entMan.System<InventorySystem>().TryGetSlotEntity(body, "id", out var card), Is.True);
            Assert.That(access.TrySetTags(card!.Value, new ProtoId<AccessLevelPrototype>[] { "HeadOfSecurity" }), Is.True);
            Assert.That(readers.IsAllowed(body, locker), Is.True,
                "The commanding officer's access still opens that locker.");
        });

        await pair.CleanReturnAsync();
    }
}
