using System.Linq;
using System.Numerics;
using Content.Client.UserInterface.Controls;
using Content.Shared._Forge.ShipWorkshop;
using Content.Shared._NF.Bank;
using Content.Shared._NF.Shipyard.Prototypes;
using Content.Shared.Materials;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using static Robust.Client.UserInterface.Controls.BoxContainer;

namespace Content.Client._Forge.ShipWorkshop;

public sealed class ShipWorkshopWindow : DefaultWindow
{
    private const int PaletteColumns = 5;

    private static readonly Color PanelColor = Color.FromHex("#1b1e26");
    private static readonly Color CardColor = Color.FromHex("#252a35");

    private readonly IPrototypeManager _prototype;
    private readonly ShipPartVisuals _visuals;
    private readonly ShipDesignCanvas _canvas;

    // Design tab.
    private readonly TextureRect _brushIcon = new()
    {
        SetSize = new Vector2(32, 32),
        Stretch = TextureRect.StretchMode.KeepAspectCentered,
        CanShrink = true,
        Margin = new Thickness(6, 0, 0, 0),
    };

    private readonly Label _brushLabel = new() { Margin = new Thickness(6, 0) };
    private readonly LineEdit _name = new();
    private readonly RichTextLabel _bill = new();
    private readonly BoxContainer _designs = new() { Orientation = LayoutOrientation.Vertical };
    private readonly ConfirmButton _buildDesign;
    private readonly ITileDefinitionManager _tiles;
    private readonly RichTextLabel _check = new();
    private readonly Dictionary<string, ContainerButton> _paletteButtons = new();
    private readonly List<(Collapsible Section, CollapsibleHeading Heading, CollapsibleBody Body, List<(Control Button, string Name)> Parts)> _sections = new();

    // Ready ships tab.
    private readonly BoxContainer _ships = new() { Orientation = LayoutOrientation.Vertical };
    private readonly LineEdit _shipSearch = new();
    private List<ShipWorkshopBlueprint> _blueprints = new();

    // Construction tab.
    private readonly RichTextLabel _site = new();
    private readonly ProgressBar _progress = new() { MaxValue = 1f, MinHeight = 18, Margin = new Thickness(0, 6) };
    private readonly Button _commission;
    private readonly ConfirmButton _store;
    private readonly Button _retrieve;
    private readonly ConfirmButton _cancel;
    private readonly Label _storageLink = new();
    private readonly RichTextLabel _storage = new();
    private readonly ConfirmButton _withdraw;
    private readonly OptionButton _helpTarget = new();
    private readonly List<Guid?> _helpTargets = new();

    private Dictionary<string, int> _materials = new();
    private bool _building;

    public event Action<ShipDesign>? Save;
    public event Action<string>? Delete;
    public event Action<ShipDesign>? BuildDesign;
    public event Action<string>? BuildBlueprint;
    public event Action<string>? Commission;
    public event Action? Cancel;
    public event Action? Store;
    public event Action? Retrieve;
    public event Action<Guid?>? Help;
    public event Action? Withdraw;
    public event Action? Refresh;

    public ShipWorkshopWindow(IPrototypeManager prototype, ITileDefinitionManager tiles, IResourceCache resources,
        ShipPartVisuals visuals)
    {
        _prototype = prototype;
        _tiles = tiles;
        _visuals = visuals;
        Title = Loc.GetString("ship-workshop-title");
        MinSize = new Vector2(940, 600);
        SetSize = new Vector2(1200, 740);

        _canvas = new ShipDesignCanvas(prototype, resources, visuals) { Margin = new Thickness(0, 4) };
        _buildDesign = new ConfirmButton { Text = Loc.GetString("ship-workshop-build") };
        _commission = new Button { Text = Loc.GetString("ship-workshop-commission"), Disabled = true };
        _store = new ConfirmButton { Text = Loc.GetString("ship-workshop-store"), Disabled = true };
        _retrieve = new Button { Visible = false };
        _withdraw = new ConfirmButton
        {
            Text = Loc.GetString("ship-workshop-withdraw"),
            Margin = new Thickness(0, 8, 0, 0),
        };
        _cancel = new ConfirmButton { Text = Loc.GetString("ship-workshop-cancel"), Disabled = true };

        var tabs = new TabContainer { HorizontalExpand = true, VerticalExpand = true };
        AddTab(tabs, CreateDesignTab(), "ship-workshop-tab-design");
        AddTab(tabs, CreateReadyTab(), "ship-workshop-tab-ready");
        AddTab(tabs, CreateSiteTab(), "ship-workshop-tab-site");
        ContentsContainer.AddChild(tabs);

        _canvas.Changed += UpdateBill;
        _canvas.Changed += UpdateCheck;
        _canvas.Rotated += UpdateBrush;
        _canvas.Picked += part =>
        {
            if (_paletteButtons.TryGetValue(part.ID, out var button))
                button.Pressed = true;
            UpdateBrush();
        };
        UpdateBrush();
        UpdateBill();
        UpdateCheck();
    }

