using System.Numerics;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;
using Robust.Shared.Utility;

namespace Content.Client._Forge.PlanetExpeditions;

/// <summary>A small pilot's hint: a few lines on what to do next, and a button to put it away.</summary>
public sealed class ForgePlanetHintWindow : DefaultWindow
{
    public event Action? OnDisableAll;

    public ForgePlanetHintWindow(string heading, string body)
    {
        Title = Loc.GetString("forge-planet-hint-title");
        MinSize = new Vector2(420, 0);
        Resizable = false;

        var text = new RichTextLabel { HorizontalExpand = true };
        text.SetMessage(FormattedMessage.FromMarkupPermissive($"[bold]{heading}[/bold]\n\n{body}"));

        var ok = new Button { Text = Loc.GetString("forge-planet-hint-ok"), HorizontalExpand = true };
        ok.OnPressed += _ => Close();

        var off = new Button { Text = Loc.GetString("forge-planet-hint-disable") };
        off.OnPressed += _ =>
        {
            OnDisableAll?.Invoke();
            Close();
        };

        var buttons = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            SeparationOverride = 6,
            Margin = new Thickness(0, 8, 0, 0),
        };
        buttons.AddChild(ok);
        buttons.AddChild(off);

        var root = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            Margin = new Thickness(6),
        };
        root.AddChild(text);
        root.AddChild(buttons);
        Contents.AddChild(root);
    }
}
