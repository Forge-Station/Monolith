using System.Linq;
using System.Numerics;
using Content.Shared._Forge.ShipAmmo;
using Content.Shared._Lua.AmmoLoader;
using Content.Shared._Mono.ShipGuns;
using Robust.Client.Graphics;
using Robust.Client.Input;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Input;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Client._Forge.ShipAmmo;

/// <summary>
/// Ammo loader overview: storage by class, a plan of the ship with its guns, a card for the selected guns
/// and a compact list. Used by the loader window and by the ammo tab of the gunnery console.
/// </summary>
public sealed partial class ShipAmmoPanel : BoxContainer
{
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private IEntityManager _entMan = default!;
    [Dependency] private IInputManager _input = default!;

    private static Color PanelBg => ShipAmmoTheme.Panel;
    private static Color PanelBorder => ShipAmmoTheme.Border;
    private static Color Accent => ShipAmmoTheme.Accent;
    private static Color Dim => ShipAmmoTheme.Dim;
    private static readonly string[] ModeKeys = { "ship-ammo-mode-off", "ship-ammo-mode-empty", "ship-ammo-mode-topup" };

    private enum GunFilter : byte
    {
        All,
        Ballistic,
        Missile,
        Energy,
    }

    private readonly bool _storageActions;
    private readonly Label _totalLabel;
    private readonly CheckBox _showHidden;
    private readonly HashSet<string> _hiddenAmmo = new();
    private AmmoLoaderBoundUserInterfaceState? _lastState;
    private readonly BoxContainer _classBox;
    private readonly BoxContainer _storageBox;
    private readonly ShipAmmoMapControl _map;
    private readonly BoxContainer _listBox;
    private readonly Label _listHeader;
    private readonly CheckBox _problemsOnly;
    private readonly Button _feedAllButton;
    private readonly Dictionary<NetEntity, PanelContainer> _rowPanels = new();

    // Card of the selected guns.
    private readonly Label _cardTitle;
    private readonly Label _cardHint;
    private readonly Label _cardType;
    private readonly BoxContainer _cardBody;
    private readonly EntityPrototypeView _cardIcon;
    private readonly ProgressBar _cardBar;
    private readonly Label _cardCount;
    private readonly Label _cardStatus;
    private readonly Label _cardLoaded;
    private readonly OptionButton _cardMode;
    private readonly Button _cardAmmo;
    private readonly LineEdit _storageSearch;
    private readonly OptionButton _kindFilter;
    private string _storageSig = string.Empty;
    private readonly Button _cardFeed;
    private readonly Button _cardUnload;
    private readonly Button _cardSelectSame;

    private readonly HashSet<NetEntity> _selected = new();
    private readonly List<AmmoLoaderLinkedTurret> _guns = new();
    private GunFilter _filter = GunFilter.All;
    private NetEntity? _hovered;
    private EntProtoId? _cardIconProto;

    public event Action<EntProtoId, bool>? OnUnloadOne;
    public event Action<NetEntity>? OnUnloadTurret;
    public event Action<NetEntity>? OnFeedTurret;
    public event Action? OnFeedAll;
    public event Action<NetEntity, ShipAmmoFeedMode, EntProtoId?>? OnSetProfile;

    /// <param name="storageActions">Show the buttons that take ammo out of the loader into the user's hands.</param>
    public ShipAmmoPanel(bool storageActions)
    {
        IoCManager.InjectDependencies(this);
        _storageActions = storageActions;
        Orientation = LayoutOrientation.Vertical;
        SeparationOverride = 6;
        HorizontalExpand = true;
        VerticalExpand = true;

        var main = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 6, VerticalExpand = true, HorizontalExpand = true };
        AddChild(main);