    private static void AddTab(TabContainer tabs, Control tab, string title)
    {
        tabs.AddChild(tab);
        TabContainer.SetTabTitle(tab, Loc.GetString(title));
    }

    private static PanelContainer Panel(Control content, Color color)
    {
        var box = new StyleBoxFlat { BackgroundColor = color };
        box.SetContentMarginOverride(StyleBox.Margin.All, 6);
        var panel = new PanelContainer { PanelOverride = box, Margin = new Thickness(3) };
        panel.AddChild(content);
        return panel;
    }

    private static Label Header(string key)
    {
        return new Label { Text = Loc.GetString(key), StyleClasses = { "LabelKeyText" }, Margin = new Thickness(0, 6, 0, 2) };
    }

    private static BoxContainer Column(int minWidth = 0)
    {
        return new BoxContainer { Orientation = LayoutOrientation.Vertical, MinWidth = minWidth };
    }

    #region Design

    private Control CreateDesignTab()
    {
        var root = new BoxContainer { Orientation = LayoutOrientation.Horizontal };

        // Palette: a searchable list of folding sections of pictures.
        var left = Column(270);
        var search = new LineEdit { PlaceHolder = Loc.GetString("ship-workshop-search") };
        search.OnTextChanged += args => FilterPalette(args.Text);
        left.AddChild(search);

        var palette = Column();
        var group = new ButtonGroup();
        var categories = _prototype.EnumeratePrototypes<ShipPartPrototype>()
            .OrderBy(p => p.Category)
            .ThenBy(p => p.Order)
            .GroupBy(p => p.Category);

        foreach (var category in categories)
        {
            var grid = new GridContainer { Columns = PaletteColumns };
            var buttons = new List<(Control Button, string Name)>();
            foreach (var part in category)
            {
                var name = _visuals.Name(part);
                var button = new ContainerButton
                {
                    ToggleMode = true,
                    Group = group,
                    SetSize = new Vector2(46, 46),
                    ToolTip = name,
                };
                button.AddStyleClass(ContainerButton.StyleClassButton);
                button.AddChild(new TextureRect
                {
                    Texture = _visuals.Texture(part),
                    Stretch = TextureRect.StretchMode.KeepAspectCentered,
                    CanShrink = true,
                });
                button.OnPressed += _ =>
                {
                    _canvas.Brush = part;
                    UpdateBrush();
                };
                grid.AddChild(button);
                buttons.Add((button, name));
                _paletteButtons[part.ID] = button;
            }

            var body = new CollapsibleBody();
            body.AddChild(grid);
            var heading = new CollapsibleHeading(
                Loc.GetString($"ship-workshop-category-{category.Key.ToString().ToLowerInvariant()}"));
            var section = new Collapsible(heading, body);
            palette.AddChild(section);
            _sections.Add((section, heading, body, buttons));
        }

        var scroll = new ScrollContainer { VerticalExpand = true, HScrollEnabled = false };
        scroll.AddChild(palette);
        left.AddChild(scroll);
        root.AddChild(Panel(left, PanelColor));

        // Board.
        var board = Column();
        board.HorizontalExpand = true;
        var tools = new BoxContainer { Orientation = LayoutOrientation.Horizontal };
        var rotate = new Button { Text = Loc.GetString("ship-workshop-rotate") };
        rotate.OnPressed += _ => _canvas.Turn(1);
        var mirror = new CheckBox { Text = Loc.GetString("ship-workshop-mirror"), Margin = new Thickness(6, 0) };
        mirror.OnToggled += args => _canvas.Mirror = args.Pressed;
        var fit = new Button { Text = Loc.GetString("ship-workshop-zoom-reset") };
        fit.OnPressed += _ => _canvas.Fit();
        var clear = new ConfirmButton { Text = Loc.GetString("ship-workshop-clear"), Margin = new Thickness(6, 0) };
        clear.OnPressed += _ => _canvas.Load(Array.Empty<ShipDesignCell>());
        tools.AddChild(rotate);
        tools.AddChild(mirror);
        tools.AddChild(fit);
        tools.AddChild(clear);
        tools.AddChild(_brushIcon);
        tools.AddChild(_brushLabel);
        board.AddChild(tools);
        board.AddChild(CreateToolRow());
        board.AddChild(_canvas);
        var help = new RichTextLabel();
        help.SetMessage(Loc.GetString("ship-workshop-help"));
        board.AddChild(help);
        var boardPanel = Panel(board, PanelColor);
        boardPanel.HorizontalExpand = true;
        root.AddChild(boardPanel);

        // Name, cost and saved designs.
        var right = Column(250);
        right.MaxWidth = 270;
        _name.PlaceHolder = Loc.GetString("ship-workshop-name");
        _name.IsValid = text => text.Length <= ShipDesign.MaxNameLength;
        right.AddChild(_name);

        var save = new Button { Text = Loc.GetString("ship-workshop-save") };
        save.OnPressed += _ => Save?.Invoke(GetDesign());
        right.AddChild(save);
        _buildDesign.OnPressed += _ => BuildDesign?.Invoke(GetDesign());
        right.AddChild(_buildDesign);
        right.AddChild(_bill);

        right.AddChild(Header("ship-workshop-check"));
        var checkScroll = new ScrollContainer { MinHeight = 150, VerticalExpand = true, HScrollEnabled = false };
        checkScroll.AddChild(_check);
        right.AddChild(checkScroll);

        right.AddChild(Header("ship-workshop-designs"));
        var designScroll = new ScrollContainer { VerticalExpand = true, HScrollEnabled = false };
        designScroll.AddChild(_designs);
        right.AddChild(designScroll);
        root.AddChild(Panel(right, PanelColor));

        return root;
    }

