#nullable enable
using System.Threading.Tasks;
using Content.IntegrationTests.Fixtures;
using Content.Shared._Forge.ArmorPlates;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Item.ItemToggle;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Forge.ArmorPlates;

/// <summary>
/// A damaged plate is repaired with its own material and a welder: sheets are fitted first, the welder fuses them in.
/// A contaminated plate is washed clean with space cleaner.
/// </summary>
[TestFixture]
[TestOf(typeof(ForgeArmorPlateSystem))]
public sealed class ForgePlateRepairTest : GameTest
{
    [Test]
    public async Task SheetsThenWelderRepairTest()
    {
        await Server.WaitIdleAsync();
        var map = await Pair.CreateTestMap();
        var entities = Server.EntMan;
        var hands = entities.System<SharedHandsSystem>();
        var interaction = entities.System<SharedInteractionSystem>();
        EntityUid user = default, plateUid = default, sheets = default, welder = default, cleaner = default;
        ForgeArmorPlateComponent plate = default!;

        await Server.WaitAssertion(() =>
        {
            user = entities.SpawnEntity("MobHuman", map.GridCoords);
            plateUid = entities.SpawnEntity("ForgeArmorPlateSteelChestNormalT1", map.GridCoords); // 225, 45 a sheet
            plate = entities.GetComponent<ForgeArmorPlateComponent>(plateUid);
            plate.Durability = plate.MaxDurability - 50f;
            plate.Contamination = 5f;

            sheets = entities.SpawnEntity("SheetSteel", map.GridCoords);
            Assert.That(hands.TryPickupAnyHand(user, sheets), Is.True);
            interaction.InteractUsing(user, sheets, plateUid, map.GridCoords);
        });

        // Two sheets at two seconds each; the second is capped at the missing 50.
        await RunSeconds(6);
        await Server.WaitAssertion(() =>
        {
            Assert.Multiple(() =>
            {
                Assert.That(plate.Patched, Is.EqualTo(50f).Within(0.01f), "the sheets were not fitted.");
                Assert.That(plate.Durability, Is.EqualTo(plate.MaxDurability - 50f).Within(0.01f), "sheets alone must not repair the plate.");
            });

            Assert.That(hands.TryDrop(user, sheets), Is.True);
            welder = entities.SpawnEntity("Welder", map.GridCoords);
            Assert.That(hands.TryPickupAnyHand(user, welder), Is.True);
            Assert.That(entities.System<ItemToggleSystem>().TryActivate(welder, user, predicted: false), Is.True);
            interaction.InteractUsing(user, welder, plateUid, map.GridCoords);
        });

        await RunSeconds(5);
        await Server.WaitAssertion(() =>
        {
            Assert.Multiple(() =>
            {
                Assert.That(plate.Durability, Is.EqualTo(plate.MaxDurability).Within(0.01f), "the welder did not fuse the sheets in.");
                Assert.That(plate.Patched, Is.Zero);
            });

            Assert.That(hands.TryDrop(user, welder), Is.True);
            cleaner = entities.SpawnEntity("SprayBottleSpaceCleaner", map.GridCoords);
            Assert.That(hands.TryPickupAnyHand(user, cleaner), Is.True);
            interaction.InteractUsing(user, cleaner, plateUid, map.GridCoords);
        });

        await RunSeconds(5);
        await Server.WaitAssertion(() =>
            Assert.That(plate.Contamination, Is.Zero, "space cleaner did not wash the plate."));
    }
}
