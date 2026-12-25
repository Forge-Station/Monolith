using Content.Shared._WF.CCVar;
using Content.Client._Forge.UserInterface;
using System.Linq;
using System.Numerics;
using Content.Client._Mono.Company;
using Content.Shared._Forge.CCVars;
using Content.Shared._Forge.Company;
using Content.Shared._Mono.CCVar;
using Content.Shared._Mono.Company;
using Content.Shared.StatusIcon;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Configuration;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using static Robust.Client.UserInterface.Controls.BoxContainer;

namespace Content.Client._Forge.Company;

/// <summary>
/// The company tab of the character editor, built like the company PDA: a catalog with emblems on the left,
/// the chosen company's card on the right, a sector map, invites, and the leader's public word.
/// Membership actions work on the selected character, as in the PDA; the edited profile only picks its affiliation.
/// </summary>
public sealed partial class CompanyProfileTab : BoxContainer
{
    [Dependency] private readonly CompanyManager _companies = default!;
    [Dependency] private readonly IPrototypeManager _proto = default!;
    [Dependency] private readonly IConfigurationManager _cfg = default!;
    [Dependency] private readonly IEntityManager _entities = default!;
    [Dependency] private readonly Robust.Client.Player.IPlayerManager _localPlayer = default!;

    private static readonly Color WarColor = CompanyDiplomacyMapControl.WarColor;
    private static readonly Color AllyColor = CompanyDiplomacyMapControl.AllianceColor;
    private static readonly Color GoldColor = Color.FromHex("#d9b44a");

    /// <summary>The player picked a company for this profile ("None" to leave).</summary>
    public event Action<string>? OnCompanyChosen;

    private readonly CompanyManagementStyles _styles;
    private readonly CompanyDiplomacyMapControl _map = new();
    private readonly BoxContainer _banner = new() { Orientation = LayoutOrientation.Vertical, SeparationOverride = 4 };
    private readonly BoxContainer _toolbar = new() { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 4 };
    private readonly BoxContainer _list = new() { Orientation = LayoutOrientation.Vertical, SeparationOverride = 3 };
    private readonly BoxContainer _detail = new() { Orientation = LayoutOrientation.Vertical, SeparationOverride = 4, Margin = new Thickness(4) };
    private readonly BoxContainer _catalogView = new() { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 8, VerticalExpand = true };
    private readonly PanelContainer _mapView;
    private readonly PanelContainer _listPanel;
    private readonly PanelContainer _detailPanel;
    private readonly ScrollContainer _detailScroll = new() { HScrollEnabled = false, HorizontalExpand = true, VerticalExpand = true };
    private readonly LineEdit _search;

    private List<CompanyPrototype> _catalog = new();
    private string _current = "None";
    private string? _selected;
    private View _view = View.Catalog;
    private bool _editingText;
    private string? _textDraft;
    private string _inviteDraft = string.Empty;

    public CompanyProfileTab()
    {
        IoCManager.InjectDependencies(this);
        Orientation = LayoutOrientation.Vertical;
        SeparationOverride = 6;
        HorizontalExpand = true;
        VerticalExpand = true;

        _styles = new CompanyManagementStyles(
            IoCManager.Resolve<IResourceCache>(),
            IoCManager.Resolve<IUserInterfaceManager>(),
            ResolvePalette());
        Stylesheet = _styles.CreateFragmentStylesheet();

        _search = _styles.MakeLineEdit(Loc.GetString("company-ui-lobby-search"));
        _search.OnTextChanged += _ => RebuildList();

        AddChild(_banner);
        AddChild(_toolbar);

        var listColumn = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 4, Margin = new Thickness(4) };
        listColumn.AddChild(_search);
        var listScroll = new ScrollContainer { HScrollEnabled = false, VerticalExpand = true };
        listScroll.AddChild(_list);
        listColumn.AddChild(listScroll);
        var listPanel = _listPanel = _styles.MakeListPanel(listColumn);
        listPanel.HorizontalExpand = false;
        listPanel.SetWidth = 360;
        _catalogView.AddChild(listPanel);