    private Control CreateToolRow()
    {
        var row = new BoxContainer { Orientation = LayoutOrientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
        var group = new ButtonGroup();
        foreach (var tool in Enum.GetValues<ShipDesignTool>())
        {
            var button = new Button
            {
                Text = Loc.GetString($"ship-workshop-tool-{tool.ToString().ToLowerInvariant()}"),
                ToggleMode = true,
                Group = group,
                Pressed = tool == ShipDesignTool.Brush,
            };
            button.OnPressed += _ => _canvas.Tool = tool;
            row.AddChild(button);
        }

        var undo = new Button { Text = Loc.GetString("ship-workshop-undo"), Margin = new Thickness(12, 0, 0, 0) };
        undo.OnPressed += _ => _canvas.Undo();
        var redo = new Button { Text = Loc.GetString("ship-workshop-redo") };
        redo.OnPressed += _ => _canvas.Redo();
        row.AddChild(undo);
        row.AddChild(redo);
        return row;
    }

    private void UpdateCheck()
    {
        var report = ShipDesignCheck.Check(_canvas.Cells, _canvas.GridSize, _prototype, _tiles);
        _canvas.Marked = report.Marked;

        if (_canvas.Cells.Count == 0)
        {
            _check.SetMessage(Loc.GetString("ship-workshop-bill-empty"));
            return;
        }

        var lines = report.Errors.Select(line => $"✖ {line}")
            .Concat(report.Warnings.Select(line => $"• {line}"))
            .ToList();
        _check.SetMessage(lines.Count == 0 ? Loc.GetString("ship-workshop-check-ok") : string.Join('\n', lines));
    }

    private void FilterPalette(string text)
    {
        foreach (var (section, heading, body, parts) in _sections)
        {
            var any = false;
            foreach (var (button, name) in parts)
            {
                button.Visible = text.Length == 0 || name.Contains(text, StringComparison.CurrentCultureIgnoreCase);
                any |= button.Visible;
            }

            section.Visible = any;
            if (text.Length == 0)
                continue;

            // A search opens what it found.
            heading.Pressed = true;
            body.Visible = true;
        }
    }

    private ShipDesign GetDesign()
    {
        return new ShipDesign { Name = _name.Text.Trim(), Cells = _canvas.Cells };
    }

    private void UpdateBrush()
    {
        if (_canvas.Brush is not { } brush)
        {
            _brushLabel.Text = Loc.GetString("ship-workshop-no-brush");
            return;
        }

        var arrow = _canvas.Rotation switch
        {
            1 => "→",
            2 => "↑",
            3 => "←",
            _ => "↓",
        };
        _brushIcon.Texture = _visuals.Texture(brush, brush.Rotatable ? _canvas.Rotation : (byte) 0);
        _brushLabel.Text = brush.Rotatable ? $"{_visuals.Name(brush)} {arrow}" : _visuals.Name(brush);
    }

    private string MaterialName(string id)
    {
        return _prototype.TryIndex<MaterialPrototype>(id, out var material) ? Loc.GetString(material.Name) : id;
    }

    /// <summary>What the drawing costs against what the player has loaded, in sheets.</summary>
    private void UpdateBill()
    {
        var bill = new Dictionary<string, int>();
        foreach (var cell in _canvas.Cells)
        {
            if (!_prototype.TryIndex<ShipPartPrototype>(cell.Part, out var part))
                continue;

            foreach (var (material, amount) in part.Materials)
                bill[material] = bill.GetValueOrDefault(material) + amount;
        }

        if (bill.Count == 0)
        {
            _bill.SetMessage(Loc.GetString("ship-workshop-bill-empty"));
            return;
        }

        var lines = bill.Select(pair =>
            $"{MaterialName(pair.Key)}: {(pair.Value + 99) / 100} / {_materials.GetValueOrDefault(pair.Key) / 100}");
        _bill.SetMessage($"{Loc.GetString("ship-workshop-bill")}\n{string.Join('\n', lines)}");
    }

    #endregion

    #region Ready ships

    private Control CreateReadyTab()
    {
        var root = Column();

        var hint = new RichTextLabel { Margin = new Thickness(6, 4) };
        hint.SetMessage(Loc.GetString("ship-workshop-ready-hint"));
        root.AddChild(hint);

        _shipSearch.PlaceHolder = Loc.GetString("ship-workshop-search");
        _shipSearch.OnTextChanged += _ => FillShips();
        root.AddChild(_shipSearch);

        var scroll = new ScrollContainer { VerticalExpand = true, HScrollEnabled = false };
        _ships.HorizontalExpand = true;
        scroll.AddChild(_ships);
        root.AddChild(scroll);
        return root;
    }

    private void FillShips()
    {
        _ships.RemoveAllChildren();
        var text = _shipSearch.Text;
        foreach (var blueprint in _blueprints)
        {
            if (text.Length > 0 && !blueprint.Name.Contains(text, StringComparison.CurrentCultureIgnoreCase))
                continue;

            var row = new BoxContainer { Orientation = LayoutOrientation.Horizontal };
            var info = Column();
            info.HorizontalExpand = true;
            info.AddChild(new Label
            {
                Text = $"{blueprint.Name}  —  {BankSystemExtensions.ToSpesoString(blueprint.Fee)}",
                StyleClasses = { "LabelKeyText" },
            });

            if (_prototype.TryIndex<VesselPrototype>(blueprint.VesselId, out var vessel) && vessel.Description.Length > 0)
            {
                var description = new RichTextLabel { MaxWidth = 900, HorizontalAlignment = HAlignment.Left };
                description.SetMessage(vessel.Description);
                info.AddChild(description);
            }

            var build = new ConfirmButton
            {
                Text = Loc.GetString("ship-workshop-build-short"),
                Disabled = _building,
                VerticalAlignment = VAlignment.Center,
                MinWidth = 110,
            };
            build.OnPressed += _ => BuildBlueprint?.Invoke(blueprint.VesselId);
            row.AddChild(info);
            row.AddChild(build);
            _ships.AddChild(Panel(row, CardColor));
        }
    }

    #endregion

    #region Construction

    private Control CreateSiteTab()
    {
        var root = new BoxContainer { Orientation = LayoutOrientation.Horizontal };

        var hull = Column();
        hull.HorizontalExpand = true;
        hull.AddChild(Header("ship-workshop-site"));
        hull.AddChild(_site);
        hull.AddChild(_progress);
        _commission.OnPressed += _ => Commission?.Invoke(_name.Text);
        hull.AddChild(_commission);
        _store.ToolTip = Loc.GetString("ship-workshop-store-tooltip");
        _store.OnPressed += _ => Store?.Invoke();
        hull.AddChild(_store);
        _retrieve.OnPressed += _ => Retrieve?.Invoke();
        hull.AddChild(_retrieve);
        _cancel.OnPressed += _ => Cancel?.Invoke();
        hull.AddChild(_cancel);
        var refresh = new Button { Text = Loc.GetString("ship-workshop-refresh"), Margin = new Thickness(0, 12, 0, 0) };
        refresh.OnPressed += _ => Refresh?.Invoke();
        hull.AddChild(refresh);
        var hullPanel = Panel(hull, PanelColor);
        hullPanel.HorizontalExpand = true;
        root.AddChild(hullPanel);

        var materials = Column(340);
        materials.AddChild(Header("ship-workshop-storage"));
        materials.AddChild(_storageLink);
        materials.AddChild(_storage);
        materials.AddChild(Header("ship-workshop-help-label"));
        _helpTarget.OnItemSelected += args =>
        {
            _helpTarget.SelectId(args.Id);
            Help?.Invoke(_helpTargets[args.Id]);
        };
        materials.AddChild(_helpTarget);
        _withdraw.OnPressed += _ => Withdraw?.Invoke();
        materials.AddChild(_withdraw);
        root.AddChild(Panel(materials, PanelColor));

        return root;
    }

    #endregion

    public void SetState(ShipWorkshopStateMessage state)
    {
        _canvas.GridSize = state.MaxSize;
        UpdateCheck();
        _materials = state.Materials;
        _building = state.Site != null;
        UpdateBill();

        _designs.RemoveAllChildren();
        foreach (var design in state.Designs)
        {
            var row = new BoxContainer { Orientation = LayoutOrientation.Horizontal };
            var load = new Button { Text = design.Name, HorizontalExpand = true, ClipText = true };
            load.OnPressed += _ =>
            {
                _name.Text = design.Name;
                _canvas.Load(design.Cells);
            };
            var delete = new ConfirmButton { Text = "✕" };
            delete.OnPressed += _ => Delete?.Invoke(design.Name);
            row.AddChild(load);
            row.AddChild(delete);
            _designs.AddChild(row);
        }

        _blueprints = state.Blueprints;
        FillShips();

        _buildDesign.Disabled = _building;
        _commission.Disabled = state.Site is not { CanCommission: true };
        _cancel.Disabled = !_building;
        _store.Disabled = !_building || state.Stored != null;
        _retrieve.Visible = state.Stored != null;
        _retrieve.Disabled = _building;
        _retrieve.Text = Loc.GetString("ship-workshop-retrieve", ("name", state.Stored ?? string.Empty));

        var fraction = state.Site is { Total: > 0 } built ? (float) built.Built / built.Total : 0f;
        _progress.Value = fraction;
        _site.SetMessage(state.Site is { } site
            ? Loc.GetString("ship-workshop-progress",
                ("name", site.Name),
                ("percent", (int) (fraction * 100)),
                ("built", site.Built),
                ("total", site.Total))
            : Loc.GetString("ship-workshop-no-site"));

        var sheets = state.Materials
            .Where(pair => pair.Value > 0)
            .Select(pair => $"{MaterialName(pair.Key)}: {pair.Value / 100}")
            .ToList();
        _storage.SetMessage(sheets.Count == 0
            ? Loc.GetString("ship-workshop-storage-empty")
            : string.Join('\n', sheets));

        _storageLink.Text = Loc.GetString(state.StorageLinked
            ? "ship-workshop-storage-linked"
            : "ship-workshop-storage-unlinked");
        _storageLink.FontColorOverride = state.StorageLinked ? Color.LightGreen : Color.OrangeRed;
        _withdraw.Disabled = !state.StorageLinked || sheets.Count == 0;

        _helpTarget.Clear();
        _helpTargets.Clear();
        _helpTargets.Add(null);
        _helpTarget.AddItem(Loc.GetString("ship-workshop-help-self"), 0);
        foreach (var builder in state.Builders)
        {
            _helpTargets.Add(builder.Id);
            _helpTarget.AddItem(builder.Name, _helpTargets.Count - 1);
        }

        _helpTarget.SelectId(Math.Max(0, _helpTargets.IndexOf(state.Helping)));
    }
}
