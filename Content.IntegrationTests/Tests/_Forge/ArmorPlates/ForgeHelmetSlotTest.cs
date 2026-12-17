#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Content.IntegrationTests.Fixtures;
using Content.Shared._Forge.ArmorPlates;
using Content.Shared.Armor;
using Content.Shared.Clothing.Components;
using Content.Shared.Inventory;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Forge.ArmorPlates;

/// <summary>
/// Every helmet that cuts a plate damage type takes a head plate, whichever base it was built on (hardsuit helmets of
/// other layers copy the base instead of inheriting it).
/// </summary>
[TestFixture]
[TestOf(typeof(ForgeArmorPlateSystem))]
public sealed class ForgeHelmetSlotTest : GameTest
{
    [Test]
    public async Task ArmoredHelmetsTakeAHeadPlateTest()
    {
        await Server.WaitIdleAsync();
        var map = await Pair.CreateTestMap();
        var entities = Server.EntMan;
        var prototypes = Server.ResolveDependency<IPrototypeManager>();
        var plates = entities.System<ForgeArmorPlateSystem>();
        var factory = Server.ResolveDependency<IComponentFactory>();

        var helmets = prototypes.EnumeratePrototypes<EntityPrototype>()
            .Where(p => !p.Abstract && !Pair.IsTestPrototype(p))
            .Where(p => p.TryGetComponent<ClothingComponent>(out var clothing, factory) &&
                        (clothing.Slots & SlotFlags.HEAD) != 0 && (clothing.Slots & SlotFlags.OUTERCLOTHING) == 0)
            .Where(p => p.TryGetComponent<ArmorComponent>(out var armor, factory) &&
                        ForgeArmorPlateSystem.PlateDamageTypes.Any(t =>
                            armor.Modifiers.Coefficients.GetValueOrDefault(t, 1f) < ForgeArmorPlateSystem.CombatCoefficient))
            .Select(p => p.ID)
            .ToList();

        Assert.That(helmets, Is.Not.Empty);
        var missing = new List<string>();
        await Server.WaitPost(() =>
        {
            foreach (var id in helmets)
            {
                var uid = entities.SpawnEntity(id, map.GridCoords);
                if (!entities.TryGetComponent(uid, out ForgePlateCarrierComponent? carrier) ||
                    !plates.GetZones((uid, carrier)).Contains(ForgePlateZone.Head))
                    missing.Add(id);
                entities.DeleteEntity(uid);
            }
        });

        Assert.That(missing, Is.Empty, $"helmets without a head plate slot: {string.Join(", ", missing)}");
    }
}
