#nullable enable
using Content.Server._Forge.Shuttles.Systems;
using Content.Shared._Forge.Shuttles.Components;
using Content.Shared.ActionBlocker;
using Robust.Shared.GameObjects;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests._Forge.Company;

[TestFixture]
[TestOf(typeof(PoiTreasurySystem))]
public sealed class PoiOwnershipTest
{
    /// <summary>Only the capture leader takes things out; the ban used to listen for an event nobody broadcast.</summary>
    [Test]
    public async Task OutsiderCannotTakeFromTreasury()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var blocker = entMan.System<ActionBlockerSystem>();
            var user = entMan.SpawnEntity("MobHuman", map.GridCoords);
            var loose = entMan.SpawnEntity("Crowbar", map.GridCoords);
            Assert.That(blocker.CanPickup(user, loose), Is.True, "Loose items stay free to take.");

            var treasury = entMan.SpawnEntity("PoiTreasuryEdison", map.GridCoords);
            Assert.That(entMan.System<PoiTreasurySystem>().TryDeposit(treasury, loose), Is.True);
            Assert.That(blocker.CanPickup(user, loose), Is.False);
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task BaseZoneTakesItsOwnColor()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var map = await pair.CreateTestMap();
        var blue = Color.FromHex("#2f6bff");

        await server.WaitAssertion(() =>
        {
            entMan.AddComponent(map.Grid.Owner, new PoiCaptureRoundstartComponent
            {
                OwnerCompanyId = "MD",
                ZoneRadius = 2048f,
                ZoneColor = blue,
            });

            // A bare test grid is not map-initialised, while a loaded base is.
            var meta = entMan.GetComponent<MetaDataComponent>(map.Grid);
            if (meta.EntityLifeStage < EntityLifeStage.MapInitialized)
                entMan.RunMapInit(map.Grid, meta);

            var zone = entMan.GetComponent<PoiCaptureZoneVisualsComponent>(map.Grid);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(zone.Visible, Is.True);
                Assert.That(zone.ZoneColor, Is.EqualTo(blue));
                Assert.That(zone.Radius, Is.EqualTo(2048f));
            }
        });

        await pair.CleanReturnAsync();
    }
}
