using Content.Client._WG.Stylesheets;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Timing;

namespace Content.Client._Forge.NewYear;

/// <summary>The line under the lobby title: a countdown to midnight on the player's clock, then the greeting.</summary>
public sealed class ForgeNewYearGreeting : ForgeNewYearControl
{
    private readonly Label _label = new() { FontColorOverride = ForgeNewYearSkin.Skin.Accent };
    private DateTime _shown;

    public ForgeNewYearGreeting()
    {
        _label.AddStyleClass(StyleWolfgate.StyleClassLobbyStatus);
        AddChild(_label);
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        // Setting a label's text costs a layout pass, so only once a second.
        var now = DateTime.Now;
        if (now.Second == _shown.Second && now - _shown < TimeSpan.FromSeconds(1))
            return;

        _shown = now;
        var text = GetText(now);
        if (_label.Text != text)
            _label.Text = text;
    }

    private static string GetText(DateTime now)
    {
        switch (ForgeNewYearCalendar.GetStage(now))
        {
            case ForgeNewYearStage.Days:
                return Loc.GetString("forge-new-year-days", ("days", ForgeNewYearCalendar.DaysLeft(now)));
            case ForgeNewYearStage.Clock:
                var left = ForgeNewYearCalendar.TimeLeft(now);
                return Loc.GetString("forge-new-year-clock", ("time", $"{left.Hours:D2}:{left.Minutes:D2}:{left.Seconds:D2}"));
            case ForgeNewYearStage.Greeting:
                // As text: Fluent would group the digits of a number.
                return Loc.GetString("forge-new-year-greeting", ("year", now.Year.ToString()));
            default:
                return Loc.GetString("forge-new-year-holidays");
        }
    }
}
