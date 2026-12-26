using System.Numerics;
using Content.Client.UserInterface.Controls;
using Content.Shared._Forge.SlotStorage;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;
using static Robust.Client.UserInterface.Controls.BoxContainer;

namespace Content.Client._Forge.SlotStorage;

/// <summary>
/// One row per slot: the item's picture, its name and count, and a button to take it.
/// Empty slots are listed too, so it is plain how much room is left.
/// </summary>
public sealed class SlotStorageWindow : FancyWindow
{
    [Dependency] private IEntityManager _entities = default!;

    public event Action? OnInsert;
    public event Action<NetEntity>? OnTake;
    public event Action<NetEntity>? OnRead;

    private readonly Label _summary;
    private readonly BoxContainer _rows;
    private readonly Button _insert;

    public SlotStorageWindow()
    {
        IoCManager.InjectDependencies(this);

        Title = Loc.GetString("slot-storage-title");
        MinSize = new Vector2(380, 220);
        SetSize = new Vector2(420, 360);

        var root = new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            Margin = new Thickness(8),
            SeparationOverride = 6,
            VerticalExpand = true,
        };

        _summary = new Label();
        root.AddChild(_summary);

        _rows = new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            SeparationOverride = 2,
            HorizontalExpand = true,
        };
        root.AddChild(new ScrollContainer
        {
            HScrollEnabled = false,
            VerticalExpand = true,
            Children = { _rows },
        });

        _insert = new Button
        {
            Text = Loc.GetString("slot-storage-insert"),
            HorizontalExpand = true,
        };
        _insert.OnPressed += _ => OnInsert?.Invoke();
        root.AddChild(_insert);

        ContentsContainer.AddChild(root);
    }

    public void Populate(SlotStorageBoundUiState state)
    {
        var used = state.Entries.Count;
        _summary.Text = Loc.GetString("slot-storage-summary", ("used", used), ("slots", state.Slots));
        if (used > state.Slots)
            _summary.Text += " " + Loc.GetString("slot-storage-over");

        _insert.Disabled = state.Locked || used >= state.Slots;
        _insert.ToolTip = state.Locked ? Loc.GetString("slot-storage-locked") : null;

        _rows.RemoveAllChildren();
        foreach (var entry in state.Entries)
            _rows.AddChild(MakeRow(entry, state.Locked));

        for (var i = used; i < state.Slots; i++)
            _rows.AddChild(MakeEmptyRow());
    }

    private Control MakeRow(SlotStorageEntry entry, bool locked)
    {
        var row = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            SeparationOverride = 6,
            HorizontalExpand = true,
        };

        row.AddChild(MakeIcon(entry));

        var name = entry.Count > 1
            ? Loc.GetString("slot-storage-entry-count", ("name", entry.Name), ("count", entry.Count))
            : entry.Name;
        row.AddChild(new Label
        {
            Text = name,
            HorizontalExpand = true,
            ClipText = true,
            VerticalAlignment = VAlignment.Center,
        });

        if (entry.Readable)
        {
            var read = new Button { Text = Loc.GetString("slot-storage-read") };
            read.OnPressed += _ => OnRead?.Invoke(entry.Item);
            row.AddChild(read);
        }

        var take = new Button
        {
            Text = Loc.GetString("slot-storage-take"),
            Disabled = locked,
        };
        take.OnPressed += _ => OnTake?.Invoke(entry.Item);
        row.AddChild(take);

        return new PanelContainer
        {
            StyleClasses = { "BackgroundDark" },
            Children = { row },
        };
    }

    private Control MakeIcon(SlotStorageEntry entry)
    {
        var size = new Vector2(32, 32);
        if (_entities.TryGetEntity(entry.Item, out var uid))
        {
            var view = new SpriteView { SetSize = size, OverrideDirection = Direction.South };
            view.SetEntity(uid);
            return view;
        }

        var proto = new EntityPrototypeView { SetSize = size };
        if (entry.Prototype != null)
            proto.SetPrototype(new EntProtoId(entry.Prototype));
        return proto;
    }

    private static Control MakeEmptyRow()
    {
        return new PanelContainer
        {
            StyleClasses = { "BackgroundDark" },
            Children =
            {
                new Label
                {
                    Text = Loc.GetString("slot-storage-empty-slot"),
                    FontColorOverride = Color.Gray,
                    Margin = new Thickness(38, 8, 0, 8),
                },
            },
        };
    }
}
