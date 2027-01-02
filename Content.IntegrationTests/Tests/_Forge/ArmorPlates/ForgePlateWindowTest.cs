#nullable enable
using System.Threading.Tasks;
using Content.Client._Forge.ArmorPlates;
using Content.IntegrationTests.Fixtures;
using Content.Shared._Forge.ArmorPlates;
using Robust.Shared.Containers;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;
using Robust.UnitTesting.Pool;

namespace Content.IntegrationTests.Tests._Forge.ArmorPlates;

/// <summary>The plate window reads a suit's slots on the client: plate, durability, empty slot, no slot.</summary>
[TestFixture]
[TestOf(typeof(ForgePlateWindow))]
public sealed class ForgePlateWindowTest : GameTest
{
    public override PoolSettings PoolSettings => new() { Connected = true };

    [Test]
    public async Task WindowShowsSlotsTest()
    {
        var map = await Pair.CreateTestMap();
        NetEntity suitNet = default;
        NetEntity vestNet = default;

        await Server.WaitAssertion(() =>
        {
            var entities = Server.EntMan;
            var suit = entities.SpawnEntity("ClothingOuterHardsuitSecurity", map.GridCoords); // medium: chest, arms, legs
            var plate = entities.SpawnEntity("ForgeArmorPlateSteelChestNormalT1", map.GridCoords);
            entities.GetComponent<ForgeArmorPlateComponent>(plate).Durability = 112.5f; // half of 225
            var container = entities.System<SharedContainerSystem>()
                .EnsureContainer<ContainerSlot>(suit, ForgeArmorPlateSystem.ContainerId(ForgePlateZone.Chest));
            Assert.That(entities.System<SharedContainerSystem>().Insert(plate, container), Is.True);
            entities.Dirty(plate, entities.GetComponent<ForgeArmorPlateComponent>(plate));
            suitNet = entities.GetNetEntity(suit);
            vestNet = entities.GetNetEntity(entities.SpawnEntity("ClothingOuterArmorBasic", map.GridCoords)); // chest only
        });
        await RunTicksSync(10);

        ForgePlateWindow? window = null;
        await Client.WaitPost(() =>
        {
            var suit = Client.EntMan.GetEntity(suitNet);
            window = new ForgePlateWindow(Client.EntMan, Client.ResolveDependency<Robust.Client.Player.IPlayerManager>(), suit);
            window.OpenCentered();
        });
        await RunTicksSync(3);

        await Client.WaitAssertion(() =>
        {
            var lines = window!.Lines;
            Assert.Multiple(() =>
            {
                Assert.That(lines[ForgePlateZone.Chest].Text, Does.Contain("113/225").And.Contain("50%"));
                Assert.That(lines[ForgePlateZone.Arms].Text,
                    Is.EqualTo(Loc.GetString("forge-plate-ui-empty", ("zone", Loc.GetString("forge-plate-zone-arms")))));
                // The head slot is on the suit's own helmet.
                Assert.That(lines[ForgePlateZone.Head].Text,
                    Is.EqualTo(Loc.GetString("forge-plate-ui-empty", ("zone", Loc.GetString("forge-plate-zone-head")))));
            });
        });

        await Client.WaitPost(() =>
        {
            window!.Dispose();
            window = new ForgePlateWindow(Client.EntMan, Client.ResolveDependency<Robust.Client.Player.IPlayerManager>(),
                Client.EntMan.GetEntity(vestNet));
            window.OpenCentered();
        });
        await RunTicksSync(3);

        await Client.WaitAssertion(() =>
        {
            Assert.That(window!.Lines[ForgePlateZone.Head].Text,
                Is.EqualTo(Loc.GetString("forge-plate-ui-no-slot", ("zone", Loc.GetString("forge-plate-zone-head")))));
        });

        await Client.WaitPost(() => window!.Dispose());
    }

    /// <summary>
    /// A freshly spawned plate starts at the prototype sentinel -1. The client has to see a full plate, not -1/max.
    /// </summary>
    [Test]
    public async Task FreshPlateShowsFullDurabilityTest()
    {
        var map = await Pair.CreateTestMap();
        NetEntity plateNet = default;
        float max = 0f;

        await Server.WaitAssertion(() =>
        {
            var plate = Server.EntMan.SpawnEntity("ForgeArmorPlateSteelChestNormalT1", map.GridCoords);
            var comp = Server.EntMan.GetComponent<ForgeArmorPlateComponent>(plate);
            Assert.That(comp.Durability, Is.EqualTo(comp.MaxDurability));
            plateNet = Server.EntMan.GetNetEntity(plate);
            max = comp.MaxDurability;
        });
        await RunTicksSync(10);

        await Client.WaitAssertion(() =>
        {
            var plate = Client.EntMan.GetComponent<ForgeArmorPlateComponent>(Client.EntMan.GetEntity(plateNet));
            Assert.That(ForgeArmorPlateSystem.CurrentDurability(plate), Is.EqualTo(max));
            Assert.That(plate.Durability, Is.EqualTo(max), "MapInit has to dirty the filled durability so the client sees it.");
            Assert.That(ForgeArmorPlateSystem.DurabilityPercent(plate), Is.EqualTo(100));
        });
    }
}
