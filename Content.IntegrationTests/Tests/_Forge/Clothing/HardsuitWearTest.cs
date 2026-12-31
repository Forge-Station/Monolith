#nullable enable
using System.Collections.Generic;
using System.Linq;
using Content.Shared.Clothing.Components;
using Content.Shared.Clothing.EntitySystems;
using Content.Shared.Inventory;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Forge.Clothing;

/// <summary>Every hardsuit goes on and gives its helmet, so no faction is left with a costume.</summary>
[TestFixture]
public sealed class HardsuitWearTest
{
    [Test]
    public async Task HardsuitsGoOnWithTheirHelmets()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var map = await pair.CreateTestMap();
        var broken = new List<string>();

        await server.WaitPost(() =>
        {
            var inventory = entMan.System<InventorySystem>();
            var toggle = entMan.System<ToggleableClothingSystem>();
            foreach (var proto in server.ProtoMan.EnumeratePrototypes<EntityPrototype>().OrderBy(p => p.ID).ToList())
            {
                if (proto.Abstract || pair.IsTestPrototype(proto) || !proto.ID.StartsWith("ClothingOuterHardsuit"))
                    continue;

                var body = entMan.SpawnEntity("MobHuman", map.GridCoords);
                var suit = entMan.SpawnEntity(proto.ID, map.GridCoords);
                if (!inventory.TryEquip(body, suit, "outerClothing", silent: true, force: true))
                    broken.Add($"{proto.ID}: does not go on");
                else if (entMan.HasComponent<ToggleableClothingComponent>(suit)
                         && (!toggle.TryRaiseHelmet(body, suit) || !inventory.TryGetSlotEntity(body, "head", out _)))
                    broken.Add($"{proto.ID}: the helmet does not come up");

                // Back into the suit first, a helmet left on complains about its suit going away.
                inventory.TryUnequip(body, "head", silent: true, force: true);
                entMan.DeleteEntity(suit);
                entMan.DeleteEntity(body);
            }
        });

        await pair.CleanReturnAsync();
        Assert.That(broken, Is.Empty, string.Join("\n", broken));
    }
}
