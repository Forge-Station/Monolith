using System.Linq;
using Content.Client._WF.Loadouts;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._Forge.Loadouts;

/// <summary>
/// One loadout group in the inventory column: a header with an arrow, the group's name with what is picked and
/// an icon, and, while open, the choices as rows and the group's limits under them.
/// </summary>
public sealed class ForgeLoadoutSection : BoxContainer
{
    private readonly LoadoutIconCache _icons;
    private readonly PanelContainer _headerPanel = new();
    private readonly ContainerButton _header = new() { MinHeight = 40 };
    private readonly Label _arrow = new() { MinWidth = 22, Align = Label.AlignMode.Center, VerticalAlignment = VAlignment.Center };
    private readonly Label _name = new() { ClipText = true, HorizontalExpand = true, VerticalAlignment = VAlignment.Center };
    private readonly LoadoutIconView _icon;
    private readonly Label _price = new() { VerticalAlignment = VAlignment.Center, ModulateSelfOverride = ForgeLoadoutColors.Muted };
    private readonly BoxContainer _body = new()
    {
        Orientation = LayoutOrientation.Vertical,
        SeparationOverride = 3,
        Margin = new Thickness(14, 4, 0, 4),
        Visible = false,
    };

    private bool _open;
    private bool _built;

    public readonly LoadoutGroupView Group;
    public readonly List<ForgeLoadoutOptionRow> Rows = new();

    /// <summary>The header was pressed.</summary>
    public event Action? OnToggle;

    /// <summary>A choice row was pressed.</summary>
    public event Action<ForgeLoadoutOptionRow>? OnRowPressed;
    public event Action<ForgeLoadoutOptionRow>? OnRowHovered;
    public event Action<ForgeLoadoutOptionRow>? OnRowUnhovered;

    /// <summary>The "reset group" button was pressed.</summary>
    public event Action? OnReset;

    public ForgeLoadoutSection(LoadoutGroupView group, LoadoutIconCache icons)
    {
        Group = group;
        _icons = icons;
        Orientation = LayoutOrientation.Vertical;
        HorizontalExpand = true;

        _icon = new LoadoutIconView(icons, 28, 1) { VerticalAlignment = VAlignment.Center };
        _headerPanel.AddChild(new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            SeparationOverride = 6,
            Margin = new Thickness(6, 2),
            Children = { _arrow, _name, _price, _icon },
        });
        _header.AddChild(_headerPanel);
        _header.OnPressed += _ => OnToggle?.Invoke();
        _header.OnMouseEntered += _ => Paint();
        _header.OnMouseExited += _ => Paint();

        AddChild(_header);
        AddChild(_body);
    }

    public void SetOpen(bool open)
    {
        _open = open;

        if (open && !_built)
            Build();

        _body.Visible = open;
        Refresh();
    }

    private void Build()
    {
        _built = true;

        if (Group.HasNothingTile)
            AddRow(new ForgeLoadoutOptionRow(null, Group, _icons));

        foreach (var entry in Group.Entries)
        {
            AddRow(new ForgeLoadoutOptionRow(entry, null, _icons));
        }

        _body.AddChild(new Label
        {
            Text = Loc.GetString("forge-loadout-limits"),
            ModulateSelfOverride = ForgeLoadoutColors.Muted,
            Margin = new Thickness(0, 6, 0, 0),
        });
        _body.AddChild(new Label
        {
            Text = Loc.GetString("forge-loadout-limit-min", ("min", Group.Min)),
            ModulateSelfOverride = ForgeLoadoutColors.Muted,
            StyleClasses = { "LabelSubText" },
        });
        _body.AddChild(new Label
        {
            Text = Loc.GetString("forge-loadout-limit-max", ("max", Group.Max)),
            ModulateSelfOverride = ForgeLoadoutColors.Muted,
            StyleClasses = { "LabelSubText" },
        });

        var reset = new Button
        {
            Text = Loc.GetString("forge-loadout-reset-group"),
            HorizontalAlignment = HAlignment.Left,
            Margin = new Thickness(0, 6, 0, 0),
        };
        reset.OnPressed += _ => OnReset?.Invoke();
        _body.AddChild(reset);
    }

    private void AddRow(ForgeLoadoutOptionRow row)
    {
        row.OnPressed += _ => OnRowPressed?.Invoke(row);
        row.OnHovered += r => OnRowHovered?.Invoke(r);
        row.OnUnhovered += r => OnRowUnhovered?.Invoke(r);
        Rows.Add(row);
        _body.AddChild(row);
    }

    /// <summary>Re-reads the picks of the group.</summary>
    public void Refresh()
    {
        var picks = Group.Picks.Count;
        _name.Text = picks > 0
            ? Loc.GetString("forge-loadout-section-picked", ("name", Group.Label), ("count", picks))
            : Group.Label;
        _icon.SetPrototype(Group.Picks.FirstOrDefault(e => e.Icon != null)?.Icon);
        _arrow.Text = _open ? "▼" : "▶";

        var total = Group.Picks.Sum(e => e.Price);
        _price.Text = total > 0 ? Content.Shared._NF.Bank.BankSystemExtensions.ToSpesoString(total) : string.Empty;
        _price.Visible = total > 0;

        foreach (var row in Rows)
        {
            row.Refresh();
        }

        Paint();
    }

    private void Paint()
    {
        var border = ForgeLoadoutColors.Border;
        var fill = _header.DrawMode == BaseButton.DrawModeEnum.Hover ? ForgeLoadoutColors.CellHover : ForgeLoadoutColors.Cell;

        if (Group.UnaffordableCount > 0 || Group.NeedsPick)
            border = ForgeLoadoutColors.Danger;

        if (_open)
        {
            border = ForgeLoadoutColors.Accent;
            fill = ForgeLoadoutColors.AccentFill;
        }

        _headerPanel.PanelOverride = ForgeLoadoutColors.Box(fill, border);
    }
}
