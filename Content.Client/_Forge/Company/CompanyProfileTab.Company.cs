using System.Linq;
using System.Numerics;
using Content.Shared._Forge.Company;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using static Robust.Client.UserInterface.Controls.BoxContainer;

namespace Content.Client._Forge.Company;

/// <summary>
/// "My company": the selected character's company as its leaders see it on the PDA — the roster with roles,
/// the roles with their rights, recruiting and invites. Every button is checked again on the server.
/// </summary>
public sealed partial class CompanyProfileTab
{
    private enum View : byte
    {
        Catalog,
        Map,
        Company,
    }

    private static readonly CompanyPermission[] EditablePermissions =
    {
        CompanyPermission.EditBulletin,
        CompanyPermission.Invite,
        CompanyPermission.Kick,
        CompanyPermission.ManageRoles,
        CompanyPermission.AssignAccess,
        CompanyPermission.BankDeposit,
        CompanyPermission.BankWithdraw,
        CompanyPermission.DeclareWar,
        CompanyPermission.DeclareAlliance,
        CompanyPermission.ViewLogs,
        CompanyPermission.ConfigureDoors,
        CompanyPermission.Warehouse,
        CompanyPermission.OrderSupplies,
        CompanyPermission.OrderShips,
        CompanyPermission.FundProjects,
        CompanyPermission.PostContracts,
        CompanyPermission.Vault,
    };

    private static readonly Color OnlineColor = Color.FromHex("#5fbf6a");

    private readonly BoxContainer _companyView = new() { Orientation = LayoutOrientation.Vertical, VerticalExpand = true, Visible = false };
    private readonly ScrollContainer _companyScroll = new() { HScrollEnabled = false, VerticalExpand = true };
    // Equal columns: a BoxContainer would measure the rights text at full line length and squeeze the roles out.
    private readonly CompanyColumnsContainer _companyBody = new() { Columns = 2, Gap = 8, HorizontalExpand = true };

    /// <summary>The role being edited: null for none, <see cref="Guid.Empty"/> for a new one.</summary>
    private Guid? _roleEdit;
    private string _roleName = string.Empty;
    private CompanyAccessTier _roleTier = CompanyAccessTier.Low;
    private CompanyPermission _rolePerms = CompanyPermission.MemberDefault;
    /// <summary>Destructive buttons ask twice: the key of the one pressed once.</summary>
    private string? _confirm;

