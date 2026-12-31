using System.Collections.Generic;
using System.Linq;
using Content.Shared._WF.CustomMarkings;
using NUnit.Framework;

namespace Content.Tests.Shared._Forge.Protogen;

/// <summary>Mood faces are worn one of each and don't take the place of a body marking.</summary>
[TestFixture]
public sealed class MoodFaceRulesTest
{
    private static CustomMarking Mark(char c, CustomMarkingPlacement placement) => new(new string(c, CustomMarkingRules.HashLength), placement);

    [Test]
    public void FacesDontCountAgainstTheLimit()
    {
        var worn = new List<CustomMarking>
        {
            Mark('a', CustomMarkingPlacement.Skin),
            Mark('b', CustomMarkingPlacement.FaceHappy),
            Mark('c', CustomMarkingPlacement.FaceHappy),
            Mark('d', CustomMarkingPlacement.FaceSad),
            Mark('e', CustomMarkingPlacement.Hair),
        };

        var clean = CustomMarkingRules.Clean(worn, 1);
        Assert.That(clean, Is.EqualTo(new[] { worn[0], worn[1], worn[3] }));
    }

    [Test]
    public void NewFaceTakesThePlaceOfTheOld()
    {
        var worn = new List<CustomMarking> { Mark('a', CustomMarkingPlacement.Skin), Mark('b', CustomMarkingPlacement.FaceHappy) };
        var other = Mark('c', CustomMarkingPlacement.FaceHappy);

        Assert.That(CustomMarkingRules.Toggle(worn, other, 1), Is.True);
        Assert.That(worn, Is.EqualTo(new[] { Mark('a', CustomMarkingPlacement.Skin), other }));
        Assert.That(CustomMarkingRules.Toggle(worn, Mark('d', CustomMarkingPlacement.Skin), 1), Is.False);
    }

    [Test]
    public void FacesSurviveSaving()
    {
        var worn = Enumerable.Range((int) CustomMarkingPlacement.FaceHappy, CustomMarkingRules.FaceCount)
            .Select(placement => Mark('a', (CustomMarkingPlacement) placement))
            .ToList();

        Assert.That(CustomMarkingRules.FromStored(CustomMarkingRules.ToStored(worn)), Is.EqualTo(worn));
    }
}
