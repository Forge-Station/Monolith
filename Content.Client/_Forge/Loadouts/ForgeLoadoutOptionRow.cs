using Content.Client._WF.Loadouts;
using Content.Shared._NF.Bank;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._Forge.Loadouts;

/// <summary>One choice of the open group in the right column: price chip, name and icon. Lit while picked.</summary>
public sealed class ForgeLoadoutOptionRow : ContainerButton
{
    public const float RowHeight = 40;

    private readonly PanelContainer _panel;
    private readonly LoadoutIconView _icon;
    private readonly Label _price;
    private readonly Label _name;
    private readonly Label _note;

    /// <summary>The loadout this row picks; null on the "Nothing" row.</summary>
    public readonly LoadoutEntry? Entry;

    /// <summary>The group the "Nothing" row clears.</summary>
    public readonly LoadoutGroupView? NothingFor;

    /// <summary>The cursor came onto or left the row.</summary>
    public event Action<ForgeLoadoutOptionRow>? OnHovered;
    public event Action<ForgeLoadoutOptionRow>? OnUnhovered;

    public ForgeLoadoutOptionRow(LoadoutEntry? entry, LoadoutGroupView? nothingFor, LoadoutIconCache icons)
    {
        Entry = entry;
        NothingFor = nothingFor;
        SetHeight = RowHeight;
        RectClipContent = true;

        _panel = new PanelContainer();
        _icon = new LoadoutIconView(icons, 32, 1);
        _price = new Label
        {
            MinWidth = 56,
            Align = Label.AlignMode.Center,
            VerticalAlignment = VAlignment.Center,
        };
        _name = new Label
        {
            ClipText = true,
            HorizontalExpand = true,
            VerticalAlignment = VAlignment.Center,
        };
        _note = new Label
        {
            VerticalAlignment = VAlignment.Center,
            ModulateSelfOverride = ForgeLoadoutColors.Danger,
        };

        _panel.AddChild(new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            SeparationOverride = 6,
            Margin = new Thickness(4, 2),
            Children = { _price, _name, _note, _icon },
        });
        AddChild(_panel);

        if (entry != null)
        {
            _icon.SetPrototype(entry.Icon);
            _name.Text = entry.Name;
        }
        else
        {
            _name.Text = Loc.GetString("forge-loadout-nothing");
        }

        OnMouseEntered += _ =>
        {
            Refresh();
            OnHovered?.Invoke(this);
        };
        OnMouseExited += _ =>
        {
            Refresh();
            OnUnhovered?.Invoke(this);
        };
    }

    /// <summary>Updates the lit state, price and warnings from the entry.</summary>
    public void Refresh()
    {
        var picked = Entry?.Selected ?? NothingFor!.Picks.Count == 0;
        var locked = Entry is { Locked: true, Selected: false };
        var border = ForgeLoadoutColors.Border;
        var fill = DrawMode == DrawModeEnum.Hover && !locked ? ForgeLoadoutColors.CellHover : ForgeLoadoutColors.Cell;

        if (picked)
        {
            border = ForgeLoadoutColors.Accent;
            fill = ForgeLoadoutColors.AccentFill;
        }

        if (Entry is { Unaffordable: true })
            border = ForgeLoadoutColors.Danger;

        _panel.PanelOverride = ForgeLoadoutColors.Box(fill, border);
        Disabled = locked;
        Modulate = locked ? LoadoutTones.Dimmed : Color.White;
        _icon.Modulate = Modulate;

        if (Entry == null)
        {
            _price.Text = string.Empty;
            _note.Text = string.Empty;
            ToolTip = null;
            return;
        }

        _price.Text = BankSystemExtensions.ToSpesoString(Entry.Price);
        _price.ModulateSelfOverride = Entry.Unaffordable ? ForgeLoadoutColors.Danger : ForgeLoadoutColors.Muted;
        _note.Text = Entry.Locked
            ? Loc.GetString("forge-loadout-locked")
            : Entry.Unaffordable ? Loc.GetString("forge-loadout-unaffordable") : string.Empty;

        ToolTip = Entry.Locked && Entry.Reason != null
            ? $"{Entry.Name}\n{Entry.Reason}"
            : string.IsNullOrEmpty(Entry.Description) ? Entry.Name : $"{Entry.Name}\n{Entry.Description}";
    }
}
