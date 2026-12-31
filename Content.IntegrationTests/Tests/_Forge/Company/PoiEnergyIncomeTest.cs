#nullable enable
using Content.Server._Forge.BsEnergy;
using Content.Server._Mono.Company;
using Content.Server.Shuttles.Components;
using Content.Shared._Forge.BsEnergy;
using Content.Shared._Forge.CCVars;
using Content.Shared.Stacks;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Forge.Company;

/// <summary>Energy a POI transmitter sells on its own pays the company holding the POI, not whoever stands at it.</summary>
[TestFixture]
[TestOf(typeof(BsTransmitterEnergySystem))]
public sealed class PoiEnergyIncomeTest
{
    private const string Transmitter = "BsTransmitterStationaryPOI";
    private const string Treasury = "PoiTreasuryEdison";
    private const float Watts = 1_000_000f;

    [TestCase(true, "TSF")]
    [TestCase(true, "None")]
    [TestCase(false, "None")]
    public async Task PassiveIncomeGoesToTheOwner(bool hasTreasury, string owner)
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Dirty = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var map = await pair.CreateTestMap();
        var transmitter = EntityUid.Invalid;
        BsTransmitterEnergyComponent comp = default!;

        await server.WaitPost(() =>
        {
            // Paid as cash into the strongbox, where it can be counted without a database.
            server.CfgMan.SetCVar(ForgeCCVars.PoiCaptureCashToCompanyBank, false);
            transmitter = entMan.SpawnEntity(Transmitter, map.GridCoords);
            comp = entMan.GetComponent<BsTransmitterEnergyComponent>(transmitter);
            comp.Enabled = true;

            if (!hasTreasury)
                return;

            entMan.SpawnEntity(Treasury, map.GridCoords);
            entMan.EnsureComponent<PoiCaptureComponent>(map.Grid).CurrentOwnerCompanyId = owner;
        });

        // Past one payout. The transmitter has no grid to draw from, so its last draw is set by hand.
        var updates = 65 * 4;
        for (var i = 0; i < updates; i++)
        {
            await server.WaitPost(() => comp.LastDrawnPower = Watts);
            await server.WaitRunTicks(pair.SecondsToTicks(0.25f));
        }

        await server.WaitAssertion(() =>
        {
            var perMinute = BsEnergySettings.GetPassiveIncomePerMinute(Watts);
            var cash = 0;
            var stacks = entMan.AllEntityQueryEnumerator<StackComponent, TransformComponent>();

            while (stacks.MoveNext(out var stack, out var xform))
            {
                if (stack.StackTypeId == "Credit" && xform.MapUid == map.MapUid)
                    cash += stack.Count;
            }

            using (Assert.EnterMultipleScope())
            {
                if (!hasTreasury)
                {
                    Assert.That(comp.Money, Is.EqualTo(perMinute * 65f / 60f).Within(perMinute * 0.1f));
                    Assert.That(cash, Is.Zero);
                    return;
                }

                Assert.That(comp.Money, Is.Zero, "The transmitter kept money anyone could withdraw.");

                if (owner == "None")
                {
                    Assert.That(cash + comp.TreasuryMoney, Is.Zero, "An unowned POI earned money.");
                    return;
                }

                Assert.That(cash, Is.GreaterThan(0), "The owner was not paid.");
                Assert.That(cash + comp.TreasuryMoney, Is.EqualTo(perMinute * 65f / 60f).Within(perMinute * 0.1f));
            }
        });

        await pair.CleanReturnAsync();
    }

    /// <summary>With payouts to the bank on, as on the live server, the money reaches the company's account.</summary>
    [Test]
    public async Task PassiveIncomeReachesTheCompanyBank()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Dirty = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var companies = server.ResolveDependency<CompanyManager>();
        var map = await pair.CreateTestMap();
        var before = 0;

        await server.WaitPost(() =>
        {
            server.CfgMan.SetCVar(ForgeCCVars.PoiCaptureCashToCompanyBank, true);
            var transmitter = entMan.SpawnEntity(Transmitter, map.GridCoords);
            entMan.SpawnEntity(Treasury, map.GridCoords);
            entMan.EnsureComponent<PoiCaptureComponent>(map.Grid).CurrentOwnerCompanyId = "TSF";
            entMan.GetComponent<BsTransmitterEnergyComponent>(transmitter).TreasuryMoney = 1234.5f;
            before = companies.GetBankBalance("TSF");
        });

        // One minute until the transmitter pays, up to one more until the pooled payments are banked.
        await server.WaitRunTicks(pair.SecondsToTicks(125f));
        await server.WaitAssertion(() =>
            Assert.That(companies.GetBankBalance("TSF") - before, Is.EqualTo(1234), "The bank did not get the money."));

        await pair.CleanReturnAsync();
    }
}
