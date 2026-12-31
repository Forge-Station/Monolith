#nullable enable
using System.Linq;
using Content.Server._Forge.Shipyard.Demand;
using Content.Shared._Forge.CCVars;
using Content.Shared._Mono.Ships.Components;
using Content.Shared._NF.Shipyard.Prototypes;
using Robust.Shared.ContentPack;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Utility;

namespace Content.IntegrationTests.Tests._Forge.Shipyard;

[TestFixture]
[TestOf(typeof(ShipDemandSystem))]
public sealed class ShipDemandTest
{
    private static readonly ResPath DemandPath = new("/forge_shipyard/demand.json");

    [Test]
    public async Task PriceFollowsDemandAndSurvivesReload()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = false, Dirty = true });
        var server = pair.Server;
        var demand = server.System<ShipDemandSystem>();
        var data = server.ResolveDependency<IResourceManager>().UserData;

        await server.WaitAssertion(() =>
        {
            var ships = server.ProtoMan.EnumeratePrototypes<VesselPrototype>()
                .Where(v => !v.Abstract && v.Price >= 10000).OrderBy(v => v.ID).Take(2).ToArray();
            var (popular, ignored) = (ships[0], ships[1]);

            demand.RecordDemand(popular);
            Assert.That(demand.GetPrice(popular), Is.EqualTo(popular.Price), "Off, prices are the prototype's.");

            server.CfgMan.SetCVar(ForgeCCVars.ShipDemandEnabled, true);
            demand.Load();
            Assert.That(demand.GetPrice(popular), Is.EqualTo(popular.Price));

            demand.RecordDemand(popular);
            var raised = demand.GetPrice(popular);
            Assert.That(raised, Is.EqualTo(popular.Price * 1.03).Within(10));
            Assert.That(demand.GetPrice(ignored), Is.EqualTo(ignored.Price));

            demand.ApplyRoundDecay();
            Assert.That(demand.GetPrice(popular), Is.EqualTo(popular.Price), "Bought once a round, a ship keeps its price.");
            Assert.That(demand.GetPrice(ignored), Is.EqualTo(ignored.Price * 0.97).Within(10));

            var lowered = demand.GetPrice(ignored);
            demand.Load();
            Assert.That(demand.GetPrice(ignored), Is.EqualTo(lowered), "Demand is kept in a file.");

            for (var i = 0; i < 40; i++)
                demand.ApplyRoundDecay();
            Assert.That(demand.GetPrice(ignored), Is.EqualTo(ignored.Price * 0.75).Within(10));

            // Once the hull's worth is known, no discount goes below it.
            var worth = (int) (ignored.Price * 0.9);
            demand.RecordDemand(ignored, worth);
            Assert.That(demand.GetPrice(ignored), Is.EqualTo(worth));

            for (var i = 0; i < 60; i++)
                demand.RecordDemand(popular);
            Assert.That(demand.GetPrice(popular), Is.EqualTo(popular.Price * 1.5).Within(10));

            data.Delete(DemandPath);
            demand.Load();
            server.CfgMan.SetCVar(ForgeCCVars.ShipDemandEnabled, false);
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task ShipSellsBelowItsPurchasePrice()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = false, Dirty = true });
        var server = pair.Server;
        var demand = server.System<ShipDemandSystem>();
        var data = server.ResolveDependency<IResourceManager>().UserData;

        await server.WaitAssertion(() =>
        {
            const int paid = 100000;
            const int worth = 60000;
            var design = server.ProtoMan.EnumeratePrototypes<VesselPrototype>().First(v => !v.Abstract && v.Price > 0);
            var ship = server.EntMan.SpawnEntity(null, MapCoordinates.Nullspace);
            server.EntMan.EnsureComponent<VesselComponent>(ship).VesselId = design.ID;

            server.CfgMan.SetCVar(ForgeCCVars.ShipDemandEnabled, true);
            demand.Load();
            Assert.That(demand.GetSaleBill(ship, worth, 0.85f), Is.EqualTo(51000).Within(1),
                "Without a purchase on record a ship sells by appraisal.");

            demand.SetPurchase(ship, paid, worth);

            for (var i = 0; i < 40; i++)
                demand.ApplyRoundDecay();
            Assert.That(demand.GetSaleBill(ship, worth, 1f), Is.EqualTo(70000).Within(1), "The least popular lose 30%.");

            for (var i = 0; i < 60; i++)
                demand.RecordDemand(design);
            Assert.That(demand.GetSaleBill(ship, worth, 1f), Is.EqualTo(85000).Within(1), "The most popular lose 15%.");

            // Loot is paid on top at the console's rate.
            Assert.That(demand.GetSaleBill(ship, worth + 10000, 0.85f), Is.EqualTo(93500).Within(1));

            // Selling the parts and then the hull never returns the purchase price, whichever was worth more.
            foreach (var price in new[] { 100000, 60000 })
            {
                demand.SetPurchase(ship, price, worth);
                for (var left = 0; left <= worth; left += 5000)
                {
                    var bill = demand.GetSaleBill(ship, left, 1f);
                    Assert.That(bill + worth - left, Is.LessThanOrEqualTo(price), $"Stripped to {left} of {worth}, bought at {price}.");
                }
            }

            server.EntMan.DeleteEntity(ship);
            data.Delete(DemandPath);
            demand.Load();
            server.CfgMan.SetCVar(ForgeCCVars.ShipDemandEnabled, false);
        });

        await pair.CleanReturnAsync();
    }
}
