using System.Linq;
using System.Numerics;
using Content.Client._Forge.UserInterface;
using Content.Client._WF.Loadouts;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._Forge.Loadouts;

/// <summary>Colours shared by the Forge loadout controls, taken from the palette of the current UI skin.</summary>
public static class ForgeLoadoutColors
{
    public static Color Panel => ForgePanelPalette.Current.Panel;
    public static Color Cell => ForgePanelPalette.Current.Cell;
    public static Color CellHover => ForgePanelPalette.Current.CellHover;
    public static Color Bar => ForgePanelPalette.Current.Bar;
    public static Color Border => ForgePanelPalette.Current.Border;
    public static Color Accent => ForgePanelPalette.Current.Accent;
    public static Color AccentFill => ForgePanelPalette.Current.AccentFill;
    public static Color Danger => ForgePanelPalette.Current.Danger;
    public static Color Caution => ForgePanelPalette.Current.Caution;
    public static Color Muted => ForgePanelPalette.Current.Muted;

    public static StyleBoxFlat Box(Color fill, Color border, float thickness = 1)
    {
        return new StyleBoxFlat
        {
            BackgroundColor = fill,
            BorderColor = border,
            BorderThickness = new Thickness(thickness),
        };
    }
}

/// <summary>Dark panel with corner brackets and a platform under the feet, the backdrop of the character.</summary>
public sealed class ForgeGridPanel : PanelContainer
{

    // A plain array: stackalloc is not allowed in the client sandbox.
    private readonly Vector2[] _ring = new Vector2[34];

    private void DrawEllipse(DrawingHandleScreen handle, Vector2 centre, float rx, float ry, bool filled, Color color)
    {
        var points = _ring;
        points[0] = centre;
        for (var i = 0; i < 33; i++)
        {
            var a = i * MathF.PI * 2f / 32f;
            points[i + 1] = centre + new Vector2(MathF.Cos(a) * rx, MathF.Sin(a) * ry);
        }

        if (filled)
        {
            handle.DrawPrimitives(DrawPrimitiveTopology.TriangleFan, points, color);
            return;
        }

        for (var i = 1; i < 33; i++)
        {
            handle.DrawLine(points[i], points[i + 1], color);
        }
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        // Painted here rather than through a style box, so a skin switch recolours it.
        var area = new UIBox2(0, 0, PixelWidth, PixelHeight);
        handle.DrawRect(area, ForgeLoadoutColors.Panel);
        handle.DrawRect(area, ForgeLoadoutColors.Border, false);

        // A monitor look instead of a grid: faint scan lines across the glass and a vignette darkening the edges.
        var scan = Color.White.WithAlpha(0.022f);
        var step = 3f * UIScale;
        for (var y = step; y < PixelHeight; y += step * 2)
        {
            handle.DrawLine(new Vector2(0, y), new Vector2(PixelWidth, y), scan);
        }

        for (var i = 0; i < 12; i++)
        {
            var inset = i * 3f * UIScale;
            var shade = Color.Black.WithAlpha(0.38f * (1f - i / 12f));
            handle.DrawRect(new UIBox2(inset, inset, PixelWidth - inset, PixelHeight - inset), shade, false);
        }

        // Corner brackets in the accent colour frame the character.
        const float arm = 14f;
        var accent = ForgeLoadoutColors.Accent;
        float w = PixelWidth, h = PixelHeight;
        handle.DrawLine(new Vector2(0, 0), new Vector2(arm, 0), accent);
        handle.DrawLine(new Vector2(0, 0), new Vector2(0, arm), accent);
        handle.DrawLine(new Vector2(w, 0), new Vector2(w - arm, 0), accent);
        handle.DrawLine(new Vector2(w, 0), new Vector2(w, arm), accent);
        handle.DrawLine(new Vector2(0, h), new Vector2(arm, h), accent);
        handle.DrawLine(new Vector2(0, h), new Vector2(0, h - arm), accent);
        handle.DrawLine(new Vector2(w, h), new Vector2(w - arm, h), accent);
        handle.DrawLine(new Vector2(w, h), new Vector2(w, h - arm), accent);
    }
}

/// <summary>
/// One equipment slot around the character: a small cell with the icon of what is picked (the stock inventory
/// silhouette when nothing is) and the name of the slot under it. Lit while its group is the open one.
/// </summary>
public sealed class ForgeLoadoutSlot : ContainerButton
{
    public const float CellSize = 48;
    public const float SlotWidth = 116;

    /// <summary>Splits a slot name into at most two short lines at word boundaries, so long names are not cut off.</summary>
    public static string Wrap(string text, int perLine = 14)
    {
        if (text.Length <= perLine)
            return text;

        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var first = string.Empty;
        var i = 0;
        while (i < words.Length && (first.Length == 0 || first.Length + 1 + words[i].Length <= perLine))
        {
            first = first.Length == 0 ? words[i] : first + " " + words[i];
            i++;
        }

        var second = string.Join(' ', words.Skip(i));
        if (second.Length > perLine)
            second = second[..(perLine - 1)] + "…";

        return second.Length == 0 ? first : first + "\n" + second;
    }

    private readonly ForgeCell _panel;

    /// <summary>The cell the leader line is drawn from.</summary>
    public Control Cell => _panel;

