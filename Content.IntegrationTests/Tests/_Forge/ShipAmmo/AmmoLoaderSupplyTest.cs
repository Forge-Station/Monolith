using System.Collections.Generic;
using System.Linq;
using Content.Server._WF.Traders;
using Content.Server.Cargo.Systems;
using Content.Shared._WF.Traders;
using Content.Shared.Construction.Components;
using Content.Shared.Lathe;
using Content.Shared.Lathe.Prototypes;
using Content.Shared.Research.Prototypes;
using Content.Shared.VendingMachines;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Forge.ShipAmmo;

/// <summary>The small ammo loader is always on sale, flat-packed; the large one has to be researched and printed.</summary>
[TestFixture]
public sealed class AmmoLoaderSupplyTest
{
    private const string SmallFlatpack = "AmmoLoaderSmallFlatpack";
    private const string LargeBoard = "AmmoLoaderMachineCircuitboard";

    [Test]
    public async Task SmallIsSoldLargeIsResearched()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var protos = server.ProtoMan;
        var entMan = server.EntMan;
        var factory = entMan.ComponentFactory;
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            Assert.Multiple(() =>
            {
                foreach (var pack in new[] { "FlatpackVendInventory", "FlatpackVendPremiumInventory" })
                {
                    var stock = protos.Index<VendingMachineInventoryPrototype>(pack).StartingInventory;
                    Assert.That(stock.GetValueOrDefault(SmallFlatpack), Is.EqualTo(uint.MaxValue), $"{pack} runs out of small loaders");
                }

                foreach (var pack in protos.EnumeratePrototypes<VendingMachineInventoryPrototype>())
                {
                    foreach (var item in pack.StartingInventory.Keys)
                    {
                        if (!protos.TryIndex<EntityPrototype>(item, out var sold))
                            continue;

                        var unpacked = sold.TryGetComponent<FlatpackComponent>(out var flatpack, factory) ? flatpack.Entity?.Id : null;
                        Assert.That(item is not ("AmmoLoader" or LargeBoard) && unpacked != "AmmoLoader", $"{pack.ID} sells the large loader");
                    }
                }

                Assert.That(protos.EnumeratePrototypes<TechnologyPrototype>().Any(tech => tech.RecipeUnlocks.Contains(LargeBoard)),
                    "no technology unlocks the large loader");
                foreach (var id in new[] { "CircuitImprinter", "CircuitImprinterHyperConvection" })
                {
                    Assert.That(protos.Index<EntityPrototype>(id).TryGetComponent<LatheComponent>(out var lathe, factory));
                    Assert.That(lathe!.DynamicPacks.Any(pack => protos.Index<LatheRecipePackPrototype>(pack).Recipes.Contains(LargeBoard)),
                        $"{id} cannot print the large loader board");
                }
            });

            var trader = entMan.SpawnEntity("WFTraderFlatpack", map.GridCoords);
            var offer = entMan.System<TraderShopSystem>().GetStock((trader, entMan.GetComponent<TraderShopComponent>(trader)))
                .Single(entry => entry.Item == SmallFlatpack);
            var loader = entMan.SpawnEntity("AmmoLoaderSmall", map.GridCoords);
            var resale = entMan.System<PricingSystem>().GetPrice(loader);
            TestContext.Out.WriteLine($"offer {offer.Price}, resale {resale}");
            Assert.That(resale, Is.LessThanOrEqualTo(offer.Price), "an unpacked loader sells for more than it costs");

            entMan.DeleteEntity(trader);
            entMan.DeleteEntity(loader);
        });

        await pair.CleanReturnAsync();
    }
}
