#nullable enable
using System.Linq;
using Content.Server._WF.Shipyard;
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
}
