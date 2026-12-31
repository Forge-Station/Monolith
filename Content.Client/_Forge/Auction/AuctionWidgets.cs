using System.Numerics;
using Content.Shared._NF.Bank;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;

namespace Content.Client._Forge.Auction;

/// <summary>
/// Colours and small building blocks of the auction window.
/// </summary>
public static class AuctionWidgets
{
    public static readonly Color PageColor = Color.FromHex("#141418");
    public static readonly Color PanelColor = Color.FromHex("#1C1C22");
    public static readonly Color CardColor = Color.FromHex("#24242C");
    public static readonly Color CardHoverBorder = Color.FromHex("#3A3A46");
    public static readonly Color Gold = Color.FromHex("#E8C547");
    public static readonly Color Muted = Color.FromHex("#9A9AA6");
    public static readonly Color Green = Color.FromHex("#5CB85C");
    public static readonly Color Blue = Color.FromHex("#4FA3E0");
    public static readonly Color Orange = Color.FromHex("#F0AD4E");
    public static readonly Color Red = Color.FromHex("#D9534F");

    public static string Money(long amount) => BankSystemExtensions.ToSpesoString(amount);

    public static StyleBoxFlat Box(Color background, Color? border = null, float borderThickness = 1f, float padding = 0f)
    {
        var box = new StyleBoxFlat { BackgroundColor = background };
        if (border is { } color)
        {
            box.BorderColor = color;
            box.BorderThickness = new Thickness(borderThickness);
        }

        if (padding > 0)
            box.SetContentMarginOverride(StyleBox.Margin.All, padding);

        return box;
    }

    public static PanelContainer Panel(Color background, Color? border = null, float padding = 8f)
    {
        return new PanelContainer { PanelOverride = Box(background, border, 1f, padding) };
    }

    public static Label Text(string text, Color? color = null, string? styleClass = null, bool clip = false)
    {
        var label = new Label { Text = text, ClipText = clip };
        if (color is { } c)
            label.FontColorOverride = c;
        if (styleClass != null)
            label.StyleClasses.Add(styleClass);
        return label;
    }

    /// <summary>A small coloured tag such as "Leading" or "Buyout".</summary>
    public static Control Badge(string text, Color color)
    {
        var panel = new PanelContainer
        {
            PanelOverride = Box(color.WithAlpha(0.18f), color.WithAlpha(0.7f), 1f, 0f),
            Margin = new Thickness(0, 0, 4, 0),
            VerticalAlignment = Control.VAlignment.Center,
        };

        panel.AddChild(new Label
        {
            Text = text,
            FontColorOverride = color,
            StyleClasses = { "LabelSubText" },
            Margin = new Thickness(5, 0),
        });

        return panel;
    }

    public static EntityPrototypeView Icon(IPrototypeManager proto, string? prototype, float size)
    {
        var view = new EntityPrototypeView
        {
            SetSize = new Vector2(size, size),
            Scale = new Vector2(size / 32f, size / 32f),
            VerticalAlignment = Control.VAlignment.Center,
        };

        if (prototype != null && proto.HasIndex<EntityPrototype>(prototype))
            view.SetPrototype(prototype);

        return view;
    }

    /// <summary>A framed icon tile, like an item slot.</summary>
    public static Control IconTile(IPrototypeManager proto, string? prototype, float size)
    {
        var frame = new PanelContainer
        {
            PanelOverride = Box(PageColor, CardHoverBorder, 1f, 2f),
            VerticalAlignment = Control.VAlignment.Center,
        };
        frame.AddChild(Icon(proto, prototype, size));
        return frame;
    }

    /// <summary>Remaining time as a thin bar: green, then orange, then red.</summary>
    public static ProgressBar TimeBar(TimeSpan left, TimeSpan total, float height = 4f)
    {
        var fraction = total > TimeSpan.Zero ? (float) Math.Clamp(left.TotalSeconds / total.TotalSeconds, 0, 1) : 0f;
        var color = fraction > 0.5f ? Green : fraction > 0.15f ? Orange : Red;

        return new ProgressBar
        {
            MinValue = 0,
            MaxValue = 1,
            Value = fraction,
            MinHeight = height,
            HorizontalExpand = true,
            BackgroundStyleBoxOverride = Box(PageColor),
            ForegroundStyleBoxOverride = Box(color),
        };
    }

    public static Color TimeColor(TimeSpan left, TimeSpan total)
    {
        var fraction = total > TimeSpan.Zero ? left.TotalSeconds / total.TotalSeconds : 0;
        return fraction > 0.5 ? Green : fraction > 0.15 ? Orange : Red;
    }

    public static string Duration(TimeSpan time)
    {
        if (time.TotalHours >= 1)
            return Loc.GetString("forge-auction-time-hours", ("hours", (int) time.TotalHours), ("minutes", time.Minutes));

        if (time.TotalMinutes >= 1)
            return Loc.GetString("forge-auction-time-minutes", ("minutes", (int) Math.Ceiling(time.TotalMinutes)));

        return Loc.GetString("forge-auction-time-seconds", ("seconds", Math.Max(0, (int) time.TotalSeconds)));
    }

    public static string ItemText(string name, int count) => count > 1 ? $"{name} ×{count}" : name;

    public static string Percent(float share) => $"{share * 100f:0.#}%";
}
