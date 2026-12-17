#nullable enable
using Content.Server.Research.Systems;
using Content.Shared.Research.Components;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Forge.Shipyard;

/// <summary>
/// Storing a shuttle in the hangar wipes its R&amp;D; a failed store must put it back.
/// </summary>
[TestFixture]
public sealed class HangarResearchResetTest
{
    [Test]
    public async Task ResetAndRestore()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = false, Dirty = true });
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var research = entMan.System<ResearchSystem>();

        await server.WaitAssertion(() =>
        {
            var rnd = entMan.SpawnEntity("ResearchAndDevelopmentServer", map.GridCoords);
            var disk = entMan.SpawnEntity("DisciplinesDiskTSF", map.GridCoords);
            var serverComp = entMan.GetComponent<ResearchServerComponent>(rnd);
            var db = entMan.GetComponent<TechnologyDatabaseComponent>(rnd);
            var diskComp = entMan.GetComponent<DisciplinesDiskComponent>(disk);

            serverComp.Points = 5000;
            research.AddTechnology(rnd, "MagnetsTech");
            diskComp.UnlockedTechnologies.Add("MagnetsTech");
            Assert.That(db.UnlockedTechnologies, Does.Contain("MagnetsTech"));

            var snapshot = research.ResetGridResearch(map.Grid);
            Assert.Multiple(() =>
            {
                Assert.That(serverComp.Points, Is.EqualTo(0));
                Assert.That(db.UnlockedTechnologies, Does.Not.Contain("MagnetsTech"));
                Assert.That(db.UnlockedRecipes, Is.Empty);
                Assert.That(diskComp.UnlockedTechnologies, Does.Not.Contain("MagnetsTech"));
                Assert.That(diskComp.Disciplines, Is.Not.Empty, "A disk keeps the disciplines it grants.");
            });

            research.RestoreGridResearch(snapshot);
            Assert.Multiple(() =>
            {
                Assert.That(serverComp.Points, Is.EqualTo(5000));
                Assert.That(db.UnlockedTechnologies, Does.Contain("MagnetsTech"));
                Assert.That(diskComp.UnlockedTechnologies, Does.Contain("MagnetsTech"));
            });
        });

        await pair.CleanReturnAsync();
    }
}