        _detailScroll.AddChild(_detail);
        var detailPanel = _detailPanel = _styles.MakeListPanel(_detailScroll);
        _catalogView.AddChild(detailPanel);
        AddChild(_catalogView);

        _mapView = new PanelContainer
        {
            HorizontalExpand = true,
            VerticalExpand = true,
            Visible = false,
        };
        _mapView.AddChild(_map);
        AddChild(_mapView);
        _companyScroll.AddChild(_companyBody);
        _companyView.AddChild(_companyScroll);
        AddChild(_companyView);

        ApplyPanelColors();
        _map.SetTexts(new CompanyDiplomacyMapControl.Texts
        {
            War = Loc.GetString("company-ui-map-legend-war"),
            Alliance = Loc.GetString("company-ui-map-legend-alliance"),
            Pending = Loc.GetString("company-ui-map-legend-pending"),
            Others = Loc.GetString("company-ui-map-legend-others"),
            Hint = Loc.GetString("company-ui-lobby-map-hint"),
            Inner = Loc.GetString("company-ui-map-ring-inner"),
            Outer = Loc.GetString("company-ui-map-ring-outer"),
        });
        _map.OnSelected += id =>
        {
            _selected = id;
            _view = View.Catalog;
            Rebuild();
        };

        RebuildCatalog();
        Rebuild();
    }

    private CompanyUiPalettePrototype ResolvePalette()
    {
        var id = _cfg.GetCVar(ForgeCCVars.CompanyUiPalette);
        // A player who kept the default palette gets the colours of the Jobs tab; a picked one is respected.
        if (id != CompanyManagementStyles.DefaultPaletteId &&
            _proto.TryIndex<CompanyUiPalettePrototype>(id, out var palette) && !palette.RequiresSponsor)
        {
            return palette;
        }

        if (id == CompanyManagementStyles.DefaultPaletteId)
            return SkinPalette();

        return _proto.Index<CompanyUiPalettePrototype>(CompanyManagementStyles.DefaultPaletteId);
    }

    private static CompanyUiPalettePrototype SkinPalette()
    {
        var p = ForgePanelPalette.Current;
        var text = Color.FromHex("#d8dde0");
        return new CompanyUiPalettePrototype
        {
            ContentBackground = p.Panel,
            ContentBorder = p.Border,
            Divider = p.Border,
            ListPanelBackground = p.Panel,
            ListPanelBorder = p.Border,
            CreateSquadPanelBackground = p.Cell,
            CreateSquadPanelBorder = p.Border,
            CardBackground = p.Cell,
            CardBorder = p.Border,
            EntryBackground = p.Cell,
            EntryBorder = p.Border,
            MemberAliveBackground = p.CellHover,
            MemberAliveBorder = p.Border,
            TabActive = p.Accent,
            TabInactive = p.Muted,
            Heading = p.Accent,
            Text = text,
            SubText = p.Muted,
            Placeholder = p.Muted.WithAlpha(0.7f),
            ButtonBackground = p.Bar,
            ButtonBorder = p.Border,
            LineEditBackground = p.Cell,
            OptionBackground = p.Cell,
            TabActiveBackground = p.AccentFill,
            TabInactiveBackground = p.Cell,
            PanelBackground = p.Panel,
        };
    }

    /// <summary>Recolours the tab after the player switches the UI skin.</summary>
    private void OnSkinChanged(string skin)
    {
        // Deferred: the global stylesheet this one copies is rebuilt by another subscriber of the same setting.
        UserInterfaceManager.DeferAction(() =>
        {
            _styles.SetPalette(ResolvePalette());
            Stylesheet = _styles.CreateFragmentStylesheet();
            ApplyPanelColors();
            Rebuild();
        });
    }

    private void ApplyPanelColors()
    {
        foreach (var panel in new[] { _listPanel, _detailPanel, _mapView })
        {
            panel.PanelOverride = _styles.MakePanelBox(_styles.Theme.ListPanelBackground, _styles.Theme.ListPanelBorder, 1, new Thickness(2));
        }

        _map.SetTheme(
            _styles.Inner.GetRegularFont(12),
            _styles.Inner.GetRegularFont(10),
            _styles.Inner.GetBoldFont(12),
            _styles.Theme.ListPanelBackground,
            _styles.Theme.Divider,
            _styles.Theme.Text,
            _styles.Theme.SubText);
    }

    protected override void EnteredTree()
    {
        base.EnteredTree();
        _cfg.OnValueChanged(WolfgateCVars.UiStyle, OnSkinChanged);
        _companies.CatalogUpdated += OnCatalogUpdated;
        _companies.LobbyUpdated += Rebuild;
        _companies.SendLobby(CompanyLobbyAction.Refresh);
    }

    protected override void ExitedTree()
    {
        base.ExitedTree();
        _cfg.UnsubValueChanged(WolfgateCVars.UiStyle, OnSkinChanged);
        _companies.CatalogUpdated -= OnCatalogUpdated;
        _companies.LobbyUpdated -= Rebuild;
    }

    private void OnCatalogUpdated()
    {
        RebuildCatalog();
        Rebuild();
    }

    /// <summary>The company the edited profile belongs to.</summary>
    public void SetCurrent(string companyId)
    {
        _current = string.IsNullOrEmpty(companyId) ? "None" : companyId;
        _selected ??= _current;
        // Another character may have been picked, and the membership is per character.
        if (IsInsideTree)
            _companies.SendLobby(CompanyLobbyAction.Refresh);
        Rebuild();
    }

    private void RebuildCatalog()
    {
        _catalog = _proto.EnumeratePrototypes<CompanyPrototype>()
            .Where(c => !c.Disabled && !c.Hidden)
            .OrderBy(c => c.ID == "None" ? 0 : 1)
            .ThenBy(c => c.Name, StringComparer.Ordinal)
            .ToList();
    }

    private void Rebuild()
    {
        RebuildBanner();
        RebuildToolbar();
        var lobby = _companies.LobbyState;
        if (_view == View.Company && (lobby == null || lobby.CompanyId.Length == 0))
            _view = View.Catalog;

        _catalogView.Visible = _view == View.Catalog;
        _mapView.Visible = _view == View.Map;
        _companyView.Visible = _view == View.Company;
        if (_view == View.Map)
            RebuildMap();
        if (_view == View.Company)
            RebuildCompanyView(lobby!);
        RebuildList();
        RebuildDetail();
    }

    // ---- top: incoming invites and the reply to the last action ----

    private void RebuildBanner()
    {
        _banner.RemoveAllChildren();
        var state = _companies.LobbyState;
        if (state == null)
            return;

        if (state.Notice.Length > 0 && Loc.TryGetString(state.Notice, out var notice))
            _banner.AddChild(Stripe(GoldColor, _styles.MakeText(notice)));

        foreach (var invite in state.Invites.Where(i => i.Incoming))
        {
            var body = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 0 };
            body.AddChild(new Label
            {
                Text = Loc.GetString("company-ui-lobby-invite-title", ("company", Display(invite.CompanyName))),
                FontColorOverride = GoldColor,
            });
            body.AddChild(_styles.MakeText(Loc.GetString("company-ui-lobby-invite-body",
                ("from", invite.OtherName),
                ("character", state.CharacterName)), _styles.Theme.SubText));

            var buttons = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 4 };
            var id = invite.Id;
            var accept = _styles.MakeButton(Loc.GetString("company-ui-lobby-accept"));
            accept.Disabled = state.CompanyId.Length > 0;
            if (accept.Disabled)
                accept.ToolTip = Loc.GetString("company-lobby-already-member");
            accept.OnPressed += _ => _companies.SendLobby(CompanyLobbyAction.AcceptInvite, inviteId: id);
            buttons.AddChild(accept);
            var decline = _styles.MakeButton(Loc.GetString("company-ui-lobby-decline"));
            decline.OnPressed += _ => _companies.SendLobby(CompanyLobbyAction.DeclineInvite, inviteId: id);
            buttons.AddChild(decline);
            _banner.AddChild(Stripe(GoldColor, body, buttons));
        }
    }

    // ---- toolbar: catalog / map, the profile's company ----

    private void RebuildToolbar()
    {
        _toolbar.RemoveAllChildren();
        _toolbar.AddChild(Mode(Loc.GetString("company-ui-lobby-catalog"), _view == View.Catalog, () => _view = View.Catalog));
        _toolbar.AddChild(Mode(Loc.GetString("company-ui-relations-map"), _view == View.Map, () => _view = View.Map));
        if (_companies.LobbyState is { CompanyId.Length: > 0 } lobby &&
            _proto.TryIndex<CompanyPrototype>(lobby.CompanyId, out var mine))
        {
            _toolbar.AddChild(Mode(Loc.GetString("company-ui-lobby-mine", ("company", mine.Name)), _view == View.Company, () => _view = View.Company));
        }
        _toolbar.AddChild(new Control { HorizontalExpand = true });

        // A membership outranks the profile's pick: a faction is never stored in the profile.
        var shown = _companies.LobbyState is { CompanyId.Length: > 0 } state ? state.CompanyId : _current;
        var current = _proto.TryIndex<CompanyPrototype>(shown, out var proto) && shown != "None"
            ? Loc.GetString("company-ui-lobby-profile-company", ("company", proto.Name))
            : Loc.GetString("company-ui-lobby-profile-none");
        _toolbar.AddChild(new Label { Text = current, FontColorOverride = _styles.Theme.SubText, VerticalAlignment = VAlignment.Center });
    }

    private Button Mode(string text, bool active, Action select)
    {
        var button = _styles.MakeButton(text);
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
            if (active)
                return;
            select();
            Rebuild();
        };
        return button;
    }

    // ---- left: the catalog ----

    private void RebuildList()
    {
        _list.RemoveAllChildren();
        var filter = _search.Text.Trim();
        foreach (var company in _catalog)
        {
            if (filter.Length > 0 && !company.Name.Contains(filter, StringComparison.OrdinalIgnoreCase))
                continue;

            _list.AddChild(ListRow(company));
        }
    }

    private Control ListRow(CompanyPrototype company)
    {
        var selected = company.ID == (_selected ?? _current);
        var row = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 8 };
        row.AddChild(Emblem(company, 32));

        var text = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 0, HorizontalExpand = true };
        text.AddChild(new Label
        {
            Text = company.Name,
            ClipText = true,
            FontColorOverride = selected ? _styles.Theme.Heading : _styles.Theme.Text,
        });
        var (status, color) = Status(company);
        var sub = status;
        if (company.ID != "None" && _companies.GetMemberCount(company.ID) is { } members and > 0)
            sub = Loc.GetString("company-ui-lobby-row-sub", ("status", status), ("count", members));
        // Status and tags share the second line so the name keeps the full width.
        var subRow = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 6 };
        subRow.AddChild(new Label { Text = sub, FontColorOverride = color, ClipText = true, HorizontalExpand = true });
        if (_companies.GetRelations(company.ID).Any(r => r.Kind == CompanyRelationKind.War))
            subRow.AddChild(new Label { Text = Loc.GetString("company-ui-lobby-war-tag"), FontColorOverride = WarColor, ToolTip = Loc.GetString("company-ui-lobby-at-war") });
        if (company.ID == _current && company.ID != "None")
            subRow.AddChild(new Label { Text = Loc.GetString("company-ui-lobby-yours-tag"), FontColorOverride = GoldColor, ToolTip = Loc.GetString("company-ui-lobby-yours") });
        text.AddChild(subRow);
        row.AddChild(text);


        var button = new Button { HorizontalExpand = true };
        button.StyleBoxOverride = _styles.MakePanelBox(
            selected ? _styles.Theme.CardBackground : _styles.Theme.EntryBackground,
            selected ? _styles.Theme.Heading : _styles.Theme.EntryBorder,
            1,
            new Thickness(6, 4, 6, 4));
        button.AddChild(row);
        var id = company.ID;
        button.OnPressed += _ =>
        {
            _selected = id;
            _editingText = false;
            Rebuild();
        };
        return button;
    }

    private (string Text, Color Color) Status(CompanyPrototype company)
    {
        if (company.ID == "None")
            return (Loc.GetString("company-ui-lobby-status-none"), _styles.Theme.SubText);
        if (company.ID == _companies.LobbyState?.CompanyId)
            return (Loc.GetString("company-ui-lobby-status-member"), GoldColor);
        if (_companies.CanJoin(company.ID))
            return (Loc.GetString("company-ui-lobby-status-open"), AllyColor);

        return (Loc.GetString("company-ui-lobby-status-invite"), _styles.Theme.SubText);
    }

    // ---- right: the company card ----

    private void RebuildDetail()
    {
        _detail.RemoveAllChildren();
        var company = _catalog.Find(c => c.ID == (_selected ?? _current)) ?? _catalog.FirstOrDefault();
        if (company == null)
            return;

        _detail.AddChild(Hero(company));
        if (company.ID == "None")
        {
            _detail.AddChild(_styles.MakeText(Loc.GetString("company-ui-lobby-none-description"), _styles.Theme.SubText));
            return;
        }

        var lobby = _companies.LobbyState;
        var ours = lobby != null && lobby.CompanyId == company.ID;

        AddPublicWord(company, ours && lobby!.CanEditText);
        AddDiplomacy(company);

        _detail.AddChild(_styles.MakeSection(Loc.GetString("company-ui-lobby-about")));
        var about = new RichTextLabel { HorizontalExpand = true };
        about.SetMessage(FormattedMessage.FromMarkupPermissive(!string.IsNullOrEmpty(company.Description)
            ? Loc.GetString(company.Description)
            : Loc.GetString("company-ui-lobby-none-description")));
        _detail.AddChild(about);

        if (!string.IsNullOrEmpty(company.Note))
        {
            var note = new RichTextLabel { HorizontalExpand = true };
            note.SetMessage(FormattedMessage.FromMarkupPermissive(Loc.GetString(company.Note)));
            _detail.AddChild(_styles.MakeCard(note));
        }

        if (ours)
        {
            var manage = _styles.MakeButton(Loc.GetString("company-ui-lobby-open-mine"));
            manage.HorizontalAlignment = HAlignment.Left;
            manage.OnPressed += _ =>
            {
                _view = View.Company;
                Rebuild();
            };
            _detail.AddChild(manage);
        }

        // Some prototypes point at art that was never shipped: skip it rather than log a fallback error.
        if (!string.IsNullOrEmpty(company.Image) &&
            IoCManager.Resolve<IResourceCache>().TryGetResource<TextureResource>(company.Image!, out var image))
        {
            _detail.AddChild(new TextureRect
            {
                Texture = image.Texture,
                Stretch = TextureRect.StretchMode.KeepAspectCentered,
                HorizontalAlignment = HAlignment.Center,
                MaxSize = new Vector2(500, 400),
                Margin = new Thickness(0, 8, 0, 0),
            });
        }
    }

    private Control Hero(CompanyPrototype company)
    {
        var card = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 8 };
        var root = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 12 };
        card.AddChild(root);
        root.AddChild(Emblem(company, 64));

        var text = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 2, HorizontalExpand = true };
        text.AddChild(new Label { Text = company.Name, StyleClasses = { "LabelHeading" }, FontColorOverride = _styles.Theme.Heading });

        var chips = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 6 };
        var (status, color) = Status(company);
        chips.AddChild(Chip(status, color));
        if (company.ID != "None" && _companies.GetMemberCount(company.ID) is { } members and > 0)
            chips.AddChild(Chip(Loc.GetString("company-ui-lobby-members", ("count", members)), _styles.Theme.SubText));
        // With the whitelist off (development preset) anyone may join, so a "closed" chip would mislead.
        if (company.ID != "None" && company.Whitelisted && _cfg.GetCVar(MonoCVars.CompanyWhitelist))
        {
            chips.AddChild(Chip(Loc.GetString(_companies.IsRecruitingOpen(company.ID)
                ? "company-ui-lobby-recruiting-open"
                : "company-ui-lobby-recruiting-closed"), _styles.Theme.SubText));
        }

        text.AddChild(chips);
        root.AddChild(text);

        var actions = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 8 };
        var hint = new Label { HorizontalExpand = true, VerticalAlignment = VAlignment.Center, FontColorOverride = _styles.Theme.SubText, ClipText = true };
        actions.AddChild(hint);

        // A membership is ended for real, and a company with ranks is joined for real too:
        // a profile pick would be dropped for a faction.
        var lobby = _companies.LobbyState;
        var member = company.ID != "None" && lobby?.CompanyId == company.ID;
        if (member || CompanyRanks.HasRanks(_proto, company.ID))
        {
            var elsewhere = !member && !string.IsNullOrEmpty(lobby?.CompanyId);
            var button = _styles.MakeButton(Loc.GetString(member ? "company-ui-lobby-leave" : "company-ui-lobby-pick"));
            var leader = member && lobby!.IsOwner;
            button.Disabled = lobby == null || elsewhere || leader || !member && !_companies.IsRecruitingOpen(company.ID);
            var id = company.ID;
            button.OnPressed += _ =>
            {
                _companies.SendLobby(new MsgCompanyLobbyRequest
                {
                    Action = member ? CompanyLobbyAction.Leave : CompanyLobbyAction.Join,
                    Text = id,
                });
                // The profile must not keep the company and join it again on spawn.
                if (!member)
                    return;

                Choose("None");
                _selected = id;
                Rebuild();
            };
            if (leader)
                hint.Text = Loc.GetString("company-leave-owner");
            else if (elsewhere)
                hint.Text = Loc.GetString("company-lobby-already-member");
            else if (!member && button.Disabled)
                hint.Text = Loc.GetString("company-ui-lobby-hint-closed");
            actions.AddChild(button);
            card.AddChild(actions);
        }
        // Picking the company for this profile, the same way the old dropdown did.
        else if (company.ID == _current && company.ID != "None")
        {
            var leave = _styles.MakeButton(Loc.GetString("company-ui-lobby-leave"));
            leave.ToolTip = Loc.GetString("company-ui-lobby-leave-tip");
            leave.OnPressed += _ => Choose("None");
            hint.Text = Loc.GetString("company-ui-lobby-hint-yours");
            actions.AddChild(leave);
            card.AddChild(actions);
        }
        else if (company.ID != _current)
        {
            var join = _styles.MakeButton(Loc.GetString(company.ID == "None" ? "company-ui-lobby-pick-none" : "company-ui-lobby-pick"));
            join.Disabled = !_companies.CanJoin(company.ID);
            join.ToolTip = Loc.GetString(join.Disabled ? "company-catalog-readonly" : "company-ui-lobby-pick-tip");
            var id = company.ID;
            join.OnPressed += _ => Choose(id);
            hint.Text = Loc.GetString(join.Disabled ? "company-ui-lobby-hint-closed" : "company-ui-lobby-hint-open");
            actions.AddChild(join);
            card.AddChild(actions);
        }

        return _styles.MakeCard(card);
    }

    private void Choose(string id)
    {
        _current = id;
        _selected = id;
        OnCompanyChosen?.Invoke(id);
        Rebuild();
    }

    /// <summary>The leader's own words: a recruiting call or rules, editable by whoever may edit the bulletin.</summary>
    private void AddPublicWord(CompanyPrototype company, bool canEdit)
    {
        var text = _companies.GetPublicText(company.ID);
        if (text.Length == 0 && !canEdit)
            return;

        _detail.AddChild(_styles.MakeSection(Loc.GetString("company-ui-lobby-word")));
        if (_editingText && canEdit)
        {
            var edit = new TextEdit
            {
                HorizontalExpand = true,
                MinHeight = 140,
                TextRope = new Rope.Leaf(_textDraft ?? text),
            };
            edit.OnTextChanged += _ => _textDraft = Rope.Collapse(edit.TextRope);
            _detail.AddChild(_styles.MakeCard(edit));

            var row = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 4 };
            row.AddChild(new Label
            {
                Text = Loc.GetString("company-ui-lobby-word-limit", ("max", CompanyOrgLimits.MaxPublicTextLength)),
                FontColorOverride = _styles.Theme.SubText,
                HorizontalExpand = true,
                VerticalAlignment = VAlignment.Center,
            });
            var save = _styles.MakeButton(Loc.GetString("company-ui-lobby-save"));
            save.OnPressed += _ =>
            {
                _companies.SendLobby(CompanyLobbyAction.SetPublicText, Rope.Collapse(edit.TextRope));
                _editingText = false;
                _textDraft = null;
                Rebuild();
            };
            row.AddChild(save);
            var cancel = _styles.MakeButton(Loc.GetString("company-ui-lobby-cancel"));
            cancel.OnPressed += _ =>
            {
                _editingText = false;
                _textDraft = null;
                Rebuild();
            };
            row.AddChild(cancel);
            _detail.AddChild(row);
            return;
        }

        var body = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 4 };
        // Player-written: shown as plain text, never parsed as markup.
        body.AddChild(_styles.MakeText(text.Length > 0 ? text : Loc.GetString("company-ui-lobby-word-empty"),
            text.Length > 0 ? _styles.Theme.Text : _styles.Theme.SubText));
        if (canEdit)
        {
            var editButton = _styles.MakeButton(Loc.GetString("company-ui-lobby-word-edit"));
            editButton.HorizontalAlignment = HAlignment.Right;
            editButton.OnPressed += _ =>
            {
                _editingText = true;
                Rebuild();
            };
            body.AddChild(editButton);
        }

        _detail.AddChild(Stripe(company.Color, body));
    }

    private void AddDiplomacy(CompanyPrototype company)
    {
        var relations = _companies.GetRelations(company.ID)
            .Where(r => _proto.TryIndex<CompanyPrototype>(r.OtherId, out var other) && !other.Hidden)
            .ToList();

        _detail.AddChild(_styles.MakeSection(Loc.GetString("company-ui-lobby-diplomacy")));
        if (relations.Count == 0)
        {
            _detail.AddChild(_styles.MakeText(Loc.GetString("company-catalog-diplomacy-none"), _styles.Theme.SubText));
            return;
        }

        AddRelationChips(relations, CompanyRelationKind.War, "company-ui-lobby-wars", WarColor);
        AddRelationChips(relations, CompanyRelationKind.Alliance, "company-ui-lobby-allies", AllyColor);
    }

    private void AddRelationChips(List<(string OtherId, CompanyRelationKind Kind)> relations, CompanyRelationKind kind, string title, Color color)
    {
        var of = relations.Where(r => r.Kind == kind).ToList();
        if (of.Count == 0)
            return;

        var row = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 4 };
        row.AddChild(new Label { Text = Loc.GetString(title), FontColorOverride = color, VerticalAlignment = VAlignment.Center });
        var flow = new GridContainer { Columns = 3, HorizontalExpand = true, HSeparationOverride = 4, VSeparationOverride = 4 };
        foreach (var (otherId, _) in of)
        {
            var other = _proto.Index<CompanyPrototype>(otherId);
            var chip = _styles.MakeButton(other.Name);
            chip.StyleBoxOverride = _styles.MakePanelBox(color.WithAlpha(0.15f), color, 1, new Thickness(6, 2, 6, 2));
            chip.Label.FontColorOverride = color;
            chip.ToolTip = Loc.GetString("company-ui-lobby-open-company");
            var id = otherId;
            chip.OnPressed += _ =>
            {
                _selected = id;
                Rebuild();
            };
            flow.AddChild(chip);
        }

        row.AddChild(flow);
        _detail.AddChild(row);
    }

    // ---- map ----

    private void RebuildMap()
    {
        var centreId = _current != "None" ? _current : _selected ?? _current;
        var centre = _catalog.Find(c => c.ID == centreId && c.ID != "None") ?? _catalog.FirstOrDefault(c => c.ID != "None");
        if (centre == null)
            return;

        var self = MapNode(centre, CompanyRelationKind.Neutral);
        var ours = _companies.GetRelations(centre.ID).ToDictionary(r => r.OtherId, r => r.Kind);
        var nodes = _catalog
            .Where(c => c.ID != "None" && c.ID != centre.ID)
            .Select(c => MapNode(c, ours.GetValueOrDefault(c.ID)))
            .ToList();

        var edges = new List<CompanyWorldRelationData>();
        var seen = new HashSet<(string, string)>();
        foreach (var company in _catalog)
        {
            foreach (var (otherId, kind) in _companies.GetRelations(company.ID))
            {
                var key = string.CompareOrdinal(company.ID, otherId) < 0 ? (company.ID, otherId) : (otherId, company.ID);
                if (seen.Add(key))
                    edges.Add(new CompanyWorldRelationData { CompanyA = key.Item1, CompanyB = key.Item2, Kind = kind });
            }
        }

        _map.SetData(self, nodes, edges, _selected);
    }

    private CompanyDiplomacyMapControl.Node MapNode(CompanyPrototype company, CompanyRelationKind kind)
    {
        var node = new CompanyDiplomacyMapControl.Node
        {
            Id = company.ID,
            Name = company.Name,
            Color = company.Color,
            Icon = Icon(company),
            Members = _companies.GetMemberCount(company.ID) ?? 0,
            Kind = kind,
        };

        node.Lines.Add((Status(company).Text, null));
        if (_companies.GetMemberCount(company.ID) is { } members)
            node.Lines.Add((Loc.GetString("company-ui-map-card-members", ("count", members)), null));
        var wars = _companies.GetRelations(company.ID).Where(r => r.Kind == CompanyRelationKind.War).Select(r => Name(r.OtherId)).ToList();
        var allies = _companies.GetRelations(company.ID).Where(r => r.Kind == CompanyRelationKind.Alliance).Select(r => Name(r.OtherId)).ToList();
        node.Lines.Add((wars.Count == 0
            ? Loc.GetString("company-ui-map-card-no-wars")
            : Loc.GetString("company-ui-map-card-wars", ("list", string.Join(", ", wars.Take(3)))), wars.Count > 0 ? WarColor : null));
        node.Lines.Add((allies.Count == 0
            ? Loc.GetString("company-ui-map-card-no-allies")
            : Loc.GetString("company-ui-map-card-allies", ("list", string.Join(", ", allies.Take(3)))), allies.Count > 0 ? AllyColor : null));
        node.Lines.Add((Loc.GetString("company-ui-map-card-click"), null));
        return node;
    }

    private string Name(string id)
    {
        return _proto.TryIndex<CompanyPrototype>(id, out var proto) ? proto.Name : id;
    }

    // ---- small pieces ----

    private Texture? Icon(CompanyPrototype company)
    {
        if (company.Icon is not { } iconId || !_proto.TryIndex(iconId, out var icon))
            return null;

        // The catalog can arrive while the client is between sessions, when entity systems are down.
        return _entities.EntitySysManager.TryGetEntitySystem<SpriteSystem>(out var sprites)
            ? sprites.Frame0(icon.Icon)
            : null;
    }

    private Control Emblem(CompanyPrototype company, int size)
    {
        var frame = new PanelContainer
        {
            SetSize = new Vector2(size, size),
            VerticalAlignment = VAlignment.Center,
            PanelOverride = _styles.MakePanelBox(company.Color.WithAlpha(0.18f), company.Color, 2, new Thickness(3)),
        };
        if (Icon(company) is { } texture)
        {
            frame.AddChild(new TextureRect
            {
                Texture = texture,
                Stretch = TextureRect.StretchMode.KeepAspectCentered,
                HorizontalExpand = true,
                VerticalExpand = true,
            });
        }

        return frame;
    }

    private Control Chip(string text, Color color)
    {
        var panel = new PanelContainer
        {
            PanelOverride = _styles.MakePanelBox(color.WithAlpha(0.12f), color.WithAlpha(0.7f), 1, new Thickness(6, 1, 6, 1)),
        };
        panel.AddChild(new Label { Text = text, FontColorOverride = color });
        return panel;
    }

    private Control Stripe(Color stripe, Control body, Control? trailing = null)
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
            PanelOverride = _styles.MakePanelBox(_styles.Theme.EntryBackground, _styles.Theme.EntryBorder, 1, new Thickness(4, 4, 6, 4)),
        };
        panel.AddChild(row);
        return panel;
    }

    private static string Display(string text)
    {
        return Loc.TryGetString(text, out var localized) ? localized : text;
    }
}
