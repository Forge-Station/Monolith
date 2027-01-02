using System;
using System.Linq;
using Content.Client._Forge.NewYear;
using Content.Client._WG.Stylesheets;
using NUnit.Framework;

namespace Content.Tests._Forge.NewYear;

[TestFixture]
public sealed class ForgeNewYearTest
{
    [Test]
    public void SkinIsListedButNotDefault()
    {
        Assert.That(WolfgateSkins.All, Has.None.Null);
        Assert.That(WolfgateSkins.All.Select(skin => skin.Id), Is.Unique);
        Assert.That(WolfgateSkins.Get(ForgeNewYearSkin.Id), Is.SameAs(ForgeNewYearSkin.Skin));
        Assert.That(WolfgateSkins.Default, Is.Not.SameAs(ForgeNewYearSkin.Skin));
    }

    [TestCase("2026-11-30T23:59:59", ForgeNewYearStage.Holidays)]
    [TestCase("2026-12-01T00:00:00", ForgeNewYearStage.Days)]
    [TestCase("2026-12-30T23:59:59", ForgeNewYearStage.Days)]
    [TestCase("2026-12-31T00:00:00", ForgeNewYearStage.Clock)]
    [TestCase("2027-01-01T00:00:00", ForgeNewYearStage.Greeting)]
    [TestCase("2027-01-14T23:59:59", ForgeNewYearStage.Greeting)]
    [TestCase("2027-01-15T00:00:00", ForgeNewYearStage.Holidays)]
    public void StageFollowsTheDate(string date, ForgeNewYearStage stage)
    {
        Assert.That(ForgeNewYearCalendar.GetStage(DateTime.Parse(date)), Is.EqualTo(stage));
    }

    [TestCase("2026-12-31T23:59:59", 2026, false)]
    [TestCase("2027-01-01T00:00:00", 2026, true)]
    [TestCase("2027-01-01T18:00:00", 0, true)]
    [TestCase("2027-01-01T18:00:00", 2027, false)]
    [TestCase("2027-01-02T00:00:00", 2026, false)]
    public void ClownGreetsOnceOnNewYearsDay(string date, int greeted, bool expected)
    {
        Assert.That(ForgeNewYearCalendar.ShouldGreet(DateTime.Parse(date), greeted), Is.EqualTo(expected));
    }

    [Test]
    public void CountdownEndsAtMidnight()
    {
        Assert.That(ForgeNewYearCalendar.DaysLeft(new DateTime(2026, 12, 30, 22, 0, 0)), Is.EqualTo(2));
        Assert.That(ForgeNewYearCalendar.TimeLeft(new DateTime(2026, 12, 31, 23, 59, 30)), Is.EqualTo(TimeSpan.FromSeconds(30)));
    }
}
