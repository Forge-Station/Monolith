#nullable enable
using System.Numerics;
using Content.IntegrationTests.Pair;
using Content.Server._Forge.Shipyard.Demand;
using Content.Server._NF.SectorServices;
using Content.Server._WF.RoundSetup;
using Content.Server.Preferences.Managers;
using Content.Server.Shuttles.Components;
using Content.Server.Station.Systems;
using Content.Server.StationRecords;
using Content.Shared.GameTicking;
using Content.Shared._Forge.CCVars;
using Content.Shared._NF.Bank.Components;
using Content.Shared._NF.Shipyard;
using Content.Shared._NF.Shipyard.BUI;
using Content.Shared._NF.Shipyard.Components;
using Content.Shared._NF.Shipyard.Events;
using Content.Shared._NF.Shipyard.Prototypes;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.Preferences;
using Content.Shared.Station.Components;
using Robust.Server.GameObjects;
using Robust.Shared.ContentPack;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Utility;

namespace Content.IntegrationTests.Tests._Forge.Shipyard;

/// <summary>Buys a ship at a real console and sells it back: the demand price is charged, and the refund is 15-30% lower.</summary>
[TestFixture]
[TestOf(typeof(ShipDemandSystem))]
public sealed class ShipDemandConsoleTest
{
    private const string Design = "Druid";

