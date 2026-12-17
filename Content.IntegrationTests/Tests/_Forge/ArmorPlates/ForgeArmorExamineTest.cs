#nullable enable
using System.Threading.Tasks;
using Content.IntegrationTests.Fixtures;
using Content.Shared._Forge.ArmorPlates;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Forge.ArmorPlates;

/// <summary>
/// The armour examine list leaves out the coefficients the plates take over on a carrier, and keeps the rest.
/// </summary>
[TestFixture]
[TestOf(typeof(ForgeArmorPlateSystem))]
public sealed class ForgeArmorExamineTest : GameTest
{
    [Test]
    public async Task CarrierHidesPlateTypesTest()
    {
        await Server.WaitIdleAsync();
        var map = await Pair.CreateTestMap();
        var entities = Server.EntMan;
        var plates = entities.System<ForgeArmorPlateSystem>();

        await Server.WaitAssertion(() =>
        {
            var suit = entities.SpawnEntity("ClothingOuterHardsuitEngineering", map.GridCoords);
            Assert.That(entities.HasComponent<ForgePlateCarrierComponent>(suit), Is.True);
            foreach (var type in new[] { "Blunt", "Slash", "Piercing", "Heat" })
                Assert.That(plates.HidesArmorType(suit, type), Is.True, $"{type} is still listed on a carrier.");

            foreach (var type in new[] { "Radiation", "Caustic" })
                Assert.That(plates.HidesArmorType(suit, type), Is.False, $"{type} is hidden though the suit still cuts it.");
        });
    }
}
