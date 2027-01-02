#nullable enable
using Content.Server.Polymorph.Systems;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Forge.Polymorph;

/// <summary>A mob without an inventory or a humanoid look turns into one that has both, and back, without errors.</summary>
[TestFixture]
[TestOf(typeof(PolymorphSystem))]
public sealed class PolymorphBareMobTest
{
    [Test]
    public async Task BareMobTurnsAndReverts()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var polymorph = server.System<PolymorphSystem>();
            var mob = server.EntMan.SpawnEntity("WGRemadeInfector", map.GridCoords);
            var turned = polymorph.PolymorphEntity(mob, "WizardForcedCluwne");
            Assert.That(turned, Is.Not.Null);
            Assert.That(polymorph.Revert(turned!.Value), Is.EqualTo(mob));
            server.EntMan.DeleteEntity(mob);
        });

        await pair.CleanReturnAsync();
    }
}
