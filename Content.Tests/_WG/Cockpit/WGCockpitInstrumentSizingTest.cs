using Content.Client._WG.Cockpit;
using NUnit.Framework;

namespace Content.Tests._WG.Cockpit;

/// <summary>Checks when the dial column swaps to compact faces and how small they get.</summary>
[TestFixture]
public sealed class WGCockpitInstrumentSizingTest
{
    [Test]
    public void FullDialsNeedAColumnThatShowsThemWhole()
    {
        var fits = WGCockpitInstrumentSizing.FullColumnHeight + WGCockpitInstrumentSizing.ColumnChrome;
        Assert.That(WGCockpitInstrumentSizing.UseCompact(fits), Is.False);
        Assert.That(WGCockpitInstrumentSizing.UseCompact(fits + 200), Is.False);
        Assert.That(WGCockpitInstrumentSizing.UseCompact(fits - 1), Is.True);
        Assert.That(WGCockpitInstrumentSizing.UseCompact(80), Is.True);
    }

    [TestCase(176, 110)]
    [TestCase(160, 100)]
    public void CompactFacesKeepTheEarlierReadableSizes(float full, float compact)
    {
        Assert.That(WGCockpitInstrumentSizing.CompactHeight(full), Is.EqualTo(compact));
        Assert.That(WGCockpitInstrumentSizing.CompactHeight(full), Is.LessThan(full));
    }
}
