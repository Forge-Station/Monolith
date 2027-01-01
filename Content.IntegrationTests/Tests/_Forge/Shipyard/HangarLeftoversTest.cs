#nullable enable
using System.Linq;
using Content.Server._Mono.Cleanup;
using Content.Server._NF.Shipyard.Systems;
using Content.Server._WF.Shipyard;
using Content.Shared.Mind;
using Content.Shared.Shuttles.Components;
using Robust.Shared.Timing;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Content.Shared.Timing.Components;
using Content.Shared.Timing.Systems;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Forge.Shipyard;

/// <summary>What a stored ship brings along, and what may hold it at the dock.</summary>
[TestFixture]
[TestOf(typeof(UsedShipReinitSystem))]
[TestOf(typeof(UsedShipMarketSystem))]
public sealed class HangarLeftoversTest
{
    /// <summary>Use delays are saved in server time, so a hull from a long round came back with its items blocked.</summary>
    [Test]
    public async Task LoadedItemsAreNotOnCooldown()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var useDelay = entMan.System<UseDelaySystem>();
            var item = entMan.SpawnEntity("Defibrillator", map.GridCoords);
            var delay = entMan.GetComponent<UseDelayComponent>(item);
            Assert.That(delay.Delays, Is.Not.Empty);

            foreach (var id in delay.Delays.Keys.ToList())
                useDelay.SetLength((item, delay), TimeSpan.FromHours(3), id);

            useDelay.ResetAllDelays((item, delay));
            Assert.That(useDelay.GetLastActiveDelay((item, delay), out _), Is.True, "The delay should run before the reload.");

            entMan.System<UsedShipReinitSystem>().ReinitLoadedShip(map.Grid);

            Assert.That(useDelay.GetLastActiveDelay((item, delay), out _), Is.False);
        });

        await pair.CleanReturnAsync();
    }

    /// <summary>
    /// The idle timer is written with the hull but its clock is not, so a loaded ship looks abandoned since the round started.
    /// </summary>
    [Test]
    public async Task LoadedShipDoesNotInheritAZeroIdleClock()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Dirty = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            entMan.EnsureComponent<ShuttleComponent>(map.Grid);
            entMan.EnsureComponent<ShuttleIdleCleanupComponent>(map.Grid);
            Assert.That(entMan.GetComponent<ShuttleIdleCleanupComponent>(map.Grid).LastOccupied, Is.EqualTo(TimeSpan.Zero));

            var shipyard = entMan.System<ShipyardSystem>();
            shipyard.SetupShipyardIfNeeded();
            Assert.That(shipyard.TrySaveShip(map.Grid, out var data), Is.True);
            Assert.That(data, Does.Contain("ShuttleIdleCleanup"));
            Assert.That(shipyard.TryAddSavedShip(data!, out var loaded), Is.True);

            var ship = loaded!.Value;
            Assert.That(entMan.GetComponent<ShuttleIdleCleanupComponent>(ship).LastOccupied, Is.EqualTo(TimeSpan.Zero),
                "The saved clock is zero until the ship is put back on its feet.");

            entMan.System<UsedShipReinitSystem>().ReinitLoadedShip(ship);
            var now = server.ResolveDependency<IGameTiming>().CurTime;
            var occupied = entMan.GetComponent<ShuttleIdleCleanupComponent>(ship).LastOccupied;
            Assert.That(occupied, Is.EqualTo(now).Within(TimeSpan.FromSeconds(1)),
                "A retrieved ship must start its idle hour from now, not from the beginning of the round.");
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task GhostsAndCarcassesDoNotHoldTheShip()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var market = entMan.System<UsedShipMarketSystem>();
            entMan.SpawnEntity("MobObserver", map.GridCoords);
            Assert.That(market.GetUnsavableAboard(map.Grid), Is.Empty, "A ghost should not hold the ship.");

            var mouse = entMan.SpawnEntity("MobMouse", map.GridCoords);
            Assert.That(market.GetUnsavableAboard(map.Grid), Does.Contain(mouse), "A live animal should.");

            entMan.System<MobStateSystem>().ChangeMobState(mouse, MobState.Dead);
            Assert.That(market.GetUnsavableAboard(map.Grid), Is.Empty, "A carcass should not.");
        });

        await pair.CleanReturnAsync();
    }

    /// <summary>Animals, empty borgs and artifacts are sold off with the ship; anybody with a mind holds it.</summary>
    [Test]
    public async Task OnlySoulsHoldTheSale()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var market = entMan.System<UsedShipMarketSystem>();
            var minds = entMan.System<SharedMindSystem>();
            entMan.SpawnEntity("BorgChassisGeneric", map.GridCoords);
            var crate = entMan.SpawnEntity("CrateGenericSteel", map.GridCoords);
            var mouse = entMan.SpawnEntity("MobMouse", map.GridCoords);
            Assert.That(market.GetUnsavableAboard(map.Grid), Does.Contain(mouse), "The mouse is savable; this test guards nothing.");
            Assert.That(market.GetSoulsAboard(map.Grid), Is.Empty, "Nobody aboard has a mind.");

            entMan.System<SharedTransformSystem>().SetParent(mouse, crate);
            minds.TransferTo(minds.CreateMind(null), mouse);
            Assert.That(market.GetSoulsAboard(map.Grid), Is.EqualTo(new[] { mouse }), "A played mouse should hold the ship.");

            entMan.System<MobStateSystem>().ChangeMobState(mouse, MobState.Dead);
            Assert.That(market.GetSoulsAboard(map.Grid), Does.Contain(mouse), "Its body should too.");
        });

        await pair.CleanReturnAsync();
    }
}