    private void RebuildCompanyView(MsgCompanyLobbyState lobby)
    {
        _companyBody.RemoveAllChildren();

        var left = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 4, HorizontalExpand = true, Margin = new Thickness(4) };
        var right = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 4, HorizontalExpand = true, Margin = new Thickness(4) };
        _companyBody.AddChild(_styles.MakeListPanel(left));
        _companyBody.AddChild(_styles.MakeListPanel(right));

        AddSelf(left, lobby);
        AddRecruiting(left, lobby);
        AddRoster(left, lobby);
        AddRoles(right, lobby);
    }

    private bool Can(MsgCompanyLobbyState lobby, CompanyPermission permission)
    {
        return lobby.IsOwner || (lobby.Permissions & permission) != 0;
    }

    // ---- who am I here ----

    private void AddSelf(BoxContainer into, MsgCompanyLobbyState lobby)
    {
        var body = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 2 };
        body.AddChild(new Label
        {
            Text = Loc.GetString("company-ui-lobby-self", ("character", lobby.CharacterName)),
            FontColorOverride = _styles.Theme.Heading,
        });

        var role = lobby.IsOwner ? Loc.GetString("company-ui-lobby-leader") : RoleLabel(lobby.RoleName);
        body.AddChild(_styles.MakeText(Loc.GetString("company-ui-lobby-self-role",
            ("role", role),
            ("tier", TierLabel(lobby.Tier)),
            ("count", lobby.MemberCount),
            ("max", lobby.MaxMembers)), _styles.Theme.SubText));

        var rights = EditablePermissions.Where(p => Can(lobby, p)).Select(PermLabel).ToList();
        body.AddChild(_styles.MakeText(rights.Count == 0
            ? Loc.GetString("company-ui-lobby-self-no-rights")
            : Loc.GetString("company-ui-lobby-self-rights", ("list", string.Join(", ", rights))), _styles.Theme.SubText));
        into.AddChild(Stripe(GoldColor, body));
    }

    // ---- recruiting and invites ----

    private void AddRecruiting(BoxContainer into, MsgCompanyLobbyState lobby)
    {
        if (!lobby.CanInvite && !lobby.IsOwner)
            return;

        into.AddChild(_styles.MakeSection(Loc.GetString("company-ui-lobby-recruiting")));
        if (lobby.IsOwner)
        {
            var open = _companies.IsRecruitingOpen(lobby.CompanyId);
            var row = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 6 };
            row.AddChild(new Label
            {
                Text = Loc.GetString(open ? "company-ui-lobby-recruiting-open" : "company-ui-lobby-recruiting-closed"),
                FontColorOverride = open ? AllyColor : _styles.Theme.SubText,
                HorizontalExpand = true,
                VerticalAlignment = VAlignment.Center,
            });
            var recruit = _styles.MakeButton(Loc.GetString(open ? "company-ui-lobby-recruit-close" : "company-ui-lobby-recruit-open"));
            recruit.ToolTip = Loc.GetString("company-ui-lobby-recruit-tip");
            recruit.OnPressed += _ => _companies.SendLobby(CompanyLobbyAction.SetRecruiting, flag: !open);
            row.AddChild(recruit);
            into.AddChild(row);
        }

        if (!lobby.CanInvite)
            return;

        var invite = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 4 };
        var name = _styles.MakeLineEdit(Loc.GetString("company-ui-lobby-invite-hint"), _inviteDraft);
        name.HorizontalExpand = true;
        name.OnTextChanged += args => _inviteDraft = args.Text;
        invite.AddChild(name);
        var send = _styles.MakeButton(Loc.GetString("company-ui-lobby-invite-send"));
        send.OnPressed += _ =>
        {
            if (string.IsNullOrWhiteSpace(_inviteDraft))
                return;
            _companies.SendLobby(CompanyLobbyAction.Invite, _inviteDraft.Trim());
            _inviteDraft = string.Empty;
        };
        invite.AddChild(send);
        into.AddChild(invite);

        foreach (var sent in lobby.Invites.Where(i => !i.Incoming))
        {
            var id = sent.Id;
            var cancel = _styles.MakeButton(Loc.GetString("company-ui-lobby-invite-cancel"));
            cancel.OnPressed += _ => _companies.SendLobby(CompanyLobbyAction.CancelInvite, inviteId: id);
            into.AddChild(Stripe(_styles.Theme.SubText, new Label { Text = Loc.GetString("company-ui-lobby-outgoing", ("name", sent.OtherName)) }, cancel));
        }
    }

    // ---- roster ----

    private void AddRoster(BoxContainer into, MsgCompanyLobbyState lobby)
    {
        into.AddChild(_styles.MakeSection(Loc.GetString("company-ui-lobby-roster", ("count", lobby.Members.Count))));
        var canAssign = lobby.Roles.Count > 0 && (Can(lobby, CompanyPermission.AssignAccess) || Can(lobby, CompanyPermission.ManageRoles));
        var canKick = Can(lobby, CompanyPermission.Kick);

        foreach (var member in lobby.Members)
            into.AddChild(MemberRow(lobby, member, canAssign, canKick));
    }

    private Control MemberRow(MsgCompanyLobbyState lobby, CompanyLobbyMember member, bool canAssign, bool canKick)
    {
        var row = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 8 };
        row.AddChild(new PanelContainer
        {
            SetSize = new Vector2(8, 8),
            VerticalAlignment = VAlignment.Center,
            ToolTip = Loc.GetString(member.Online ? "company-ui-lobby-online" : "company-ui-lobby-offline"),
            PanelOverride = _styles.MakePanelBox(member.Online ? OnlineColor : _styles.Theme.Divider, member.Online ? OnlineColor : _styles.Theme.Divider, 0, new Thickness(0)),
        });

        var text = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 0, HorizontalExpand = true };
        text.AddChild(new Label
        {
            Text = string.IsNullOrWhiteSpace(member.CharacterName) ? member.UserName : member.CharacterName,
            ClipText = true,
            FontColorOverride = member.Owner ? GoldColor : _styles.Theme.Text,
        });
        text.AddChild(new Label
        {
            Text = Loc.GetString("company-ui-lobby-member-sub",
                ("player", member.UserName),
                ("role", member.Owner ? Loc.GetString("company-ui-lobby-leader") : RoleLabel(member.RoleName))),
            ClipText = true,
            FontColorOverride = _styles.Theme.SubText,
        });
        row.AddChild(text);

        var self = _localPlayer.LocalSession?.UserId.UserId == member.UserId && member.CharacterName == lobby.CharacterName;
        if (!member.Owner && canAssign)
        {
            // Only the roles this character could hand out; the server checks the same.
            var choices = lobby.Roles.Where(r => lobby.IsOwner || ((r.Permissions & ~lobby.Permissions) == 0 && r.Tier <= lobby.Tier)).ToList();
            if (choices.Count > 0)
            {
                var pick = new OptionButton { MinWidth = 150 };
                _styles.StyleOption(pick);
                for (var i = 0; i < choices.Count; i++)
                {
                    pick.AddItem(RoleLabel(choices[i].Name), i);
                    if (choices[i].Id == member.RoleId)
                        pick.SelectId(i);
                }

                var user = member.UserId;
                var slot = member.Slot;
                pick.OnItemSelected += args =>
                {
                    pick.SelectId(args.Id);
                    if (args.Id < 0 || args.Id >= choices.Count || choices[args.Id].Id == member.RoleId)
                        return;
                    _companies.SendLobby(new MsgCompanyLobbyRequest
                    {
                        Action = CompanyLobbyAction.AssignRole,
                        TargetId = user,
                        TargetSlot = slot,
                        RoleId = choices[args.Id].Id,
                    });
                };
                pick.VerticalAlignment = VAlignment.Center;
                row.AddChild(pick);
            }
        }

        if (!member.Owner && canKick && !self)
        {
            var user = member.UserId;
            var slot = member.Slot;
            row.AddChild(Confirm($"kick-{user}-{slot}", Loc.GetString("company-ui-lobby-kick"), () =>
                _companies.SendLobby(new MsgCompanyLobbyRequest
                {
                    Action = CompanyLobbyAction.Kick,
                    TargetId = user,
                    TargetSlot = slot,
                })));
        }

        var panel = new PanelContainer
        {
            HorizontalExpand = true,
            PanelOverride = _styles.MakePanelBox(_styles.Theme.EntryBackground, member.Owner ? GoldColor.WithAlpha(0.6f) : _styles.Theme.EntryBorder, 1, new Thickness(6, 4, 6, 4)),
        };
        if (!member.Online)
            panel.Modulate = Color.White.WithAlpha(0.8f);
        panel.AddChild(row);
        return panel;
    }

    // ---- roles and their rights ----

    private void AddRoles(BoxContainer into, MsgCompanyLobbyState lobby)
    {
        var canManage = Can(lobby, CompanyPermission.ManageRoles);
        var header = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 4 };
        var title = _styles.MakeSection(Loc.GetString("company-ui-lobby-roles", ("count", lobby.Roles.Count)));
        title.HorizontalExpand = true;
        header.AddChild(title);
        if (canManage && _roleEdit == null && lobby.Roles.Count < CompanyOrgLimits.MaxRolesPerCompany)
        {
            var create = _styles.MakeButton(Loc.GetString("company-ui-lobby-role-new"));
            create.VerticalAlignment = VAlignment.Center;
            create.OnPressed += _ =>
            {
                _roleEdit = Guid.Empty;
                _roleName = string.Empty;
                _roleTier = CompanyAccessTier.Low;
                _rolePerms = CompanyPermission.MemberDefault;
                Rebuild();
            };
            header.AddChild(create);
        }

        into.AddChild(header);
        if (!canManage)
            into.AddChild(_styles.MakeText(Loc.GetString("company-ui-lobby-roles-readonly"), _styles.Theme.SubText));

        if (_roleEdit == Guid.Empty && canManage)
            into.AddChild(RoleEditor(lobby, null));

        foreach (var role in lobby.Roles)
        {
            if (_roleEdit == role.Id && canManage)
            {
                into.AddChild(RoleEditor(lobby, role));
                continue;
            }

            into.AddChild(RoleCard(lobby, role, canManage));
        }
    }

    private Control RoleCard(MsgCompanyLobbyState lobby, CompanyLobbyRole role, bool canManage)
    {
        var body = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 3 };
        var top = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 6 };
        top.AddChild(new Label { Text = RoleLabel(role.Name), FontColorOverride = _styles.Theme.Heading, VerticalAlignment = VAlignment.Center });
        top.AddChild(Chip(TierLabel(role.Tier), _styles.Theme.SubText));
        if (role.IsDefault)
            top.AddChild(Chip(Loc.GetString("company-ui-lobby-role-default"), AllyColor));
        top.AddChild(new Label
        {
            Text = Loc.GetString("company-ui-lobby-role-holders", ("count", role.Holders)),
            FontColorOverride = _styles.Theme.SubText,
            HorizontalExpand = true,
            VerticalAlignment = VAlignment.Center,
        });

        if (canManage)
        {
            var id = role.Id;
            var edit = _styles.MakeButton(Loc.GetString("company-ui-lobby-role-edit"));
            edit.OnPressed += _ =>
            {
                _roleEdit = id;
                _roleName = RoleLabel(role.Name);
                _roleTier = role.Tier < CompanyAccessTier.Low ? CompanyAccessTier.Low : role.Tier;
                _rolePerms = role.Permissions;
                Rebuild();
            };
            top.AddChild(edit);

            if (!role.IsDefault && !CompanyRolePresets.IsPreset(role.Name) && !CompanyRanks.TryGetRank(_proto, id, out _))
            {
                top.AddChild(Confirm($"role-{id}", Loc.GetString("company-ui-lobby-role-delete"), () =>
                    _companies.SendLobby(new MsgCompanyLobbyRequest { Action = CompanyLobbyAction.DeleteRole, RoleId = id })));
            }
        }

        body.AddChild(top);

        // Rights as a grid of small chips: lit when the role has it.
        var grid = new GridContainer { Columns = 3, HorizontalExpand = true, HSeparationOverride = 4, VSeparationOverride = 3 };
        foreach (var perm in EditablePermissions)
        {
            var has = (role.Permissions & perm) != 0;
            var chip = Chip(PermLabel(perm), has ? AllyColor : _styles.Theme.SubText.WithAlpha(0.45f));
            chip.ToolTip = Loc.GetString($"company-ui-perm-desc-{perm.ToString().ToLowerInvariant()}");
            if (!has)
                chip.Modulate = Color.White.WithAlpha(0.6f);
            grid.AddChild(chip);
        }

        body.AddChild(grid);
        return Stripe(role.IsDefault ? AllyColor : _styles.Theme.Heading, body);
    }

    private Control RoleEditor(MsgCompanyLobbyState lobby, CompanyLobbyRole? role)
    {
        var grantable = lobby.IsOwner ? CompanyPermission.All : lobby.Permissions;
        var maxTier = lobby.IsOwner ? CompanyAccessTier.High : lobby.Tier;
        var body = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 4 };
        body.AddChild(new Label
        {
            Text = Loc.GetString(role == null ? "company-ui-lobby-role-creating" : "company-ui-lobby-role-editing"),
            FontColorOverride = GoldColor,
        });

        var name = _styles.MakeLineEdit(Loc.GetString("company-ui-lobby-role-name"), _roleName);
        name.HorizontalExpand = true;
        name.OnTextChanged += args => _roleName = args.Text;
        body.AddChild(name);

        var tiers = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 4 };
        tiers.AddChild(new Label { Text = Loc.GetString("company-ui-lobby-role-tier"), FontColorOverride = _styles.Theme.SubText, VerticalAlignment = VAlignment.Center });
        foreach (var tier in new[] { CompanyAccessTier.Low, CompanyAccessTier.Medium, CompanyAccessTier.High })
        {
            var choice = tier;
            var button = _styles.MakeButton(TierLabel(tier));
            button.HorizontalExpand = true;
            button.Disabled = tier > maxTier;
            if (tier == _roleTier)
            {
                button.StyleBoxOverride = _styles.MakePanelBox(_styles.Theme.CardBackground, GoldColor, 1, new Thickness(8, 3, 8, 3));
                button.Label.FontColorOverride = GoldColor;
            }

            button.OnPressed += _ =>
            {
                _roleTier = choice;
                Rebuild();
            };
            tiers.AddChild(button);
        }

        body.AddChild(tiers);

        var grid = new GridContainer { Columns = 2, HorizontalExpand = true };
        foreach (var perm in EditablePermissions)
        {
            var flag = perm;
            var box = new CheckBox
            {
                Text = PermLabel(perm),
                Pressed = (_rolePerms & perm) != 0,
                Disabled = (grantable & perm) == 0,
                ToolTip = Loc.GetString($"company-ui-perm-desc-{perm.ToString().ToLowerInvariant()}"),
            };
            _styles.StyleCheckBox(box);
            box.OnToggled += args =>
            {
                if (args.Pressed)
                    _rolePerms |= flag;
                else
                    _rolePerms &= ~flag;
            };
            grid.AddChild(box);
        }

        body.AddChild(grid);
        if (!lobby.IsOwner)
            body.AddChild(_styles.MakeText(Loc.GetString("company-ui-lobby-role-grant-note"), _styles.Theme.SubText));

        var buttons = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 4, HorizontalAlignment = HAlignment.Right };
        var save = _styles.MakeButton(Loc.GetString("company-ui-lobby-save"));
        save.OnPressed += _ =>
        {
            var text = _roleName.Trim();
            if (text.Length == 0)
                return;

            // A preset keeps its locale id when the shown name was left as is.
            if (role != null && CompanyRolePresets.IsPreset(role.Name) && text == RoleLabel(role.Name))
                text = role.Name;

            _companies.SendLobby(new MsgCompanyLobbyRequest
            {
                Action = role == null ? CompanyLobbyAction.CreateRole : CompanyLobbyAction.UpdateRole,
                RoleId = role?.Id ?? Guid.Empty,
                Text = text,
                Permissions = _rolePerms & grantable,
                Tier = _roleTier,
            });
            _roleEdit = null;
            Rebuild();
        };
        buttons.AddChild(save);
        var cancel = _styles.MakeButton(Loc.GetString("company-ui-lobby-cancel"));
        cancel.OnPressed += _ =>
        {
            _roleEdit = null;
            Rebuild();
        };
        buttons.AddChild(cancel);
        body.AddChild(buttons);
        return Stripe(GoldColor, body);
    }

    // ---- helpers ----

    private Button Confirm(string key, string text, Action act)
    {
        var armed = _confirm == key;
        var button = _styles.MakeButton(armed ? Loc.GetString("company-ui-lobby-confirm") : text);
        button.VerticalAlignment = VAlignment.Center;
        if (armed)
            button.Label.FontColorOverride = WarColor;
        button.OnPressed += _ =>
        {
            if (_confirm == key)
            {
                _confirm = null;
                act();
            }
            else
            {
                _confirm = key;
            }

            Rebuild();
        };
        return button;
    }

    private static string RoleLabel(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return Loc.GetString("company-ui-lobby-role-member");

        return Loc.TryGetString(name, out var localized) && !string.IsNullOrWhiteSpace(localized) ? localized : name;
    }

    private static string TierLabel(CompanyAccessTier tier)
    {
        if (tier < CompanyAccessTier.Low)
            tier = CompanyAccessTier.Low;
        return Loc.GetString($"company-pda-access-{tier.ToString().ToLowerInvariant()}");
    }

    private static string PermLabel(CompanyPermission perm)
    {
        return Loc.GetString($"company-pda-perm-{perm.ToString().ToLowerInvariant()}");
    }
}