    [Test]
    public async Task BoughtShipSellsForLess()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true });
        var server = pair.Server;
        var player = pair.Player!;
        var map = await pair.CreateTestMap();
        var em = server.EntMan;
        var demand = server.System<ShipDemandSystem>();
        var ui = server.System<UserInterfaceSystem>();
        var preferences = server.ResolveDependency<IServerPreferencesManager>();
        var vessel = server.ProtoMan.Index<VesselPrototype>(Design);
        var key = ShipyardConsoleUiKey.Shipyard;

        var slot = preferences.GetPreferences(player.UserId).SelectedCharacterIndex;
        var original = (HumanoidCharacterProfile) preferences.GetPreferences(player.UserId).SelectedCharacter;
        var start = vessel.Price * 3;
        await server.WaitPost(() => preferences.SetProfile(player.UserId, slot,
            original.WithoutAllTraitPreferences().WithBankBalance(start)).Wait());
        await EnsureSectorServices(pair);

        int Balance() => ((HumanoidCharacterProfile) preferences.GetPreferences(player.UserId).SelectedCharacter).BankBalance;

        EntityUid stationGrid = default, console = default, buyer = default, card = default, ship = default;
        var price = 0;

        await server.WaitAssertion(() =>
        {
            server.CfgMan.SetCVar(ForgeCCVars.ShipDemandEnabled, true);
            demand.Load();
            for (var i = 0; i < 5; i++)
                demand.RecordDemand(vessel);
            price = demand.GetPrice(vessel);
            Assert.That(price, Is.GreaterThan(vessel.Price));

            // Another hull stands in for the station: it has docks.
            Assert.That(server.System<MapLoaderSystem>().TryLoadGrid(map.MapId, vessel.ShuttlePath, out var hull,
                offset: new Vector2(60, 0)), Is.True);
            stationGrid = hull!.Value.Owner;
            var station = em.Spawn();
            em.EnsureComponent<StationDataComponent>(station);
            em.EnsureComponent<StationRecordsComponent>(station);
            server.System<ServerStationSystem>().AddGridToStation(station, stationGrid);

            var center = new EntityCoordinates(stationGrid, hull.Value.Comp.LocalAABB.Center);
            console = em.SpawnEntity("ComputerShipyard", center);
            buyer = em.SpawnEntity("MobHuman", center);
            em.EnsureComponent<BankAccountComponent>(buyer);
            server.PlayerMan.SetAttachedEntity(player, buyer);

            card = em.SpawnEntity("PassengerIDCard", center);
            var slots = server.System<ItemSlotsSystem>();
            var consoleComp = em.GetComponent<ShipyardConsoleComponent>(console);
            Assert.That(slots.TryInsert(console, consoleComp.TargetIdSlot, card, null), Is.True);

            Assert.That(ui.TryOpenUi(console, key, buyer), Is.True);
            Assert.That(ui.TryGetUiState<ShipyardConsoleInterfaceState>(console, key, out var listing), Is.True);
            Assert.That(listing!.Prices[Design], Is.EqualTo(price), "The console lists the demand price.");

            em.EventBus.RaiseLocalEvent(console, new ShipyardConsolePurchaseMessage(Design) { Actor = buyer, UiKey = key });
            Assert.That(em.TryGetComponent<ShuttleDeedComponent>(card, out var deed), Is.True, "The purchase should go through.");
            ship = deed!.ShuttleUid!.Value;

            Assert.That(Balance(), Is.EqualTo(start - price), "The demand price is what the buyer pays.");
            Assert.That(demand.GetPaidPrice(ship), Is.EqualTo(price));
            Assert.That(demand.GetPrice(vessel), Is.GreaterThan(price), "The next buyer pays more.");
            Assert.That(ui.TryGetUiState<ShipyardConsoleInterfaceState>(console, key, out var bought), Is.True);
            Assert.That(bought!.Prices[Design], Is.EqualTo(demand.GetPrice(vessel)));
            Assert.That(bought.ShipSellValue, Is.InRange((int) (price * 0.70) - 1, (int) (price * 0.85) + 1));
        });

        for (var i = 0; i < 60 && !IsDocked(em, ship, stationGrid); i++)
            await pair.RunTicksSync(5);

        await server.WaitAssertion(() =>
        {
            Assert.That(IsDocked(em, ship, stationGrid), Is.True, "The new ship should dock.");
            var before = Balance();
            em.EventBus.RaiseLocalEvent(console, new ShipyardConsoleSellMessage { Actor = buyer, UiKey = key });
            Assert.That(em.HasComponent<ShuttleDeedComponent>(card), Is.False, "The sale should go through.");

            // A little room above and below for what the hull burned or charged while it docked.
            var refund = Balance() - before;
            Assert.That(refund, Is.InRange((int) (price * 0.69), (int) (price * 0.86)));

            server.System<SharedUserInterfaceSystem>().CloseUis(console);
            server.ResolveDependency<IResourceManager>().UserData.Delete(new ResPath("/forge_shipyard/demand.json"));
            demand.Load();
            server.CfgMan.SetCVar(ForgeCCVars.ShipDemandEnabled, false);
            preferences.SetProfile(player.UserId, slot, original).Wait();
        });

        await pair.CleanReturnAsync();
    }

    /// <summary>A crew pays the price it was quoted even if demand moved since, and the hull remembers that price.</summary>
    [Test]
    public async Task CrewPaysItsQuote()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { DummyTicker = false, Connected = true, Dirty = true });
        var server = pair.Server;
        var player = pair.Player!;
        var em = server.EntMan;
        var demand = server.System<ShipDemandSystem>();
        var ships = server.System<WFShipScenarioSystem>();
        var preferences = server.ResolveDependency<IServerPreferencesManager>();
        var vessel = server.ProtoMan.Index<VesselPrototype>(Design);
        const int lobby = 987654;

        var slot = preferences.GetPreferences(player.UserId).SelectedCharacterIndex;
        var original = (HumanoidCharacterProfile) preferences.GetPreferences(player.UserId).SelectedCharacter;
        var start = vessel.Price * 3;
        await server.WaitPost(() => preferences.SetProfile(player.UserId, slot,
            original.WithoutAllTraitPreferences().WithBankBalance(start)).Wait());
        await EnsureSectorServices(pair);

        await server.WaitAssertion(() =>
        {
            server.CfgMan.SetCVar(ForgeCCVars.ShipDemandEnabled, true);
            demand.Load();
            demand.RecordDemand(vessel);
            var quote = demand.GetPrice(vessel);
            Assert.That(ships.TryPrepare(lobby, Design, out _, out var reason), Is.True, reason);
            demand.RecordDemand(vessel);
            var risen = demand.GetPrice(vessel);
            Assert.That(risen, Is.GreaterThan(quote));

            var parts = new[] { new WFShipScenarioSystem.Contribution(player, slot, quote) };
            Assert.That(ships.TryCharge(lobby, player, parts, out reason, quote), Is.True, reason);
            Assert.That(ships.TryCharge(lobby, player, parts, out reason, quote), Is.True, "A repeated charge is a no-op.");
            var balance = ((HumanoidCharacterProfile) preferences.GetPreferences(player.UserId).SelectedCharacter).BankBalance;
            Assert.That(balance, Is.EqualTo(start - quote));

            Assert.That(ships.TryGetSpawn(lobby, out var spawn), Is.True);
            var body = em.SpawnEntity("MobHuman", spawn);
            server.PlayerMan.SetAttachedEntity(player, body);
            // The buyer has no ID card, so the purchase has to hand one out for the deed.
            Assert.That(ships.CompletePurchase(lobby, player), Is.True);

            Assert.That(ships.TryGetScenarioHull(lobby, out var hull), Is.True);
            Assert.That(demand.GetPaidPrice(hull), Is.EqualTo(quote));
            Assert.That(demand.GetPrice(vessel), Is.GreaterThan(risen), "A crew purchase counts towards demand.");

            server.ResolveDependency<IResourceManager>().UserData.Delete(new ResPath("/forge_shipyard/demand.json"));
            demand.Load();
            server.CfgMan.SetCVar(ForgeCCVars.ShipDemandEnabled, false);
            preferences.SetProfile(player.UserId, slot, original).Wait();
        });

        await pair.CleanReturnAsync();
    }

    private static async Task EnsureSectorServices(TestPair pair)
    {
        await pair.Server.WaitPost(() =>
        {
            var sector = pair.Server.System<SectorServiceSystem>();
            if (pair.Server.EntMan.EntityExists(sector.GetServiceEntity()))
                return;

            // A pooled server can remember a service entity its last cleanup deleted.
            sector.OnCleanup(new RoundRestartCleanupEvent());
            var host = pair.Server.EntMan.SpawnEntity(null, MapCoordinates.Nullspace);
            pair.Server.EntMan.AddComponent<StationSectorServiceHostComponent>(host);
        });
        await pair.RunTicksSync(2);
    }

    private static bool IsDocked(IEntityManager em, EntityUid ship, EntityUid station)
    {
        var query = em.EntityQueryEnumerator<DockingComponent, TransformComponent>();
        while (query.MoveNext(out _, out var dock, out var xform))
        {
            if (xform.GridUid == ship && dock.DockedWith is { } other &&
                em.GetComponent<TransformComponent>(other).GridUid == station)
                return true;
        }

        return false;
    }
}