    /// <summary>Colour of the leader line: lit while open or picked, red when it needs attention.</summary>
    public Color LinkColor => _open ? ForgeLoadoutColors.Accent
        : Group.UnaffordableCount > 0 || Group.NeedsPick ? ForgeLoadoutColors.Danger
        : Group.Picks.Count > 0 ? ForgeLoadoutColors.Accent.WithAlpha(0.6f)
        : ForgeLoadoutColors.Border;
    private readonly LoadoutIconView _icon;
    private readonly TextureRect _placeholder;
    private readonly Label _title;
    private bool _open;

    public new readonly LoadoutGroupView Group;

    public ForgeLoadoutSlot(LoadoutGroupView group, LoadoutIconCache icons, string? kind = null)
    {
        Group = group;
        MinWidth = SlotWidth;

        _panel = new ForgeCell
        {
            SetSize = new Vector2(CellSize, CellSize),
            HorizontalAlignment = HAlignment.Center,
        };

        _icon = new LoadoutIconView(icons, 36, 1)
        {
            HorizontalAlignment = HAlignment.Center,
            VerticalAlignment = VAlignment.Center,
        };
        _placeholder = new TextureRect
        {
            Texture = SlotTexture(kind),
            Stretch = TextureRect.StretchMode.KeepCentered,
            Modulate = Color.FromHex("#a9bcc1"),
            MouseFilter = MouseFilterMode.Ignore,
        };
        _panel.AddChild(_placeholder);
        _panel.AddChild(_icon);

        _title = new Label
        {
            Text = Wrap(group.Label),
            MinHeight = 30,
            ClipText = false,
            Align = Label.AlignMode.Center,
            ModulateSelfOverride = ForgeLoadoutColors.Muted,
            StyleClasses = { "LabelSubText" },
        };

        AddChild(new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 2,
            Children = { _panel, _title },
        });

        OnMouseEntered += _ => Paint();
        OnMouseExited += _ => Paint();
    }

    /// <summary>Stock inventory texture of an equipment slot (the same files the in-game inventory uses).</summary>
    public static Texture? SlotTexture(string? kind)
    {
        var name = kind switch
        {
            null => null,
            "jumpsuit" => "uniform",
            "outerClothing" => "suit",
            "eyes" => "glasses",
            "pocket1" or "pocket2" => "pocket",
            "suitstorage" => "suit_storage",
            "helmetcover" => "helmet_cover",
            "helmetattachment" => "helmet_attachment",
            "leftarmband" => "armband_left",
            "rightarmband" => "armband_right",
            _ => kind,
        };

        if (name == null)
            return null;

        var cache = IoCManager.Resolve<IResourceCache>();
        return cache.TryGetResource<TextureResource>($"/Textures/Interface/Default/Slots/{name}.png", out var res)
            ? res.Texture
            : null;
    }

    public void SetOpen(bool open)
    {
        _open = open;
        Paint();
    }

    /// <summary>Re-reads the picks of the group.</summary>
    public void Refresh()
    {
        var first = Group.Picks.FirstOrDefault(e => e.Icon != null);
        _icon.SetPrototype(first?.Icon);

        // An empty slot shows the stock inventory silhouette of its equipment slot, as the in-game inventory does.
        var showIcon = first?.Icon != null || _placeholder.Texture == null;
        _icon.Visible = showIcon;
        _placeholder.Visible = !showIcon;

        ToolTip = string.Join('\n', Group.Picks.Select(e => e.Name).Prepend(Group.Label));
        Paint();
    }

    private void Paint()
    {
        var border = ForgeLoadoutColors.Border;
        var fill = DrawMode == DrawModeEnum.Hover ? ForgeLoadoutColors.CellHover : ForgeLoadoutColors.Cell;

        if (Group.UnaffordableCount > 0 || Group.NeedsPick)
            border = ForgeLoadoutColors.Danger;
        else if (Group.Stale > 0)
            border = ForgeLoadoutColors.Caution;

        if (_open)
        {
            border = ForgeLoadoutColors.Accent;
            fill = ForgeLoadoutColors.AccentFill;
        }

        _panel.Fill = fill;
        _panel.Line = border;
        _panel.Thickness = _open ? 2 : 1;
        _panel.Marked = _open;
    }
}

/// <summary>A body slot the role has no loadout group for: the dimmed stock silhouette and the slot's name, nothing to press.</summary>
public sealed class ForgeLoadoutEmptySlot : BoxContainer
{
    public Control Cell { get; }

    public ForgeLoadoutEmptySlot(string kind)
    {
        Orientation = LayoutOrientation.Vertical;
        SeparationOverride = 2;
        MinWidth = ForgeLoadoutSlot.SlotWidth;
        Modulate = new Color(1f, 1f, 1f, 0.75f);

        var panel = new ForgeCell
        {
            SetSize = new Vector2(ForgeLoadoutSlot.CellSize, ForgeLoadoutSlot.CellSize),
            HorizontalAlignment = HAlignment.Center,
        };
        Cell = panel;
        panel.AddChild(new TextureRect
        {
            Texture = ForgeLoadoutSlot.SlotTexture(kind),
            Stretch = TextureRect.StretchMode.KeepCentered,
            Modulate = Color.FromHex("#a9bcc1"),
        });

        AddChild(panel);
        AddChild(new Label
        {
            Text = ForgeLoadoutSlot.Wrap(Loc.GetString($"forge-loadout-slot-name-{kind}")),
            MinHeight = 30,
            ClipText = false,
            Align = Label.AlignMode.Center,
            ModulateSelfOverride = ForgeLoadoutColors.Muted,
            StyleClasses = { "LabelSubText" },
        });
    }
}
