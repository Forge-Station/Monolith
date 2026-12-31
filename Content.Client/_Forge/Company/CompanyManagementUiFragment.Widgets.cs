using System.Numerics;
using Content.Shared._Forge.Company;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using static Robust.Client.UserInterface.Controls.BoxContainer;

namespace Content.Client._Forge.Company;

/// <summary>
/// Small building blocks shared by the tabs: stat tiles, coloured rows, progress bars, amount chips.
/// Colours come from the palette so every theme stays readable.
/// </summary>
public sealed partial class CompanyManagementUiFragment
{
    private static readonly Color GoldColor = Color.FromHex("#d9b44a");
    private static readonly Color OnlineColor = Color.FromHex("#5dba8c");

    /// <summary>A tile with a big value and a small caption under it.</summary>
    private Control StatTile(string caption, string value, Color? accent = null, string? tooltip = null)
    {
        var body = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 0, HorizontalExpand = true };
        body.AddChild(new Label
        {
            Text = value,
            StyleClasses = { "LabelHeading" },
            FontColorOverride = accent ?? _styles.Theme.Heading,
        });
        body.AddChild(new Label
        {
            Text = caption,
            FontColorOverride = _styles.Theme.SubText,
        });

        var row = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 8 };
        row.AddChild(new PanelContainer
        {
            MinSize = new Vector2(3, 0),
            VerticalExpand = true,
            PanelOverride = _styles.MakePanelBox(accent ?? _styles.Theme.Divider, accent ?? _styles.Theme.Divider, 0, new Thickness(0)),
        });
        row.AddChild(body);

        var tile = new PanelContainer
        {
            HorizontalExpand = true,
            MinWidth = 110,
            PanelOverride = _styles.MakePanelBox(_styles.Theme.CardBackground, _styles.Theme.CardBorder, 1, new Thickness(6, 5, 8, 5)),
            ToolTip = tooltip,
        };
        tile.AddChild(row);
        return tile;
    }

    /// <summary>A row with a coloured stripe on the left, a body, and optionally a button on the right.</summary>
    private Control StripeRow(Color stripe, Control body, Control? trailing = null)
    {
        var row = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 8 };
        row.AddChild(new PanelContainer
        {
            MinSize = new Vector2(3, 0),
            VerticalExpand = true,
            PanelOverride = _styles.MakePanelBox(stripe, stripe, 0, new Thickness(0)),
        });
        body.HorizontalExpand = true;
        body.VerticalAlignment = VAlignment.Center;
        row.AddChild(body);
        if (trailing != null)
        {
            trailing.VerticalAlignment = VAlignment.Center;
            row.AddChild(trailing);
        }

        var panel = new PanelContainer
        {
            HorizontalExpand = true,
            Margin = new Thickness(0, 0, 0, 3),
            PanelOverride = _styles.MakePanelBox(_styles.Theme.EntryBackground, _styles.Theme.EntryBorder, 1, new Thickness(4, 4, 6, 4)),
        };
        panel.AddChild(row);
        return panel;
    }

    private Control Progress(double value, double max, Color? fill = null)
    {
        var bar = new ProgressBar
        {
            MinValue = 0,
            MaxValue = (float) Math.Max(1, max),
            Value = (float) Math.Clamp(value, 0, Math.Max(1, max)),
            MinHeight = 8,
            HorizontalExpand = true,
            Margin = new Thickness(0, 2, 0, 2),
            BackgroundStyleBoxOverride = _styles.MakePanelBox(_styles.Theme.LineEditBackground, _styles.Theme.EntryBorder, 1, new Thickness(0)),
            ForegroundStyleBoxOverride = _styles.MakePanelBox(fill ?? _styles.Theme.TabActive, fill ?? _styles.Theme.TabActive, 0, new Thickness(0)),
        };
        return bar;
    }

    /// <summary>Quick sums that fill an amount field.</summary>
    private Control AmountChips(string draftKey, params (string Label, long Value)[] chips)
    {
        var row = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 4 };
        foreach (var (label, value) in chips)
        {
            if (value <= 0)
                continue;

            var chip = _styles.MakeButton(label);
            chip.HorizontalExpand = true;
            chip.ToolTip = Money(value);
            var amount = value.ToString();
            chip.OnPressed += _ =>
            {
                _drafts[draftKey] = amount;
                if (_draftEdits.TryGetValue(draftKey, out var edit) && !edit.Disposed)
                    edit.Text = amount;
            };
            row.AddChild(chip);
        }

        return row;
    }

    private Control MemberDot(bool online)
    {
        return new Label
        {
            Text = "●",
            FontColorOverride = online ? OnlineColor : _styles.Theme.SubText.WithAlpha(0.5f),
            VerticalAlignment = VAlignment.Center,
            ToolTip = Loc.GetString(online ? "company-ui-online" : "company-ui-offline"),
        };
    }

    private Control CompanyEmblem(string? iconId, Color color, int size)
    {
        var frame = new PanelContainer
        {
            SetSize = new Vector2(size, size),
            VerticalAlignment = VAlignment.Center,
            PanelOverride = _styles.MakePanelBox(color.WithAlpha(0.18f), color, 2, new Thickness(4)),
        };
        if (TryGetCompanyIcon(iconId, out var tex))
        {
            frame.AddChild(new TextureRect
            {
                Texture = tex,
                Stretch = TextureRect.StretchMode.KeepAspectCentered,
                HorizontalExpand = true,
                VerticalExpand = true,
            });
        }

        return frame;
    }

    /// <summary>
    /// A button for one of several modes. The current one is outlined in the accent colour and stays clickable-looking,
    /// instead of greying out as if it were unavailable.
    /// </summary>
    private Button ModeButton(string text, bool active, Action select)
    {
        var button = _styles.MakeButton(text);
        // Palettes differ in which of TabActive/Text is brighter, so contrast comes from the outline and the dimmed rest.
        if (active)
        {
            button.StyleBoxOverride = _styles.MakePanelBox(_styles.Theme.CardBackground, _styles.Theme.Heading, 1, new Thickness(8, 3, 8, 3));
            button.Label.FontColorOverride = _styles.Theme.Heading;
        }
        else
        {
            button.Label.FontColorOverride = _styles.Theme.SubText;
        }

        button.OnPressed += _ =>
        {
            if (!active)
                select();
        };
        return button;
    }

    private void GoToTab(int tab)
    {
        Tabs.CurrentTab = tab;
    }

    private Button GoButton(int tab)
    {
        var button = _styles.MakeButton(Loc.GetString("company-ui-open"));
        button.OnPressed += _ => GoToTab(tab);
        return button;
    }

    /// <summary>One log entry: coloured stripe, kind, text, who and when.</summary>
    private Control BuildLogRow(CompanyLogData log)
    {
        var color = CompanyLogFormatter.CategoryColor(log.LogType);
        var body = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 0 };

        var head = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 8 };
        head.AddChild(new Label { Text = _logFormatter.Title(log.LogType), FontColorOverride = color });
        var meta = CompanyLogFormatter.Time(log.Timestamp);
        if (!string.IsNullOrWhiteSpace(log.ActorName))
            meta = string.IsNullOrEmpty(meta) ? log.ActorName : $"{log.ActorName} · {meta}";
        head.AddChild(new Label
        {
            Text = meta,
            FontColorOverride = _styles.Theme.SubText,
            HorizontalExpand = true,
            Align = Label.AlignMode.Right,
        });
        body.AddChild(head);
        body.AddChild(_styles.MakeText(_logFormatter.Message(log)));

        return StripeRow(color, body);
    }
}