        // Storage column: what the loader holds, by ammo type.
        var storage = MakeSection();
        storage.VerticalExpand = true;
        storage.AddChild(new Label
        {
            Text = Loc.GetString("ship-ammo-storage"),
            StyleClasses = { "LabelKeyText" },
            FontColorOverride = Accent,
        });
        _totalLabel = new Label { FontColorOverride = Accent, ClipText = true };
        storage.AddChild(_totalLabel);
        _classBox = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 0 };
        storage.AddChild(_classBox);
        _storageSearch = new LineEdit { PlaceHolder = Loc.GetString("ship-ammo-search"), HorizontalExpand = true };
        _storageSearch.OnTextChanged += _ => RebuildStorage();
        _kindFilter = new OptionButton { MinWidth = 90 };
        _kindFilter.AddItem(Loc.GetString("ship-ammo-filter-all"), -1);
        foreach (var kind in new[] { ShipAmmoKind.Magazine, ShipAmmoKind.Box, ShipAmmoKind.Round, ShipAmmoKind.Missile })
            _kindFilter.AddItem(ShipAmmoVisuals.KindText(kind), (int) kind);
        _kindFilter.OnItemSelected += args =>
        {
            _kindFilter.SelectId(args.Id);
            RebuildStorage();
        };
        var searchLine = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 4 };
        searchLine.AddChild(_storageSearch);
        searchLine.AddChild(_kindFilter);
        storage.AddChild(searchLine);
        _showHidden = new CheckBox { Text = Loc.GetString("ship-ammo-show-hidden") };
        _showHidden.OnToggled += _ => RebuildStorage();
        storage.AddChild(_showHidden);
        _storageBox = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 3 };
        storage.AddChild(new ScrollContainer
        {
            HScrollEnabled = false,
            VerticalExpand = true,
            HorizontalExpand = true,
            Children = { _storageBox },
        });
        var storagePanel = WrapSection(storage, true);
        storagePanel.HorizontalExpand = false;
        storagePanel.MinWidth = 370;
        storagePanel.MaxWidth = 370;
        main.AddChild(storagePanel);

        // Plan of the ship.
        var plan = MakeSection();
        plan.VerticalExpand = true;
        plan.HorizontalExpand = true;
        var chips = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 4 };
        var group = new ButtonGroup();
        chips.AddChild(MakeChip("ship-ammo-filter-all", GunFilter.All, group, true));
        chips.AddChild(MakeChip("ship-ammo-filter-ballistic", GunFilter.Ballistic, group, false));
        chips.AddChild(MakeChip("ship-ammo-filter-missile", GunFilter.Missile, group, false));
        chips.AddChild(MakeChip("ship-ammo-filter-energy", GunFilter.Energy, group, false));
        plan.AddChild(chips);
        _map = new ShipAmmoMapControl { Selected = _selected };
        _map.OnClickGun += OnMapClick;
        _map.OnBox += OnMapBox;
        _map.OnContext += OpenMenu;
        _map.OnHoverChanged += net =>
        {
            _hovered = net;
            RefreshRowStyles();
        };
        plan.AddChild(_map);
        plan.AddChild(new Label { Text = Loc.GetString("ship-ammo-map-hint"), FontColorOverride = Dim, ClipText = true });
        main.AddChild(WrapSection(plan, true));

        // Right column: card and list.
        var right = new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            SeparationOverride = 6,
            MinWidth = 400,
            MaxWidth = 400,
            VerticalExpand = true,
        };
        main.AddChild(right);

        var card = MakeSection();
        _cardTitle = new Label { StyleClasses = { "LabelKeyText" }, FontColorOverride = Accent, ClipText = true };
        card.AddChild(_cardTitle);
        _cardType = new Label();
        card.AddChild(_cardType);
        _cardHint = new Label { Text = Loc.GetString("ship-ammo-card-hint"), FontColorOverride = Dim };
        _cardHint.MaxWidth = 370;
        _cardHint.ClipText = true;
        card.AddChild(_cardHint);

        _cardBody = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 4 };
        var top = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 8 };
        _cardIcon = new EntityPrototypeView
        {
            SetSize = new Vector2(48, 48),
            MinSize = new Vector2(48, 48),
            Stretch = SpriteView.StretchMode.Fit,
            SpriteOffset = false,
            OverrideDirection = Direction.South,
        };
        top.AddChild(_cardIcon);
        var topInfo = new BoxContainer { Orientation = LayoutOrientation.Vertical, HorizontalExpand = true };
        _cardBar = new ProgressBar { MinValue = 0, MinHeight = 12, HorizontalExpand = true };
        var barLine = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 8 };
        _cardCount = new Label();
        _cardStatus = new Label { HorizontalExpand = true };
        barLine.AddChild(_cardCount);
        barLine.AddChild(_cardStatus);
        _cardLoaded = new Label { FontColorOverride = Dim, ClipText = true };
        topInfo.AddChild(_cardBar);
        topInfo.AddChild(barLine);
        topInfo.AddChild(_cardLoaded);
        top.AddChild(topInfo);
        _cardBody.AddChild(top);

        _cardBody.AddChild(new Label { Text = Loc.GetString("ship-ammo-ctx-mode"), FontColorOverride = Dim });
        _cardMode = new OptionButton { HorizontalExpand = true };
        for (var i = 0; i < ModeKeys.Length; i++)
            _cardMode.AddItem(Loc.GetString(ModeKeys[i]), i);

        _cardMode.OnItemSelected += args =>
        {
            _cardMode.SelectId(args.Id);
            ApplyMode((ShipAmmoFeedMode) args.Id);
        };
        _cardBody.AddChild(_cardMode);

        _cardBody.AddChild(new Label { Text = Loc.GetString("ship-ammo-ctx-ammo"), FontColorOverride = Dim });
        _cardAmmo = new Button { HorizontalExpand = true, ClipText = true, ToolTip = Loc.GetString("ship-ammo-pick-title") };
        _cardAmmo.OnPressed += _ => OpenAmmoPicker();
        _cardBody.AddChild(_cardAmmo);

        var buttons = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 4 };
        _cardFeed = new Button { Text = Loc.GetString("ship-ammo-feed"), HorizontalExpand = true, ToolTip = Loc.GetString("ship-ammo-feed-tooltip") };
        _cardFeed.OnPressed += _ => FeedTargets();
        _cardUnload = new Button { Text = Loc.GetString("ship-ammo-unload"), HorizontalExpand = true, ToolTip = Loc.GetString("ship-ammo-unload-tooltip") };
        _cardUnload.OnPressed += _ => UnloadTargets();
        buttons.AddChild(_cardFeed);
        buttons.AddChild(_cardUnload);
        _cardBody.AddChild(buttons);

        _cardSelectSame = new Button { Text = Loc.GetString("ship-ammo-ctx-select-type") };
        _cardSelectSame.OnPressed += _ => SelectSameType();
        _cardBody.AddChild(_cardSelectSame);
        card.AddChild(_cardBody);
        right.AddChild(WrapSection(card, false));

        var list = MakeSection();
        list.VerticalExpand = true;
        var listHead = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 6 };
        _listHeader = new Label
        {
            StyleClasses = { "LabelKeyText" },
            FontColorOverride = Accent,
            HorizontalExpand = true,
            VerticalAlignment = VAlignment.Center,
        };
        listHead.AddChild(_listHeader);
        _problemsOnly = new CheckBox { Text = Loc.GetString("ship-ammo-problems-only") };
        _problemsOnly.OnToggled += _ => RefreshAll();
        listHead.AddChild(_problemsOnly);
        list.AddChild(listHead);
        _feedAllButton = new Button { Text = Loc.GetString("ship-ammo-feed-all") };
        _feedAllButton.OnPressed += _ => OnFeedAll?.Invoke();
        list.AddChild(_feedAllButton);
        _listBox = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 2 };
        list.AddChild(new ScrollContainer
        {
            HScrollEnabled = false,
            VerticalExpand = true,
            HorizontalExpand = true,
            Children = { _listBox },
        });
        right.AddChild(WrapSection(list, true));

        RefreshCard();
    }

    /// <summary>The entity that owns the window, so the plan can be drawn for its grid.</summary>
    public void SetSource(EntityUid owner)
    {
        if (_entMan.TryGetComponent(owner, out TransformComponent? xform))
            _map.SetGrid(xform.GridUid);
    }

    public void UpdateState(AmmoLoaderBoundUserInterfaceState state)
    {
        _guns.Clear();
        _guns.AddRange(state.LinkedTurrets);
        _selected.RemoveWhere(net => !_guns.Exists(g => g.Turret == net));

        _totalLabel.Text = Loc.GetString("ammo-loader-window-total", ("current", state.CurrentCount), ("max", state.MaxCapacity));
        _lastState = state;
        RebuildClasses(state);
        RebuildStorage();
        _map.SetLoader(state.LoaderPosition);
        RefreshAll();
    }

    // --- building blocks ---

    private static BoxContainer MakeSection()
    {
        return new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 4, Margin = new Thickness(8) };
    }

    private static PanelContainer WrapSection(Control content, bool expand)
    {
        var panel = new PanelContainer
        {
            HorizontalExpand = expand,
            VerticalExpand = expand,
            PanelOverride = new StyleBoxFlat
            {
                BackgroundColor = PanelBg,
                BorderColor = PanelBorder,
                BorderThickness = new Thickness(2),
            },
        };
        panel.AddChild(content);
        return panel;
    }

    private Button MakeChip(string key, GunFilter filter, ButtonGroup group, bool pressed)
    {
        var chip = new Button { Text = Loc.GetString(key), ToggleMode = true, Group = group, Pressed = pressed };
        var chipType = filter switch
        {
            GunFilter.Ballistic => ShipGunType.Ballistic,
            GunFilter.Missile => ShipGunType.Missile,
            GunFilter.Energy => ShipGunType.Energy,
            _ => ShipGunType.Other,
        };
        if (filter != GunFilter.All)
            chip.Label.FontColorOverride = ShipAmmoVisuals.TypeColor(chipType);

        chip.OnPressed += _ =>
        {
            _filter = filter;
            RefreshAll();
        };
        return chip;
    }

    private string ProtoName(EntProtoId proto)
    {
        return _prototypes.TryIndex(proto, out var p) ? p.Name : proto.Id;
    }

    private EntityPrototypeView MakeIcon(EntProtoId proto, float size)
    {
        var view = new EntityPrototypeView
        {
            SetSize = new Vector2(size, size),
            MinSize = new Vector2(size, size),
            Stretch = SpriteView.StretchMode.Fit,
            SpriteOffset = false,
            MouseFilter = MouseFilterMode.Ignore,
            OverrideDirection = Direction.South,
        };
        view.SetPrototype(proto);
        return view;
    }

    // --- storage ---

    private void RebuildClasses(AmmoLoaderBoundUserInterfaceState state)
    {
        _classBox.RemoveAllChildren();
        foreach (var usage in state.ClassUsage)
        {
            var name = Loc.GetString($"ship-ammo-class-{usage.Class.ToString().ToLowerInvariant()}");
            var text = usage.Limit > 0
                ? Loc.GetString("ship-ammo-class-usage-limit", ("name", name), ("used", usage.Used), ("limit", usage.Limit))
                : Loc.GetString("ship-ammo-class-usage", ("name", name), ("used", usage.Used));

            _classBox.AddChild(new Label { Text = text, FontColorOverride = Dim, ClipText = true });
        }
    }

    private int StockOf(EntProtoId proto)
    {
        return _lastState?.Groups.Where(g => !g.IsEmpty && g.PrototypeId == proto).Sum(g => g.Count) ?? 0;
    }

    private ShipAmmoKind KindOf(EntProtoId proto)
    {
        return _lastState?.Groups.FirstOrDefault(g => g.PrototypeId == proto)?.Kind ?? ShipAmmoKind.Round;
    }

    private void RebuildStorage()
    {
        if (_lastState == null)
        {
            _storageBox.RemoveAllChildren();
            return;
        }

        var groups = _lastState.Groups;
        var search = _storageSearch.Text.Trim();
        var kindFilter = _kindFilter.SelectedId;

        // The state arrives every second: rebuild only when something shown has changed, so scrolling stays put.
        var sig = string.Join(';', groups.Select(g => $"{g.PrototypeId.Id}:{g.Count}:{g.IsEmpty}:{(int) g.Kind}"))
                  + $"|{search}|{kindFilter}|{_showHidden.Pressed}|{string.Join(',', _hiddenAmmo.OrderBy(x => x))}|{_storageActions}";
        if (sig == _storageSig)
            return;

        _storageSig = sig;
        _storageBox.RemoveAllChildren();

        var hiddenCount = groups.Count(g => _hiddenAmmo.Contains(g.PrototypeId.Id));
        _showHidden.Text = hiddenCount > 0
            ? Loc.GetString("ship-ammo-show-hidden-count", ("count", hiddenCount))
            : Loc.GetString("ship-ammo-show-hidden");
        _showHidden.Visible = hiddenCount > 0 || _showHidden.Pressed;

        if (groups.Count == 0)
        {
            _storageBox.AddChild(new Label { Text = Loc.GetString("ship-ammo-storage-empty"), FontColorOverride = Dim });
            return;
        }

        var shown = 0;

        // Boxes, magazines, loose rounds and missiles are listed apart, each with its own badge.
        foreach (var group in groups.OrderBy(g => g.Kind).ThenBy(g => g.IsEmpty).ThenBy(g => ProtoName(g.PrototypeId)))
        {
            var hidden = _hiddenAmmo.Contains(group.PrototypeId.Id);
            if (hidden && !_showHidden.Pressed)
                continue;

            if (kindFilter >= 0 && (int) group.Kind != kindFilter)
                continue;

            var fullName = ProtoName(group.PrototypeId);
            if (search.Length > 0 && !fullName.Contains(search, StringComparison.OrdinalIgnoreCase)
                                  && !group.PrototypeId.Id.Contains(search, StringComparison.OrdinalIgnoreCase))
                continue;

            shown++;
            var textColor = hidden || group.IsEmpty ? Dim : ShipAmmoTheme.Text;
            var kindColor = hidden ? Dim : ShipAmmoVisuals.KindColor(group.Kind);
            var proto = group.PrototypeId;
            var empty = group.IsEmpty;

            var row = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 6 };
            row.AddChild(MakeIcon(proto, 28));

            var info = new BoxContainer { Orientation = LayoutOrientation.Vertical, HorizontalExpand = true };
            var nameLabel = new RichTextLabel { MaxWidth = 290, ToolTip = fullName, HorizontalExpand = true };
            nameLabel.SetMessage(FormattedMessage.FromUnformatted(fullName), null, textColor);
            info.AddChild(nameLabel);

            var line = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 4 };
            line.AddChild(new Label
            {
                Text = ShipAmmoVisuals.KindText(group.Kind) + " · " + (empty
                    ? Loc.GetString("ammo-loader-window-empty-count", ("count", group.Count))
                    : Loc.GetString("ammo-loader-window-count", ("count", group.Count))),
                FontColorOverride = kindColor,
                StyleClasses = { "LabelSubText" },
                ClipText = true,
                HorizontalExpand = true,
                VerticalAlignment = VAlignment.Center,
            });

            if (!empty && !hidden)
            {
                var assign = new Button { Text = "→", MinWidth = 26, MaxWidth = 34, ToolTip = Loc.GetString("ship-ammo-assign-tooltip") };
                assign.OnPressed += _ => ApplyAmmo(proto);
                line.AddChild(assign);
            }

            if (_storageActions)
            {
                var unload = new Button { Text = "⇩", MinWidth = 26, MaxWidth = 34, ToolTip = Loc.GetString("ammo-loader-window-unload") };
                unload.OnPressed += _ => OnUnloadOne?.Invoke(proto, empty);
                line.AddChild(unload);
            }

            var toggle = new Button
            {
                Text = hidden ? "+" : "−",
                MinWidth = 26,
                MaxWidth = 34,
                ToolTip = Loc.GetString(hidden ? "ship-ammo-ammo-show" : "ship-ammo-ammo-hide"),
            };
            toggle.OnPressed += _ =>
            {
                if (!_hiddenAmmo.Remove(proto.Id))
                    _hiddenAmmo.Add(proto.Id);

                RebuildStorage();
            };
            line.AddChild(toggle);
            info.AddChild(line);
            row.AddChild(info);

            // A bar in the colour of the kind on the left edge, so the groups read apart at a glance.
            var framed = new PanelContainer
            {
                PanelOverride = new StyleBoxFlat
                {
                    BackgroundColor = kindColor.WithAlpha(0.08f),
                    BorderColor = kindColor,
                    BorderThickness = new Thickness(3, 0, 0, 0),
                    ContentMarginLeftOverride = 6,
                    ContentMarginTopOverride = 2,
                    ContentMarginBottomOverride = 2,
                    ContentMarginRightOverride = 2,
                },
            };
            framed.AddChild(row);
            _storageBox.AddChild(framed);
        }

        if (shown == 0)
            _storageBox.AddChild(new Label { Text = Loc.GetString("ship-ammo-pick-empty"), FontColorOverride = Dim });
    }

    // --- guns ---

    private bool PassesFilter(AmmoLoaderLinkedTurret gun)
    {
        if (_problemsOnly.Pressed && !ShipAmmoVisuals.IsProblem(gun.Status))
            return false;

        return _filter switch
        {
            GunFilter.Ballistic => gun.GunType == ShipGunType.Ballistic,
            GunFilter.Missile => gun.GunType == ShipGunType.Missile,
            GunFilter.Energy => gun.GunType == ShipGunType.Energy,
            _ => true,
        };
    }

    private List<AmmoLoaderLinkedTurret> VisibleGuns()
    {
        return _guns.Where(PassesFilter).ToList();
    }

    private void RefreshAll()
    {
        var visible = VisibleGuns();
        _map.SetStateGuns(visible);
        RebuildList(visible);
        RefreshCard();
    }

    private void RebuildList(List<AmmoLoaderLinkedTurret> visible)
    {
        _listHeader.Text = Loc.GetString("ship-ammo-guns", ("count", _guns.Count));
        _feedAllButton.Disabled = _guns.Count == 0;
        _listBox.RemoveAllChildren();
        _rowPanels.Clear();

        if (visible.Count == 0)
        {
            _listBox.AddChild(new Label { Text = Loc.GetString("ship-ammo-no-guns"), FontColorOverride = Dim });
            return;
        }

        foreach (var gun in visible)
        {
            var net = gun.Turret;
            var color = ShipAmmoVisuals.StatusColor(gun.Status);
            var row = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 6 };
            row.AddChild(new Label
            {
                Text = "▌",
                FontColorOverride = ShipAmmoVisuals.TypeColor(gun.GunType),
                MouseFilter = MouseFilterMode.Ignore,
                ToolTip = ShipAmmoVisuals.TypeText(gun.GunType),
            });
            row.AddChild(new Label { Text = "●", FontColorOverride = color, MouseFilter = MouseFilterMode.Ignore });
            row.AddChild(new Label
            {
                Text = gun.TurretName,
                HorizontalExpand = true,
                ClipText = true,
                MouseFilter = MouseFilterMode.Ignore,
            });
            var count = gun.Status == ShipAmmoGunStatus.NotApplicable
                ? ShipAmmoVisuals.StatusText(gun.Status)
                : Loc.GetString("ammo-loader-window-turret-ammo", ("current", gun.AmmoCount), ("max", gun.AmmoCapacity));
            row.AddChild(new Label { Text = count, FontColorOverride = color, MouseFilter = MouseFilterMode.Ignore });

            var panel = new PanelContainer { MouseFilter = MouseFilterMode.Stop, Margin = new Thickness(0, 0, 4, 0) };
            panel.AddChild(row);
            panel.OnKeyBindDown += args =>
            {
                if (args.Function == EngineKeyFunctions.UIClick)
                {
                    Select(net, _input.IsKeyDown(Robust.Client.Input.Keyboard.Key.Shift));
                    args.Handle();
                }
                else if (args.Function == EngineKeyFunctions.UIRightClick)
                {
                    OpenMenu(net);
                    args.Handle();
                }
            };
            panel.OnMouseEntered += _ =>
            {
                _hovered = net;
                _map.Hovered = net;
                RefreshRowStyles();
            };
            panel.OnMouseExited += _ =>
            {
                if (_hovered != net)
                    return;

                _hovered = null;
                _map.Hovered = null;
                RefreshRowStyles();
            };
            _rowPanels[net] = panel;
            _listBox.AddChild(panel);
        }

        RefreshRowStyles();
    }

    private void RefreshRowStyles()
    {
        foreach (var (net, panel) in _rowPanels)
        {
            var selected = _selected.Contains(net);
            var hovered = _hovered == net;
            panel.PanelOverride = new StyleBoxFlat
            {
                BackgroundColor = selected ? ShipAmmoTheme.SelectedRow : hovered ? ShipAmmoTheme.HoverRow : Color.Transparent,
                BorderColor = selected ? Accent : Color.Transparent,
                BorderThickness = new Thickness(1),
                ContentMarginLeftOverride = 4,
                ContentMarginRightOverride = 4,
                ContentMarginTopOverride = 2,
                ContentMarginBottomOverride = 2,
            };
        }
    }

    // --- selection ---

    private void Select(NetEntity net, bool additive)
    {
        if (additive)
        {
            if (!_selected.Remove(net))
                _selected.Add(net);
        }
        else
        {
            _selected.Clear();
            _selected.Add(net);
        }

        RefreshSelection();
    }

    private void OnMapClick(NetEntity? gun, bool additive)
    {
        if (gun is { } net)
        {
            Select(net, additive);
            return;
        }

        if (additive)
            return;

        _selected.Clear();
        RefreshSelection();
    }

    private void OnMapBox(List<NetEntity> guns, bool additive)
    {
        if (!additive)
            _selected.Clear();

        foreach (var gun in guns)
            _selected.Add(gun);

        RefreshSelection();
    }

    private void SelectSameType()
    {
        var types = _guns.Where(g => _selected.Contains(g.Turret)).Select(g => g.TurretPrototype.Id).ToHashSet();
        foreach (var gun in _guns)
        {
            if (types.Contains(gun.TurretPrototype.Id))
                _selected.Add(gun.Turret);
        }

        RefreshSelection();
    }

    private void RefreshSelection()
    {
        RefreshRowStyles();
        RefreshCard();
    }

    private List<AmmoLoaderLinkedTurret> Targets()
    {
        return _guns.Where(g => _selected.Contains(g.Turret)).ToList();
    }

    // --- card ---

    private void RefreshCard()
    {
        var targets = Targets();
        _cardHint.Visible = targets.Count == 0;
        _cardBody.Visible = targets.Count > 0;

        if (targets.Count == 0)
        {
            _cardTitle.Text = Loc.GetString("ship-ammo-card-none");
            _cardType.Text = string.Empty;
            return;
        }

        var first = targets[0];
        _cardTitle.Text = targets.Count == 1
            ? first.TurretName
            : Loc.GetString("ship-ammo-selected", ("count", targets.Count));

        var sameType = targets.All(t => t.GunType == first.GunType);
        _cardType.Text = sameType ? ShipAmmoVisuals.TypeText(first.GunType) : Loc.GetString("ship-ammo-type-mixed");
        _cardType.FontColorOverride = sameType ? ShipAmmoVisuals.TypeColor(first.GunType) : Dim;

        var needAmmo = targets.Where(t => t.Status != ShipAmmoGunStatus.NotApplicable).ToList();
        var current = needAmmo.Sum(t => t.AmmoCount);
        var capacity = needAmmo.Sum(t => t.AmmoCapacity);
        var worst = targets.OrderBy(t => ShipAmmoVisuals.StatusPriority(t.Status)).First().Status;
        var color = ShipAmmoVisuals.StatusColor(worst);

        _cardBar.MaxValue = Math.Max(1, capacity);
        _cardBar.Value = Math.Min(current, Math.Max(1, capacity));
        _cardBar.ForegroundStyleBoxOverride = new StyleBoxFlat(color);
        _cardCount.Text = needAmmo.Count == 0
            ? string.Empty
            : Loc.GetString("ammo-loader-window-turret-ammo", ("current", current), ("max", capacity));
        _cardStatus.Text = ShipAmmoVisuals.StatusText(worst);
        _cardStatus.FontColorOverride = color;

        if (targets.Count == 1)
        {
            _cardLoaded.Text = first.LoadedAmmoPrototype is { } loaded
                ? Loc.GetString("ship-ammo-card-loaded", ("name", ProtoName(loaded)))
                : Loc.GetString("ship-ammo-nothing-loaded");
        }
        else
        {
            _cardLoaded.Text = string.Empty;
        }

        _cardIcon.Visible = targets.Count == 1;
        if (targets.Count == 1 && _cardIconProto != first.TurretPrototype)
        {
            _cardIconProto = first.TurretPrototype;
            _cardIcon.SetPrototype(first.TurretPrototype);
        }

        _cardMode.SelectId((int) first.FeedMode);
        UpdateAmmoOptions(targets);

        var modifiable = targets.Any(t => t.CanModifyAmmo && t.Status is not (ShipAmmoGunStatus.NotApplicable or ShipAmmoGunStatus.Infinite));
        _cardMode.Disabled = !modifiable;
        _cardAmmo.Disabled = !modifiable;
        _cardFeed.Disabled = !modifiable;
        _cardUnload.Disabled = !targets.Any(t => t.CanModifyAmmo && t.AmmoCount > 0);
    }

    private void UpdateAmmoOptions(List<AmmoLoaderLinkedTurret> targets)
    {
        var ammos = targets.Select(t => t.PreferredAmmo).Distinct().ToList();
        _cardAmmo.Text = (ammos.Count > 1
            ? Loc.GetString("ship-ammo-mixed-ammo")
            : ammos[0] is { } want ? ProtoName(want) : Loc.GetString("ship-ammo-ammo-auto")) + "  ▾";
    }

    // --- actions on the selection ---

    private void FeedTargets()
    {
        foreach (var gun in Targets())
        {
            if (gun.CanModifyAmmo && gun.Status is not (ShipAmmoGunStatus.NotApplicable or ShipAmmoGunStatus.Infinite))
                OnFeedTurret?.Invoke(gun.Turret);
        }
    }

    private void UnloadTargets()
    {
        foreach (var gun in Targets())
        {
            if (gun.CanModifyAmmo && gun.AmmoCount > 0)
                OnUnloadTurret?.Invoke(gun.Turret);
        }
    }

    private void ApplyMode(ShipAmmoFeedMode mode)
    {
        foreach (var gun in Targets())
        {
            if (gun.CanModifyAmmo && gun.Status is not (ShipAmmoGunStatus.NotApplicable or ShipAmmoGunStatus.Infinite))
                OnSetProfile?.Invoke(gun.Turret, mode, gun.PreferredAmmo);
        }
    }

    /// <summary>Sets the preferred ammo on every selected gun that can take it. Null means automatic.</summary>
    private void ApplyAmmo(EntProtoId? ammo)
    {
        foreach (var gun in Targets())
        {
            if (!gun.CanModifyAmmo || gun.Status is ShipAmmoGunStatus.NotApplicable or ShipAmmoGunStatus.Infinite)
                continue;

            if (ammo != null && !gun.CompatibleAmmo.Contains(ammo.Value) && gun.PreferredAmmo != ammo)
                continue;

            OnSetProfile?.Invoke(gun.Turret, gun.FeedMode, ammo);
        }
    }

    // --- context menu ---

    private void OpenMenu(NetEntity net)
    {
        if (!_selected.Contains(net))
        {
            _selected.Clear();
            _selected.Add(net);
            RefreshSelection();
        }

        var targets = Targets();
        if (targets.Count == 0)
            return;

        var first = targets.Find(t => t.Turret == net) ?? targets[0];
        var popup = new Popup();
        var panel = new PanelContainer
        {
            PanelOverride = new StyleBoxFlat
            {
                BackgroundColor = PanelBg,
                BorderColor = Accent,
                BorderThickness = new Thickness(2),
            },
        };
        var box = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 2, Margin = new Thickness(6), MinWidth = 230 };

        box.AddChild(new Label
        {
            Text = targets.Count == 1 ? first.TurretName : Loc.GetString("ship-ammo-selected", ("count", targets.Count)),
            FontColorOverride = Accent,
            ClipText = true,
        });

        AddMenuButton(box, Loc.GetString("ship-ammo-feed"), FeedTargets);
        AddMenuButton(box, Loc.GetString("ship-ammo-unload"), UnloadTargets);
        AddMenuButton(box, Loc.GetString("ship-ammo-ctx-select-type"), SelectSameType);

        box.AddChild(new Label { Text = Loc.GetString("ship-ammo-ctx-mode"), FontColorOverride = Dim });
        for (var i = 0; i < ModeKeys.Length; i++)
        {
            var mode = (ShipAmmoFeedMode) i;
            var text = (first.FeedMode == mode ? "● " : "   ") + Loc.GetString(ModeKeys[i]);
            AddMenuButton(box, text, () => ApplyMode(mode));
        }

        box.AddChild(new Label { Text = Loc.GetString("ship-ammo-ctx-ammo"), FontColorOverride = Dim });
        var current = first.PreferredAmmo is { } cur ? ProtoName(cur) : Loc.GetString("ship-ammo-ammo-auto");
        AddMenuButton(box, current + "  ▸", () =>
        {
            popup.Close();
            OpenAmmoPicker();
        });

        panel.AddChild(box);
        popup.AddChild(panel);
        popup.OpenAtMouse();
    }

    // --- ammo picker ---

    private void OpenAmmoPicker()
    {
        var targets = Targets();
        if (targets.Count == 0)
            return;

        var options = new List<EntProtoId>();
        foreach (var t in targets)
        {
            foreach (var o in t.CompatibleAmmo)
            {
                if (!options.Contains(o))
                    options.Add(o);
            }
        }

        // Most stocked first, so the usual choice is at the top without searching.
        options = options.OrderByDescending(StockOf).ThenBy(ProtoName).ToList();
        var current = targets.Select(t => t.PreferredAmmo).Distinct().ToList();

        var popup = new Popup();
        var panel = new PanelContainer
        {
            PanelOverride = new StyleBoxFlat
            {
                BackgroundColor = PanelBg,
                BorderColor = Accent,
                BorderThickness = new Thickness(2),
            },
        };
        var box = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 4, Margin = new Thickness(8), MinWidth = 360 };
        box.AddChild(new Label { Text = Loc.GetString("ship-ammo-pick-title"), FontColorOverride = Accent });

        var search = new LineEdit { PlaceHolder = Loc.GetString("ship-ammo-search"), HorizontalExpand = true };
        box.AddChild(search);

        var listBox = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 2 };
        box.AddChild(new ScrollContainer
        {
            HScrollEnabled = false,
            MinHeight = 120,
            MaxHeight = 340,
            HorizontalExpand = true,
            Children = { listBox },
        });

        void AddRow(EntProtoId? proto, bool selected)
        {
            var row = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 6 };
            if (proto is { } id)
            {
                row.AddChild(MakeIcon(id, 24));
                var kind = KindOf(id);
                row.AddChild(new Label
                {
                    Text = ShipAmmoVisuals.KindText(kind),
                    FontColorOverride = ShipAmmoVisuals.KindColor(kind),
                    StyleClasses = { "LabelSubText" },
                    MinWidth = 64,
                    VerticalAlignment = VAlignment.Center,
                });
                row.AddChild(new Label { Text = ProtoName(id), ClipText = true, HorizontalExpand = true, VerticalAlignment = VAlignment.Center });
                var stock = StockOf(id);
                row.AddChild(new Label
                {
                    Text = "×" + stock,
                    FontColorOverride = stock > 0 ? ShipAmmoTheme.Text : Dim,
                    VerticalAlignment = VAlignment.Center,
                });
            }
            else
            {
                row.AddChild(new Label { Text = Loc.GetString("ship-ammo-ammo-auto"), HorizontalExpand = true, VerticalAlignment = VAlignment.Center });
            }

            var button = new Button { HorizontalExpand = true, ToggleMode = false };
            var holder = new PanelContainer
            {
                PanelOverride = new StyleBoxFlat
                {
                    BackgroundColor = selected ? ShipAmmoTheme.SelectedRow : Color.Transparent,
                    BorderColor = selected ? Accent : Color.Transparent,
                    BorderThickness = new Thickness(1),
                    ContentMarginLeftOverride = 4,
                    ContentMarginRightOverride = 4,
                    ContentMarginTopOverride = 1,
                    ContentMarginBottomOverride = 1,
                },
                MouseFilter = MouseFilterMode.Stop,
            };
            holder.AddChild(row);
            holder.OnKeyBindDown += args =>
            {
                if (args.Function != EngineKeyFunctions.UIClick)
                    return;

                ApplyAmmo(proto);
                popup.Close();
                args.Handle();
            };
            holder.OnMouseEntered += _ => holder.ModulateSelfOverride = Color.White.WithAlpha(0.8f);
            holder.OnMouseExited += _ => holder.ModulateSelfOverride = null;
            _ = button;
            listBox.AddChild(holder);
        }

        void Fill()
        {
            listBox.RemoveAllChildren();
            var text = search.Text.Trim();
            if (text.Length == 0)
                AddRow(null, current.Count == 1 && current[0] == null);

            var any = false;
            foreach (var proto in options)
            {
                if (text.Length > 0 && !ProtoName(proto).Contains(text, StringComparison.OrdinalIgnoreCase)
                                    && !proto.Id.Contains(text, StringComparison.OrdinalIgnoreCase))
                    continue;

                any = true;
                AddRow(proto, current.Count == 1 && current[0] == proto);
            }

            if (!any && text.Length > 0)
                listBox.AddChild(new Label { Text = Loc.GetString("ship-ammo-pick-empty"), FontColorOverride = Dim });
        }

        search.OnTextChanged += _ => Fill();
        Fill();

        panel.AddChild(box);
        popup.AddChild(panel);
        popup.OpenAtMouse();
        search.GrabKeyboardFocus();
    }

    private static void AddMenuButton(BoxContainer box, string text, Action action)
    {
        var button = new Button { Text = text, HorizontalExpand = true, ClipText = true };
        button.OnPressed += _ => action();
        box.AddChild(button);
    }
}
