#nullable enable
using System.Collections.Generic;
using System.Linq;
using Content.Shared._WF.Xenonids.Neurotoxin;
using Robust.Shared.Audio;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Forge.Xenonids;

/// <summary>Sounds named in code are not seen by the YAML linter, and playing a missing collection throws.</summary>
[TestFixture]
public sealed class XenonidSoundTest
{
    [Test]
    public async Task SoundCollectionsExist()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        await server.WaitAssertion(() =>
        {
            var lingering = new NeurotoxinLingeringHallucinationComponent();
            var sounds = new List<SoundSpecifier>(new NeurotoxinComponent().HallucinationRandomSounds)
            {
                lingering.XenoClaw,
                lingering.Explosion,
                lingering.BigExplosion,
            };

            var prototypes = server.ResolveDependency<IPrototypeManager>();
            Assert.Multiple(() =>
            {
                foreach (var sound in sounds.OfType<SoundCollectionSpecifier>())
                    Assert.That(prototypes.HasIndex<SoundCollectionPrototype>(sound.Collection!), Is.True, $"{sound.Collection} is missing");
            });
        });
        await pair.CleanReturnAsync();
    }
}
