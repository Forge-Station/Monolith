using Content.Shared._WG.Prototypes;
using NUnit.Framework;

namespace Content.Tests._WG.Prototypes;

/// <summary>Ids saved under the old WF prefix move to WG, alone or inside a longer saved string.</summary>
[TestFixture]
public sealed class WGLegacyPrototypeIdsTest
{
    [Test]
    public void PrefixTest()
    {
        const string old = "W" + "F";

        Assert.Multiple(() =>
        {
            Assert.That(WGLegacyPrototypeIds.Prefix($"{old}Canine"), Is.EqualTo("WGCanine"));
            Assert.That(WGLegacyPrototypeIds.Prefix($"[\"{old}TailFox@#ffffff\",\"HumanHair\"]"), Is.EqualTo("[\"WGTailFox@#ffffff\",\"HumanHair\"]"));
            Assert.That(WGLegacyPrototypeIds.Prefix($"arm:{old}AugmentArm:{old}Chrome"), Is.EqualTo("arm:WGAugmentArm:WGChrome"));
            Assert.That(WGLegacyPrototypeIds.Prefix("UNLAWFUL"), Is.EqualTo("UNLAWFUL"));
            Assert.That(WGLegacyPrototypeIds.Prefix(null), Is.Null);
            Assert.That(WGLegacyPrototypeIds.Resolve(WGLegacyPrototypeIds.Species, $"{old}Canine"), Is.EqualTo("WGCanine"));
        });
    }
}
