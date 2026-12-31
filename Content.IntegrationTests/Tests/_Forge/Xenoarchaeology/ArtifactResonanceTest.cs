#nullable enable
using System.Collections.Generic;
using System.Linq;
using Content.Server._Forge.Xenoarchaeology;
using Content.Shared._Forge.Xenoarchaeology;
using Content.Shared.Xenoarchaeology.Artifact;
using Content.Shared.Xenoarchaeology.Artifact.Components;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Forge.Xenoarchaeology;

/// <summary>Unlocking in a row pays more, a failure costs half the chain, extracting starts over, new effects pay a bonus once.</summary>
[TestFixture]
[TestOf(typeof(ArtifactResonanceSystem))]
public sealed class ArtifactResonanceTest
{
    [Test]
    public async Task ChainGrowsBreaksAndCashesIn()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var resonance = entMan.System<ArtifactResonanceSystem>();
            var artifact = entMan.SpawnEntity("ComplexXenoArtifact", map.GridCoords);
            var research = entMan.SpawnEntity(null, map.GridCoords);
            var nodes = entMan.System<SharedXenoArtifactSystem>()
                .GetAllNodes((artifact, entMan.GetComponent<XenoArtifactComponent>(artifact))).ToList();
            Assert.That(nodes, Is.Not.Empty);
            var node = nodes[0].Owner;
            var points = new List<(EntityUid Node, int Points)> { (node, 1000) };

            Assert.That(resonance.GetMultiplier(artifact), Is.EqualTo(1f));
            for (var i = 0; i < 4; i++)
                Finish(node);

            Assert.That(resonance.GetChain(artifact), Is.EqualTo(4));
            Assert.That(resonance.GetMultiplier(artifact), Is.EqualTo(1.6f).Within(0.001f));

            Finish(null);
            Assert.That(resonance.GetChain(artifact), Is.EqualTo(2), "A failure should cost half the chain.");

            Assert.That(resonance.CashIn(artifact, research, points), Is.EqualTo(1800), "1000 points, a discovery and x1.2.");
            Assert.That(resonance.GetChain(artifact), Is.Zero, "Extracting should start the chain over.");
            Assert.That(resonance.CashIn(artifact, research, points), Is.EqualTo(1000), "A known effect is no discovery.");

            for (var i = 0; i < 50; i++)
                Finish(node);

            Assert.That(resonance.GetMultiplier(artifact), Is.EqualTo(2f).Within(0.001f));
            return;

            void Finish(EntityUid? unlocked)
            {
                var ev = new ArtifactUnlockingFinishedEvent(unlocked);
                entMan.EventBus.RaiseLocalEvent(artifact, ref ev);
            }
        });

        await pair.CleanReturnAsync();
    }
}
