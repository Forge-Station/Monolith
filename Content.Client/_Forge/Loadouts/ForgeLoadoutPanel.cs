using System.Linq;
using System.Numerics;
using Content.Client._WF.Loadouts;
using Content.Client.Lobby;
using Content.Client.UserInterface.Controls;
using Content.Shared._NF.Bank;
using Content.Shared._WF.Roles;
using Content.Shared.Clothing;
using Content.Shared.Preferences;
using Content.Shared.Preferences.Loadouts;
using Content.Shared.Roles;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Client.GameObjects;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Client._Forge.Loadouts;

/// <summary>
/// Profession and equipment screen of the character editor. Roles by department on the left, the character in
/// the middle with the loadout groups as slots around it, the choices of the open slot on the right. Picking a
/// role switches the character to its gear; the role's priority is set at the top. The window holds no state of
/// its own: every change goes out as an event and the editor answers with <see cref="Refresh"/>.
/// </summary>
public sealed class ForgeLoadoutPanel : Control
{
    private const int MinSearchLength = 2;


    private static readonly (string Key, JobPriority Priority)[] Priorities =
    {
        ("humanoid-profile-editor-job-priority-never-button", JobPriority.Never),
        ("humanoid-profile-editor-job-priority-low-button", JobPriority.Low),
        ("humanoid-profile-editor-job-priority-medium-button", JobPriority.Medium),
        ("humanoid-profile-editor-job-priority-high-button", JobPriority.High),
    };

    /// <summary>Doll slots in the left and right columns, top to bottom, by the equipment slot a group fills.</summary>
    private static readonly string[] LeftKinds = { "head", "eyes", "mask", "ears", "neck", "jumpsuit" };
    private static readonly string[] RightKinds = { "outerClothing", "gloves", "belt", "back", "shoes", "id" };

    /// <summary>A role was picked in the list; the editor shows its gear in its own preview.</summary>
    public event Action<JobPrototype>? OnJobSelected;

    /// <summary>The priority of a role changed.</summary>
    public event Action<string, JobPriority>? OnPriorityChanged;

    public event Action<string, string>? OnNameChanged;

    /// <summary>The Save button was pressed; the editor saves the character.</summary>
    public event Action? OnSaveRequested;

    /// <summary>The Custom Job button was pressed for a role.</summary>
    public event Action<JobPrototype>? OnCustomJobTitleRequested;
    public event Action<string, ProtoId<LoadoutGroupPrototype>, ProtoId<LoadoutPrototype>>? OnLoadoutPressed;
    public event Action<string, ProtoId<LoadoutGroupPrototype>, ProtoId<LoadoutPrototype>>? OnLoadoutUnpressed;

    public HumanoidCharacterProfile Profile;

    private readonly ICommonSession _session;
    private readonly IDependencyCollection _collection;
    private readonly IEntityManager _entities;
    private readonly IPrototypeManager _prototypes;
    private readonly IGameTiming _timing;
    private TimeSpan _nextPreview;
    private bool _previewing;

    /// <summary>The panel serves one fixed role: no role list, no priority, no custom title.</summary>
    private readonly bool _singleRole;
    private ForgeLoadoutOptionRow? _pendingRow;
    private readonly LoadoutIconCache _icons;
    private readonly Func<string, RoleLoadout?> _loadoutFor;
    private readonly Func<JobPrototype, FormattedMessage?> _lockReason;

    private readonly SpriteView _doll = new()
    {
        Scale = new Vector2(10, 10),
        OverrideDirection = Direction.South,
        MinSize = new Vector2(320, 420),
        HorizontalAlignment = Control.HAlignment.Center,
        VerticalAlignment = Control.VAlignment.Center,
    };

    private readonly Dictionary<string, Dictionary<ProtoId<LoadoutGroupPrototype>, List<ProtoId<LoadoutPrototype>>>> _initial = new();
    private readonly List<(JobPrototype Job, ContainerButton Button, PanelContainer Panel, Label Chip)> _roleRows = new();
    private readonly List<ForgeLoadoutSlot> _slots = new();
    private readonly List<ForgeLoadoutOptionRow> _rows = new();
    private readonly List<Button> _priorityButtons = new();

    private readonly BoxContainer _slotColumn = new()
    {
        Orientation = BoxContainer.LayoutOrientation.Vertical,
        SeparationOverride = 4,
        HorizontalExpand = true,
    };

    private readonly BoxContainer _optionList = new()
    {
        Orientation = BoxContainer.LayoutOrientation.Vertical,
        SeparationOverride = 3,
        HorizontalExpand = true,
    };

