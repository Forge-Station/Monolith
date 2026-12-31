#nullable enable
using System.Linq;
using System.Threading.Tasks;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Tests._Forge.ArmorTtk;
using Content.Server._Forge.ArmorPlates;
using Content.Shared._Forge.ArmorPlates;
using Content.Shared.Clothing.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Inventory;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Forge.ArmorPlates;

/// <summary>A plate kit fills the worn suit with plates of the weight that suit takes.</summary>
[TestFixture]
[TestOf(typeof(ForgePlateKitSystem))]
public sealed class ForgePlateKitTest : GameTest
{
    [TestCase("ClothingOuterArmorBasic", ForgePlateKind.Light, 1)]
    [TestCase("ClothingOuterHardsuitSecurity", ForgePlateKind.Normal, 3)]
    [TestCase("ClothingOuterHardsuitViperGroupJuggernaut", ForgePlateKind.Heavy, 3)]
    public async Task KitFitsTheSuitTest(string suit, ForgePlateKind kind, int slots)
    {
        await Server.WaitIdleAsync();
        var map = await Pair.CreateTestMap();
        var entities = Server.EntMan;
        var kits = entities.System<ForgePlateKitSystem>();
        var plates = entities.System<ForgeArmorPlateSystem>();

        await Server.WaitAssertion(() =>
        {
            var mob = entities.SpawnEntity("MobHuman", map.GridCoords);
            ForgeArmorTtkBenchTest.Dress(entities, mob, suit, []);
            var kitUid = entities.SpawnEntity("ForgePlateKitSteelT1", map.GridCoords);
            var kit = entities.GetComponent<ForgePlateKitComponent>(kitUid);

            Assert.That(kits.Unpack((kitUid, kit), mob), Is.GreaterThanOrEqualTo(slots));

            var suitUid = entities.System<Content.Shared.Inventory.InventorySystem>()
                .TryGetSlotEntity(mob, "outerClothing", out var worn) ? worn!.Value : default;
            var carrier = entities.GetComponent<ForgePlateCarrierComponent>(suitUid);
            var count = 0;
            foreach (var (_, plate) in plates.GetPlates((suitUid, carrier)))
            {
                Assert.That(plate.Comp.Kind, Is.EqualTo(kind));
                count++;
            }

            Assert.That(count, Is.EqualTo(slots));
        });
    }

    /// <summary>
    /// Used in hand, a kit takes time, and it also fits the helmet of a hardsuit whose helmet is stowed in the suit.
    /// </summary>
    [Test]
    public async Task KitInHandTakesTimeAndFillsStowedHelmetTest()
    {
        await Server.WaitIdleAsync();
        var map = await Pair.CreateTestMap();
        var entities = Server.EntMan;
        var plates = entities.System<ForgeArmorPlateSystem>();
        EntityUid mob = default, suit = default, helmet = default;

        await Server.WaitAssertion(() =>
        {
            mob = entities.SpawnEntity("MobHuman", map.GridCoords);
            suit = entities.SpawnEntity("ClothingOuterHardsuitEngineering", map.GridCoords);
            Assert.That(entities.System<InventorySystem>().TryEquip(mob, suit, "outerClothing", true, true), Is.True);
            helmet = entities.GetComponent<ToggleableClothingComponent>(suit).ClothingUids.First(p => p.Value == "head").Key;

            var kit = entities.SpawnEntity("ForgePlateKitSteelT1", map.GridCoords);
            Assert.That(entities.System<SharedHandsSystem>().TryPickupAnyHand(mob, kit), Is.True);
            Assert.That(entities.System<SharedInteractionSystem>().UseInHandInteraction(mob, kit), Is.True);
        });

        await RunTicksSync(5);
        await Server.WaitAssertion(() =>
        {
            Assert.That(plates.GetPlates((suit, entities.GetComponent<ForgePlateCarrierComponent>(suit))).Count(), Is.Zero,
                "the kit fitted its plates at once.");
        });

        await RunSeconds(12);
        await Server.WaitAssertion(() =>
        {
            Assert.That(plates.GetPlates((suit, entities.GetComponent<ForgePlateCarrierComponent>(suit))).Count(),
                Is.GreaterThan(0), "the kit never fitted the suit.");
            Assert.That(plates.TryGetPlate((helmet, entities.GetComponent<ForgePlateCarrierComponent>(helmet)),
                ForgePlateZone.Head, out _), Is.True, "the stowed helmet got no plate.");
        });
    }
}
