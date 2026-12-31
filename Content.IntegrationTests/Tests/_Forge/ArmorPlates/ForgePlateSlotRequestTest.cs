#nullable enable
using System.Linq;
using System.Threading.Tasks;
using Content.IntegrationTests.Fixtures;
using Content.Server._Forge.ArmorPlates;
using Content.Shared.Actions;
using Content.Shared._Forge.ArmorPlates;
using Content.Shared.Clothing.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Inventory;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Forge.ArmorPlates;

/// <summary>
/// The plate window's buttons on the server: a hardsuit's helmet stowed in the suit still shows and takes a helmet
/// plate, a chest plate is refused there, and the Remove button hands the plate back.
/// </summary>
[TestFixture]
[TestOf(typeof(ForgePlateSlotRequestSystem))]
public sealed class ForgePlateSlotRequestTest : GameTest
{
    [Test]
    public async Task StowedHelmetTakesAPlateTest()
    {
        await Server.WaitIdleAsync();
        var map = await Pair.CreateTestMap();
        var entities = Server.EntMan;
        var plates = entities.System<ForgeArmorPlateSystem>();
        var requests = entities.System<ForgePlateSlotRequestSystem>();
        var hands = entities.System<SharedHandsSystem>();
        EntityUid user = default, helmet = default, headPlate = default;

        await Server.WaitAssertion(() =>
        {
            user = entities.SpawnEntity("MobHuman", map.GridCoords);
            var suit = entities.SpawnEntity("ClothingOuterHardsuitEngineering", map.GridCoords);
            Assert.That(entities.System<InventorySystem>().TryEquip(user, suit, "outerClothing", true, true), Is.True);

            var toggleable = entities.GetComponent<ToggleableClothingComponent>(suit);
            helmet = toggleable.ClothingUids.First(p => p.Value == "head").Key;
            Assert.That(entities.HasComponent<ForgePlateCarrierComponent>(helmet), Is.True, "the hardsuit helmet takes no plate.");

            var linked = plates.GetLinkedCarriers((suit, entities.GetComponent<ForgePlateCarrierComponent>(suit)));
            Assert.That(linked.Select(c => c.Owner), Does.Contain(helmet), "the stowed helmet is not shown with the suit.");

            // A chest plate is refused by the helmet's slot.
            var chestPlate = entities.SpawnEntity("ForgeArmorPlateSteelChestNormalT1", map.GridCoords);
            Assert.That(hands.TryPickupAnyHand(user, chestPlate), Is.True);
            var helmetCarrier = (helmet, entities.GetComponent<ForgePlateCarrierComponent>(helmet));
            Assert.That(requests.Request(user, helmetCarrier, ForgePlateZone.Head, true), Is.False);
            Assert.That(hands.TryDrop(user, chestPlate), Is.True);

            headPlate = entities.SpawnEntity("ForgeArmorPlateSteelHeadNormalT1", map.GridCoords);
            Assert.That(hands.TryPickupAnyHand(user, headPlate), Is.True);
            Assert.That(requests.Request(user, helmetCarrier, ForgePlateZone.Head, true), Is.True);
        });

        await RunSeconds(7);
        await Server.WaitAssertion(() =>
        {
            var carrier = (helmet, entities.GetComponent<ForgePlateCarrierComponent>(helmet));
            Assert.That(plates.TryGetPlate(carrier, ForgePlateZone.Head, out var fitted), Is.True, "the plate never went in.");
            Assert.That(fitted.Owner, Is.EqualTo(headPlate));
            Assert.That(requests.Request(user, carrier, ForgePlateZone.Head, false), Is.True);
        });

        await RunSeconds(7);
        await Server.WaitAssertion(() =>
        {
            var carrier = (helmet, entities.GetComponent<ForgePlateCarrierComponent>(helmet));
            Assert.That(plates.TryGetPlate(carrier, ForgePlateZone.Head, out _), Is.False, "Remove left the plate in.");
            Assert.That(hands.IsHolding(user, headPlate), Is.True, "the removed plate is not in hand.");
        });
    }

    /// <summary>A plated suit gives its wearer one "Armor plates" action; a plated helmet worn with it adds none.</summary>
    [Test]
    public async Task WearerGetsOnePlatesActionTest()
    {
        await Server.WaitIdleAsync();
        var map = await Pair.CreateTestMap();
        var entities = Server.EntMan;

        await Server.WaitAssertion(() =>
        {
            var user = entities.SpawnEntity("MobHuman", map.GridCoords);
            var inventory = entities.System<InventorySystem>();
            var actions = entities.System<SharedActionsSystem>();

            int Count() => actions.GetActions(user)
                .Count(a => entities.GetComponent<MetaDataComponent>(a.Id).EntityPrototype?.ID == "ActionForgeOpenPlates");

            Assert.That(Count(), Is.Zero);
            var suit = entities.SpawnEntity("ClothingOuterArmorBasic", map.GridCoords);
            Assert.That(inventory.TryEquip(user, suit, "outerClothing", true, true), Is.True);
            Assert.That(Count(), Is.EqualTo(1), "the suit gave no plates action.");

            var helmet = entities.SpawnEntity("ClothingHeadHelmetBasic", map.GridCoords);
            Assert.That(inventory.TryEquip(user, helmet, "head", true, true), Is.True);
            Assert.That(Count(), Is.EqualTo(1), "the helmet added a second plates action.");
        });
    }
}