    private readonly Label _title = new() { StyleClasses = { "LabelHeading" } };
    private readonly Label _roleLabel = new() { ModulateSelfOverride = ForgeLoadoutColors.Accent, VerticalAlignment = Control.VAlignment.Bottom };
    private readonly Label _budget = new();
    private readonly ProgressBar _budgetBar = new() { MinValue = 0, MaxValue = 1, SetHeight = 4 };
    private readonly Label _heading = new();
    private readonly Label _limit = new();
    private readonly Label _hintLabel = new();
    private readonly Label _status = new();
    private readonly Label _lockedLabel = new() { ModulateSelfOverride = ForgeLoadoutColors.Danger, Visible = false };
    private readonly LineEdit _search = new() { HorizontalExpand = true, PlaceHolder = Loc.GetString("forge-loadout-search") };
    private readonly LineEdit _nameEdit = new() { MinWidth = 220 };
    private readonly BoxContainer _nameBox = new() { Orientation = BoxContainer.LayoutOrientation.Horizontal, SeparationOverride = 4 };
    private readonly Button _customTitle = new() { Text = Loc.GetString("custom-job-title-button"), Visible = false };
    private readonly Button _reset = new() { Text = Loc.GetString("forge-loadout-reset"), StyleClasses = { "ButtonColorRed" } };
    private readonly Button _save = new() { Text = Loc.GetString("forge-loadout-save"), StyleClasses = { "ButtonColorGreen" } };
    private readonly Label _unsaved = new() { Text = Loc.GetString("forge-loadout-unsaved"), ModulateSelfOverride = ForgeLoadoutColors.Caution, Visible = false };
    private readonly List<ForgeLoadoutSection> _sections = new();
    private bool _changed;

    private JobPrototype? _job;
    private RoleLoadoutPrototype? _role;
    private RoleLoadout? _loadout;
    private LoadoutGroupView? _group;
    private EntityUid _dummy = EntityUid.Invalid;
    private int _dollTurn;
    private string _query = string.Empty;
    private string? _hint;
    private bool _cleaned;

    public LoadoutCatalog? Catalog { get; private set; }

    /// <summary>The role open in the window.</summary>
    public JobPrototype? CurrentJob => _job;

    private bool Searching => _query.Length >= MinSearchLength;

    /// <param name="loadoutFor">The editor's working loadout of a role, created with defaults when there is none yet.</param>
    /// <param name="lockReason">Why the character can't take a role, or null when it can.</param>
    public ForgeLoadoutPanel(
        HumanoidCharacterProfile profile,
        JobPrototype? startJob,
        ICommonSession session,
        IDependencyCollection collection,
        Func<string, RoleLoadout?> loadoutFor,
        Func<JobPrototype, FormattedMessage?> lockReason,
        bool singleRole = false)
    {
        _singleRole = singleRole;
        Profile = profile;
        _session = session;
        _collection = collection;
        _loadoutFor = loadoutFor;
        _lockReason = lockReason;
        _entities = collection.Resolve<IEntityManager>();
        _prototypes = collection.Resolve<IPrototypeManager>();
        _timing = collection.Resolve<IGameTiming>();
        _icons = new LoadoutIconCache(_entities);


        HorizontalExpand = true;
        VerticalExpand = true;
        AddChild(BuildLayout());

        _search.OnTextChanged += args => SetQuery(args.Text);
        _reset.OnPressed += _ => ResetToInitial();
        _save.OnPressed += _ =>
        {
            _changed = false;
            RefreshFooter();
            OnSaveRequested?.Invoke();
        };
        _customTitle.OnPressed += _ =>
        {
            if (_job != null)
                OnCustomJobTitleRequested?.Invoke(_job);
        };
        _nameEdit.OnTextChanged += args =>
        {
            if (_job != null)
            {
                MarkChanged();
                OnNameChanged?.Invoke(_job.ID, args.Text);
            }
        };

        startJob ??= _roleRows.FirstOrDefault(r => _lockReason(r.Job) == null).Job ?? _roleRows.FirstOrDefault().Job;
        if (startJob != null)
            SelectJob(startJob);
    }

    private void MarkChanged()
    {
        _changed = true;
        RefreshFooter();
    }

    private void RaisePressed(string job, ProtoId<LoadoutGroupPrototype> group, ProtoId<LoadoutPrototype> item)
    {
        MarkChanged();
        OnLoadoutPressed?.Invoke(job, group, item);
    }

    private void RaiseUnpressed(string job, ProtoId<LoadoutGroupPrototype> group, ProtoId<LoadoutPrototype> item)
    {
        MarkChanged();
        OnLoadoutUnpressed?.Invoke(job, group, item);
    }

    private void RefreshFooter()
    {
        _unsaved.Visible = _changed;
        _save.Disabled = !_changed;
    }

    #region Layout

    private Control BuildLayout()
    {
        var root = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 6,
            Margin = new Thickness(8),
        };

        _title.Text = Loc.GetString("forge-loadout-title");
        root.AddChild(new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            SeparationOverride = 8,
            Children =
            {
                _title,
                _roleLabel,
                new Control { HorizontalExpand = true },
                new BoxContainer
                {
                    Orientation = BoxContainer.LayoutOrientation.Vertical,
                    MinWidth = 300,
                    VerticalAlignment = Control.VAlignment.Center,
                    Children = { _budget, _budgetBar },
                },
            },
        });

        // Priority of the open role, its lock reason and the loadout name.
        var priority = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            SeparationOverride = 0,
        };
        foreach (var (key, value) in Priorities)
        {
            var button = new Button { Text = Loc.GetString(key), ToggleMode = true, MinWidth = 90 };
            button.OnPressed += _ =>
            {
                if (_job != null)
                    { MarkChanged(); OnPriorityChanged?.Invoke(_job.ID, value); }
            };
            _priorityButtons.Add(button);
            priority.AddChild(button);
        }

        _nameBox.AddChild(new Label { Text = Loc.GetString("forge-loadout-name"), VerticalAlignment = Control.VAlignment.Center });
        _nameBox.AddChild(_nameEdit);

        priority.Visible = !_singleRole;
        root.AddChild(new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            SeparationOverride = 8,
            Children =
            {
                new Label
                {
                    Text = Loc.GetString("forge-loadout-priority"),
                    VerticalAlignment = Control.VAlignment.Center,
                    Visible = !_singleRole,
                },
                priority,
                _lockedLabel,
                new Control { HorizontalExpand = true },
                _customTitle,
                _nameBox,
            },
        });

        // Body: roles, character with slots, choices.
        var roles = new PanelContainer
        {
            PanelOverride = ForgeLoadoutColors.Box(ForgeLoadoutColors.Panel, ForgeLoadoutColors.Border),
            VerticalExpand = true,
            Visible = !_singleRole,
            SetWidth = 230,
            Children =
            {
                new ScrollContainer
                {
                    HScrollEnabled = false,
                    Margin = new Thickness(6),
                    Children = { BuildRoleList() },
                },
            },
        };

        var middle = new PanelContainer
        {
            PanelOverride = ForgeLoadoutColors.Box(ForgeLoadoutColors.Panel, ForgeLoadoutColors.Border),
            HorizontalExpand = true,
            VerticalExpand = true,
            SizeFlagsStretchRatio = 1.25f,
            Children =
            {
                new ScrollContainer
                {
                    HScrollEnabled = false,
                    Margin = new Thickness(6),
                    Children = { _slotColumn },
                },
            },
        };

        var right = new PanelContainer
        {
            PanelOverride = ForgeLoadoutColors.Box(ForgeLoadoutColors.Panel, ForgeLoadoutColors.Border),
            VerticalExpand = true,
            SetWidth = 360,
            Children =
            {
                new BoxContainer
                {
                    Orientation = BoxContainer.LayoutOrientation.Vertical,
                    SeparationOverride = 4,
                    Margin = new Thickness(6),
                    Children =
                    {
                        new BoxContainer
                        {
                            Orientation = BoxContainer.LayoutOrientation.Horizontal,
                            SeparationOverride = 8,
                            Children = { _heading, new Control { HorizontalExpand = true }, _limit },
                        },
                        _search,
                        _hintLabel,
                        new ScrollContainer
                        {
                            HScrollEnabled = false,
                            VerticalExpand = true,
                            Children = { _optionList },
                        },
                    },
                },
            },
        };

        root.AddChild(new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            SeparationOverride = 8,
            VerticalExpand = true,
            Children = { roles, middle, right },
        });

        _status.HorizontalExpand = true;
        _status.VerticalAlignment = Control.VAlignment.Center;
        _unsaved.VerticalAlignment = Control.VAlignment.Center;
        _save.Disabled = true;
        root.AddChild(new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            SeparationOverride = 8,
            Children = { _unsaved, _status, _reset, _save },
        });

        return root;
    }

    /// <summary>Roles under their departments, as the Jobs tab lists them.</summary>
    private Control BuildRoleList()
    {
        var list = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 2,
        };

        var departments = _prototypes.EnumeratePrototypes<DepartmentPrototype>()
            .Where(d => !d.EditorHidden)
            .ToList();
        departments.Sort(DepartmentUIComparer.Instance);

        foreach (var department in departments)
        {
            var jobs = department.Roles
                .Select(id => _prototypes.Index(id))
                .Where(job => job.SetPreference)
                .ToArray();

            if (jobs.Length == 0)
                continue;

            Array.Sort(jobs, JobUIComparer.Instance);

            // A filled bar with the department in small capitals, as the roles are grouped in the equipment screen.
            list.AddChild(new PanelContainer
            {
                PanelOverride = ForgeLoadoutColors.Box(ForgeLoadoutColors.Bar, ForgeLoadoutColors.Bar),
                Margin = new Thickness(0, list.ChildCount == 0 ? 0 : 8, 0, 2),
                Children =
                {
                    new Label
                    {
                        Text = Loc.GetString(department.Name).ToUpperInvariant(),
                        Margin = new Thickness(6, 2),
                        ModulateSelfOverride = ForgeLoadoutColors.Muted,
                        StyleClasses = { "LabelSubText" },
                    },
                },
            });

            foreach (var job in jobs)
            {
                list.AddChild(BuildRoleRow(job));
            }
        }

        return list;
    }

    private Control BuildRoleRow(JobPrototype job)
    {
        var panel = new PanelContainer();
        var chip = new Label { VerticalAlignment = Control.VAlignment.Center, StyleClasses = { "LabelSubText" } };
        var icon = new TextureRect
        {
            TextureScale = new Vector2(2, 2),
            VerticalAlignment = Control.VAlignment.Center,
            Texture = _entities.System<SpriteSystem>().Frame0(_prototypes.Index(job.Icon).Icon),
        };

        panel.AddChild(new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            SeparationOverride = 6,
            Margin = new Thickness(4, 2),
            Children =
            {
                icon,
                new Label { Text = job.LocalizedName, ClipText = true, HorizontalExpand = true, VerticalAlignment = Control.VAlignment.Center },
                chip,
            },
        });

        var button = new ContainerButton { MinHeight = 32, RectClipContent = true, Children = { panel } };
        button.OnPressed += _ => SelectJob(job);
        button.OnMouseEntered += _ => RefreshRoles();
        button.OnMouseExited += _ => RefreshRoles();
        _roleRows.Add((job, button, panel, chip));
        return button;
    }

    #endregion

    #region Roles

    /// <summary>Switches the window to a role: its loadout, slots and character.</summary>
    public void SelectJob(JobPrototype job)
    {
        _job = job;
        _query = string.Empty;
        _search.Clear();
        _hint = null;
        _group = null;

        var roleId = LoadoutSystem.GetJobPrototype(job.ID);
        _role = _prototypes.TryIndex<RoleLoadoutPrototype>(roleId, out var role) ? role : null;
        _loadout = _role != null ? _loadoutFor(job.ID) : null;

        _doll.Orphan();
        _slotColumn.RemoveAllChildren();
        _optionList.RemoveAllChildren();
        _slots.Clear();
        _rows.Clear();
        _icons.Clear();

        Catalog = null;
        if (_role != null && _loadout != null)
        {
            Catalog = new LoadoutCatalog(Profile, _loadout, _role, _session, _collection);
            Catalog.Sync(_loadout, Profile.BankBalance);

            if (!_initial.ContainsKey(job.ID))
            {
                _initial[job.ID] = _loadout.SelectedLoadouts.ToDictionary(
                    p => p.Key,
                    p => p.Value.Select(l => l.Prototype).ToList());
            }
        }

        BuildSlots(_slotColumn);
        BuildSections();
        RebuildRows();
        OnJobSelected?.Invoke(job);
        RebuildDoll();

        if (Catalog is { Groups.Count: > 0 })
            OpenGroup(Catalog.Groups.FirstOrDefault(g => g.NeedsPick || g.UnaffordableCount > 0) ?? Catalog.Groups[0]);
        else
            RefreshAll();
    }

    /// <summary>Takes the editor's answer to a change: the profile with the change applied and the open role's loadout.</summary>
    public void Refresh(HumanoidCharacterProfile profile, RoleLoadout? loadout)
    {
        Profile = profile;
        _loadout = loadout;

        if (Catalog != null && loadout != null)
        {
            Catalog.Sync(loadout, Profile.BankBalance);
            RebuildDoll();
        }

        RefreshAll();
    }

    private void RefreshRoles()
    {
        foreach (var (job, button, panel, chip) in _roleRows)
        {
            var open = _job == job;
            var locked = _lockReason(job) != null;
            var priority = Profile.JobPriorities.GetValueOrDefault(job.ID, JobPriority.Never);

            var border = open ? ForgeLoadoutColors.Accent : ForgeLoadoutColors.Border;
            var fill = open
                ? ForgeLoadoutColors.AccentFill
                : button.DrawMode == BaseButton.DrawModeEnum.Hover ? ForgeLoadoutColors.CellHover : ForgeLoadoutColors.Cell;
            panel.PanelOverride = ForgeLoadoutColors.Box(fill, border);

            button.Modulate = locked ? LoadoutTones.Dimmed : Color.White;
            button.ToolTip = locked ? _lockReason(job)?.ToString() : job.LocalizedDescription;

            chip.Text = priority == JobPriority.Never
                ? string.Empty
                : Loc.GetString(Priorities.First(p => p.Priority == priority).Key);
            chip.ModulateSelfOverride = PriorityTone(priority);
        }
    }

    private static Color PriorityTone(JobPriority priority) => priority switch
    {
        JobPriority.High => ForgeLoadoutColors.Accent,
        JobPriority.Medium => ForgeLoadoutColors.Caution,
        JobPriority.Low => Color.FromHex("#6fa8dc"),
        _ => ForgeLoadoutColors.Muted,
    };

    private void RefreshPriority()
    {
        if (_job == null)
            return;

        var current = Profile.JobPriorities.GetValueOrDefault(_job.ID, JobPriority.Never);
        var reason = _lockReason(_job);

        for (var i = 0; i < _priorityButtons.Count; i++)
        {
            _priorityButtons[i].Pressed = Priorities[i].Priority == current;
            var tone = PriorityTone(Priorities[i].Priority);
            _priorityButtons[i].Label.FontColorOverride = _priorityButtons[i].Pressed ? tone : tone.WithAlpha(0.6f);
            _priorityButtons[i].Disabled = reason != null;
        }

        _lockedLabel.Visible = reason != null;
        _lockedLabel.Text = reason?.ToString() ?? string.Empty;
    }

    #endregion

    #region Slots

    private void BuildSlots(BoxContainer column)
    {
        // Each group claims the doll slot of the equipment slot it fills; one that finds it taken, or fills none
        // (weapons, tools, ranks), goes to the row under the doll.
        var left = Column();
        var right = Column();
        var extras = new List<ForgeLoadoutSlot>();
        var byKind = new Dictionary<string, LoadoutGroupView>();

        foreach (var group in Catalog?.Groups ?? new List<LoadoutGroupView>())
        {
            var kind = DominantKind(group);
            if (kind != null && (LeftKinds.Contains(kind) || RightKinds.Contains(kind)) && byKind.TryAdd(kind, group))
                continue;

            extras.Add(MakeSlot(group, null));
        }

        // Slots with no place on the body are split between two outer columns, so nothing hangs under the character.
        var extraLeft = Column();
        var extraRight = Column();
        for (var i = 0; i < extras.Count; i++)
        {
            (i < (extras.Count + 1) / 2 ? extraLeft : extraRight).AddChild(extras[i]);
        }

        var frame = new ForgeGridPanel { HorizontalAlignment = Control.HAlignment.Center, Children = { _doll } };
        var links = new ForgeLinkLayer(frame);

        void Place(BoxContainer column, string kind, bool onLeft)
        {
            if (byKind.TryGetValue(kind, out var group))
            {
                var slot = MakeSlot(group, kind);
                column.AddChild(slot);
                links.Add(slot.Cell, onLeft, () => slot.LinkColor);
            }
            else
            {
                var empty = new ForgeLoadoutEmptySlot(kind);
                column.AddChild(empty);
                links.Add(empty.Cell, onLeft, () => Color.Transparent);
            }
        }

        foreach (var kind in LeftKinds)
        {
            Place(left, kind, true);
        }

        foreach (var kind in RightKinds)
        {
            Place(right, kind, false);
        }

        var turnLeft = new Button { Text = "◄", MinWidth = 40 };
        var turnRight = new Button { Text = "►", MinWidth = 40 };
        turnLeft.OnPressed += _ => TurnDoll(-1);
        turnRight.OnPressed += _ => TurnDoll(1);

        var middle = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            HorizontalAlignment = Control.HAlignment.Center,
            VerticalAlignment = Control.VAlignment.Center,
            SeparationOverride = 4,
            Children =
            {
                frame,
                new BoxContainer
                {
                    Orientation = BoxContainer.LayoutOrientation.Horizontal,
                    HorizontalAlignment = Control.HAlignment.Center,
                    SeparationOverride = 4,
                    Children = { turnLeft, turnRight },
                },
            },
        };

        // The doll goes up first: it is reused between roles and must not still sit in the old layout.
        column.AddChild(new Control { HorizontalAlignment = Control.HAlignment.Center, Children = { links, new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            HorizontalAlignment = Control.HAlignment.Center,
            SeparationOverride = 18,
            Children = { extraLeft, left, middle, right, extraRight },
        } } });

        static BoxContainer Column() => new()
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 4,
            VerticalAlignment = Control.VAlignment.Center,
        };
    }

    private ForgeLoadoutSlot MakeSlot(LoadoutGroupView group, string? kind)
    {
        var slot = new ForgeLoadoutSlot(group, _icons, kind);
        slot.OnPressed += _ => OpenGroup(group);
        _slots.Add(slot);
        return slot;
    }

    /// <summary>The equipment slot most of a group's loadouts fill, or null for groups placed by name.</summary>
    private string? DominantKind(LoadoutGroupView group)
    {
        if (LoadoutCategorizer.NameCategories.ContainsKey(group.Proto.Name.Id))
            return null;

        var counts = new Dictionary<string, int>();
        foreach (var id in LoadoutCategorizer.Items(group.Proto, _prototypes))
        {
            if (!_prototypes.TryIndex(id, out var loadout))
                continue;

            var kind = LoadoutCategorizer.Kind(loadout, _prototypes);
            counts[kind] = counts.GetValueOrDefault(kind) + 1;
        }

        return counts.Count == 0 ? null : counts.MaxBy(c => c.Value).Key;
    }

    private void TurnDoll(int step)
    {
        _dollTurn = ((_dollTurn + step) % 4 + 4) % 4;
        _doll.OverrideDirection = (Direction) (_dollTurn * 2);
    }

    /// <summary>Spawns the character in the role's gear with the current picks and shows it in the middle.</summary>
    private void RebuildDoll(RoleLoadout? overrideLoadout = null)
    {
        if (_dummy.IsValid())
            _entities.DeleteEntity(_dummy);

        _dummy = EntityUid.Invalid;
        _doll.SetEntity((EntityUid?) null);

        if (_job == null || !_prototypes.HasIndex(Profile.Species))
            return;

        var shown = overrideLoadout ?? _loadout;
        var withLoadout = shown != null ? Profile.WithLoadout(shown) : Profile;
        var controller = IoCManager.Resolve<IUserInterfaceManager>().GetUIController<LobbyUIController>();
        _dummy = controller.LoadProfileEntity(withLoadout, _job, true);
        _doll.SetEntity(_dummy);
    }

    #endregion

    #region Selecting

    /// <summary>Picks a loadout, or drops it if held, through the events the editor listens to.</summary>
    public bool TrySelect(LoadoutEntry entry)
    {
        if (_job == null || _loadout == null)
            return false;

        var group = entry.Group;
        if (!_loadout.SelectedLoadouts.TryGetValue(group.Id, out var held))
            return false;

        if (held.Any(l => l.Prototype == entry.Id))
        {
            if (held.Count <= group.Min)
            {
                SetHint(group.Single
                    ? Loc.GetString("forge-loadout-hint-required")
                    : Loc.GetString("forge-loadout-hint-required-multi", ("min", group.Min)));
                return false;
            }

            _hint = null;
            RaiseUnpressed(_job.ID, group.Id, entry.Id);
            return true;
        }

        if (entry.Locked)
            return false;

        if (!group.Single && held.Count >= group.Max)
        {
            SetHint(Loc.GetString("forge-loadout-hint-full", ("max", group.Max)));
            return false;
        }

        _hint = null;
        RaisePressed(_job.ID, group.Id, entry.Id);
        return true;
    }

    private void OnRowPressed(ForgeLoadoutOptionRow row)
    {
        if (_job == null)
            return;

        if (row.NothingFor is { } group)
        {
            _hint = null;
            foreach (var pick in group.Picks.ToList())
            {
                RaiseUnpressed(_job.ID, group.Id, pick.Id);
            }

            return;
        }

        if (row.Entry != null)
            TrySelect(row.Entry);
    }

    /// <summary>Puts the open role's picks back as they were when the window first showed it.</summary>
    /// <summary>Dresses the doll in the hovered item for a moment; at most once per three seconds.</summary>
    private void OnRowHovered(ForgeLoadoutOptionRow row)
    {
        // Remembered even when throttled: FrameUpdate applies it once the cooldown ends, if the cursor is still there.
        _pendingRow = row;
        TryPreview();
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        if (_pendingRow != null)
            TryPreview();
    }

    private void TryPreview()
    {
        var row = _pendingRow;
        if (row?.Entry is not { Locked: false, Selected: false } entry || _loadout == null || _job == null)
        {
            _pendingRow = null;
            return;
        }

        if (_timing.RealTime < _nextPreview)
            return;

        _pendingRow = null;
        var copy = _loadout.Clone();
        if (!copy.AddLoadout(entry.Group.Id, entry.Id, _prototypes))
            return;

        _nextPreview = _timing.RealTime + TimeSpan.FromSeconds(3);
        _previewing = true;
        RebuildDoll(copy);
    }

    private void EndPreview()
    {
        _pendingRow = null;
        if (!_previewing)
            return;

        _previewing = false;
        RebuildDoll();
    }

    /// <summary>Returns one group to the picks the role had when it was opened.</summary>
    private void ResetGroup(LoadoutGroupView group)
    {
        if (_job == null || !_initial.TryGetValue(_job.ID, out var initial))
            return;

        _hint = null;
        var wanted = initial.GetValueOrDefault(group.Id) ?? new List<ProtoId<LoadoutPrototype>>();

        foreach (var id in wanted.Where(id => group.Picks.All(p => p.Id != id)).ToList())
        {
            if (group.Entries.Any(e => e.Id == id))
                RaisePressed(_job.ID, group.Id, id);
        }

        foreach (var pick in group.Picks.Where(p => !wanted.Contains(p.Id)).ToList())
        {
            RaiseUnpressed(_job.ID, group.Id, pick.Id);
        }
    }

    private void ResetToInitial()
    {
        if (_job == null || Catalog == null || !_initial.TryGetValue(_job.ID, out var initial))
            return;

        _hint = null;

        // Add first: a single-pick group swaps on add, and a required one would refuse to drop its last pick.
        foreach (var group in Catalog.Groups)
        {
            var wanted = initial.GetValueOrDefault(group.Id) ?? new List<ProtoId<LoadoutPrototype>>();
            foreach (var id in wanted.Where(id => group.Picks.All(p => p.Id != id)))
            {
                if (group.Entries.Any(e => e.Id == id))
                    RaisePressed(_job.ID, group.Id, id);
            }
        }

        foreach (var group in Catalog.Groups)
        {
            var wanted = initial.GetValueOrDefault(group.Id) ?? new List<ProtoId<LoadoutPrototype>>();
            foreach (var pick in group.Picks.Where(p => !wanted.Contains(p.Id)).ToList())
            {
                RaiseUnpressed(_job.ID, group.Id, pick.Id);
            }
        }
    }

    private void SetHint(string text)
    {
        _hint = text;
        RefreshGroupHeader();
    }

    #endregion

    #region Navigation

    /// <summary>Opens a group in the inventory column and closes the others; null closes them all.</summary>
    public void OpenGroup(LoadoutGroupView? group)
    {
        var wasSearching = Searching;
        if (wasSearching)
        {
            _search.Clear();
            _query = string.Empty;
        }

        _group = group;
        _hint = null;

        RebuildRows();

        foreach (var section in _sections)
        {
            section.SetOpen(section.Group == group);
        }

        RefreshAll();
    }

    public void SetQuery(string text)
    {
        _query = text.Trim().ToLowerInvariant();
        _hint = null;
        RebuildRows();
        RefreshAll();
    }

    #endregion

    #region Refreshing

    /// <summary>Builds one collapsible section per group; they are kept for the role and shown when there is no search.</summary>
    private void BuildSections()
    {
        _sections.Clear();
        foreach (var group in Catalog?.Groups ?? new List<LoadoutGroupView>())
        {
            var section = new ForgeLoadoutSection(group, _icons);
            section.OnToggle += () => OpenGroup(group);
            section.OnRowPressed += OnRowPressed;
            section.OnRowHovered += OnRowHovered;
            section.OnRowUnhovered += _ => EndPreview();
            section.OnReset += () => ResetGroup(group);
            _sections.Add(section);
        }
    }

    /// <summary>Shows the matches of a search from every group, or the group sections when there is none.</summary>
    private void RebuildRows()
    {
        _optionList.RemoveAllChildren();
        _rows.Clear();

        if (Catalog == null)
            return;

        if (Searching)
        {
            foreach (var entry in Catalog.Search(_query))
            {
                var row = new ForgeLoadoutOptionRow(entry, null, _icons);
                row.OnPressed += _ => OnRowPressed(row);
                _rows.Add(row);
                _optionList.AddChild(row);
            }

            return;
        }

        // Only the group picked with its slot is listed; the others would just stretch the column.
        foreach (var section in _sections)
        {
            if (section.Group == _group)
                _optionList.AddChild(section);
        }

        if (_optionList.ChildCount == 0)
        {
            _optionList.AddChild(new Label
            {
                Text = Loc.GetString("forge-loadout-pick-slot"),
                ModulateSelfOverride = ForgeLoadoutColors.Muted,
                Margin = new Thickness(4, 8),
            });
        }
    }

    private void RefreshAll()
    {
        foreach (var slot in _slots)
        {
            slot.Refresh();
            slot.SetOpen(!Searching && slot.Group == _group);
        }

        foreach (var section in _sections)
        {
            section.Refresh();
        }

        foreach (var row in _rows)
        {
            row.Refresh();
        }

        _roleLabel.Text = _job != null ? $"// {_job.LocalizedName}" : string.Empty;

        var hasNames = _role?.CanCustomizeName == true;
        _nameBox.Visible = hasNames;
        if (hasNames)
        {
            _nameEdit.PlaceHolder = Loc.GetString(_role!.NameDataset == null
                ? "forge-loadout-name-placeholder"
                : "forge-loadout-name-placeholder-dataset");
            _nameEdit.IsValid = text => text.Length <= HumanoidCharacterProfile.MaxLoadoutNameLength;
            if (!_nameEdit.HasKeyboardFocus())
                _nameEdit.Text = _loadout?.EntityName ?? string.Empty;
        }

        _customTitle.Visible = !_singleRole && _job != null && _prototypes.HasIndex<CustomJobTitlePrototype>(LoadoutSystem.GetJobPrototype(_job.ID));
        _search.Visible = Catalog is { Groups.Count: > 0 };
        _reset.Disabled = Catalog == null;

        RefreshRoles();
        RefreshPriority();
        RefreshHeader();
        RefreshGroupHeader();
    }

    private void RefreshHeader()
    {
        if (Catalog == null)
        {
            _budget.Text = string.Empty;
            _budgetBar.Value = 0;
            _status.Text = Loc.GetString("forge-loadout-no-options");
            _status.ModulateSelfOverride = ForgeLoadoutColors.Muted;
            return;
        }

        var needs = Catalog.Groups.Count(g => g.NeedsPick);
        var unaffordable = Catalog.Groups.Sum(g => g.UnaffordableCount);

        _budget.Text = Loc.GetString("forge-loadout-budget",
            ("cost", BankSystemExtensions.ToSpesoString(Catalog.Cost)),
            ("balance", BankSystemExtensions.ToSpesoString(Catalog.Balance)));
        _budget.ModulateSelfOverride = Catalog.Cost > Catalog.Balance ? ForgeLoadoutColors.Danger : null;
        _budgetBar.Value = Catalog.Cost <= 0
            ? 0
            : Catalog.Balance > 0 ? Math.Clamp((float) Catalog.Cost / Catalog.Balance, 0, 1) : 1;

        if (needs > 0)
        {
            _status.Text = Loc.GetString("forge-loadout-status-pick", ("count", needs));
            _status.ModulateSelfOverride = ForgeLoadoutColors.Danger;
        }
        else if (unaffordable > 0)
        {
            _status.Text = Loc.GetString("forge-loadout-status-unaffordable", ("count", unaffordable));
            _status.ModulateSelfOverride = ForgeLoadoutColors.Danger;
        }
        else
        {
            _status.Text = Loc.GetString("forge-loadout-status-ok");
            _status.ModulateSelfOverride = ForgeLoadoutColors.Muted;
        }
    }

    private void RefreshGroupHeader()
    {
        _hintLabel.Text = _hint ?? string.Empty;
        _hintLabel.ModulateSelfOverride = ForgeLoadoutColors.Caution;

        if (Catalog == null || Catalog.Groups.Count == 0)
        {
            _heading.Text = Loc.GetString("forge-loadout-no-options");
            _limit.Text = string.Empty;
            return;
        }

        if (Searching)
        {
            _heading.Text = Loc.GetString("forge-loadout-search-heading");
            _limit.Text = Loc.GetString("forge-loadout-search-count", ("count", _rows.Count));
            return;
        }

        _heading.Text = Loc.GetString("forge-loadout-inventory");
        _limit.Text = string.Empty;
    }

    #endregion
    protected override void EnteredTree()
    {
        base.EnteredTree();

        // Coming back after the editor was closed: the preview entities were deleted on leaving.
        if (!_cleaned)
            return;

        _cleaned = false;
        if (_job != null)
            SelectJob(_job);
    }

    protected override void ExitedTree()
    {
        base.ExitedTree();
        Cleanup();
    }

    /// <summary>Deletes the preview entities. Run on leaving the tree, since the editor drops the panel without telling it.</summary>
    public void Cleanup()
    {
        if (_cleaned)
            return;

        _cleaned = true;
        _icons.Clear();
        if (_dummy.IsValid())
            _entities.DeleteEntity(_dummy);

        _dummy = EntityUid.Invalid;
        _doll.SetEntity((EntityUid?) null);
    }
}
