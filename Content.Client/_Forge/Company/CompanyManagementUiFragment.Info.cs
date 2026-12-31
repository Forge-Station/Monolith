using System.Linq;
using Content.Shared._Forge.Company;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Utility;
using static Robust.Client.UserInterface.Controls.BoxContainer;

namespace Content.Client._Forge.Company;

public sealed partial class CompanyManagementUiFragment
{
    private const string BulletinDraft = "bulletin";
    private const string BankDraft = "bank-amount";
    private const int RecentEvents = 5;

    private void RebuildInfo()
    {
        _infoTab.RemoveAllChildren();
        if (_state is not { } state)
            return;

        if (!state.HasCompany)
        {
            _infoTab.AddChild(_styles.MakeListPanel(_styles.MakeText(Loc.GetString("company-pda-invites-only")), verticalExpand: false));
            AddBlueprint(_infoTab, state);
            return;
        }

        _infoTab.AddChild(BuildStats(state));

        var columns = new BoxContainer
        {
            Orientation = LayoutOrientation.Horizontal,
            HorizontalExpand = true,
            VerticalExpand = true,
            SeparationOverride = 10,
            Margin = new Thickness(0, 8, 0, 0),
        };

        var left = new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            HorizontalExpand = true,
            VerticalExpand = true,
            SeparationOverride = 4,
        };

        var right = new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            SetWidth = 320,
            SeparationOverride = 6,
        };

        left.AddChild(_styles.MakeSection(Loc.GetString("company-ui-attention")));
        left.AddChild(BuildAttention(state));
        left.AddChild(_styles.MakeSection(Loc.GetString("company-pda-bulletin")));
        left.AddChild(BuildBulletin(state));
        AddRecentEvents(left, state);

        right.AddChild(BuildMembership(state));
        AddBank(right, state);
        AddVault(right, state);
        AddOutpost(right, state);
        AddBlueprint(right, state);

        columns.AddChild(left);
        columns.AddChild(right);
        _infoTab.AddChild(columns);
    }

    private Control BuildStats(CompanyManagementUiState state)
    {
        var row = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 6, HorizontalExpand = true };

        var treasuryTip = state.AtWar ? WarFreezeText(state) : null;
        row.AddChild(StatTile(Loc.GetString("company-ui-stat-treasury"), Money(state.BankBalance), GoldColor, treasuryTip));
        if (state.AtWar)
        {
            row.AddChild(StatTile(Loc.GetString("company-ui-stat-spendable"), Money(state.SpendableBalance),
                state.SpendableBalance > 0 ? GoldColor : CompanyDiplomacyMapControl.WarColor, treasuryTip));
        }

        row.AddChild(StatTile(Loc.GetString("company-ui-stat-members"),
            Loc.GetString("company-ui-stat-members-value", ("online", state.OnlineCount), ("total", state.MemberCount)),
            OnlineColor));

        var wars = state.Relations.Count(rel => rel.Kind == CompanyRelationKind.War);
        var allies = state.Relations.Count(rel => rel.Kind == CompanyRelationKind.Alliance);
        row.AddChild(StatTile(Loc.GetString("company-ui-stat-wars"), wars.ToString(),
            wars > 0 ? CompanyDiplomacyMapControl.WarColor : null));
        row.AddChild(StatTile(Loc.GetString("company-ui-stat-allies"), allies.ToString(),
            allies > 0 ? CompanyDiplomacyMapControl.AllianceColor : null));
        row.AddChild(StatTile(Loc.GetString("company-ui-stat-archive"), Money(state.ResearchPoints), null,
            Loc.GetString("company-research-intro")));
        return row;
    }

    /// <summary>
    /// Everything that waits on this company, gathered from the other tabs, each with a jump to where it is handled.
    /// </summary>
    private Control BuildAttention(CompanyManagementUiState state)
    {
        var items = new List<(Color Color, string Text, int Tab)>();
        var green = CompanyDiplomacyMapControl.AllianceColor;
        var red = CompanyDiplomacyMapControl.WarColor;

        foreach (var inv in state.Invitations.Where(inv => inv.Incoming))
            items.Add((OnlineColor, Loc.GetString("company-ui-attn-invite", ("company", Display(inv.CompanyName))), TabOffers));

        foreach (var rel in state.Relations)
        {
            var other = Display(rel.OtherCompanyName);
            if (rel.Kind == CompanyRelationKind.Neutral && rel.TheyOfferAlliance)
                items.Add((green, Loc.GetString("company-ui-attn-alliance", ("other", other)), TabOffers));
            if (rel.Kind == CompanyRelationKind.War && rel.TheyOfferFreePeace)
                items.Add((green, Loc.GetString("company-ui-attn-peace", ("other", other)), TabOffers));
            if (rel.Kind == CompanyRelationKind.War && rel.TheirRansomPercent > 0)
            {
                items.Add((red, Loc.GetString("company-ui-attn-ransom",
                    ("other", other),
                    ("amount", Money(rel.TheirRansomAmount))), TabOffers));
            }
        }

        foreach (var job in state.Jobs)
        {
            if (job.Ours && job.TakenByOther && job.Reported && !job.Approved)
                items.Add((GoldColor, Loc.GetString("company-ui-attn-job-review", ("taker", Display(job.TakerName))), TabOffers));
            if (job.TakenByUs && job.Approved)
                items.Add((GoldColor, Loc.GetString("company-ui-attn-job-reward"), TabJobs));
        }

        if (!string.IsNullOrEmpty(state.ActiveContractId))
        {
            items.Add((GoldColor, Loc.GetString("company-ui-attn-contract",
                ("title", Display(state.ActiveContractTitle)),
                ("count", state.ActiveContractCount)), TabDevelopment));
        }

        var list = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 0 };
        if (items.Count == 0)
        {
            list.AddChild(StripeRow(_styles.Theme.Divider, _styles.MakeText(Loc.GetString("company-ui-attn-none"), _styles.Theme.SubText)));
            return list;
        }

        foreach (var (color, text, tab) in items)
            list.AddChild(StripeRow(color, _styles.MakeText(text), GoButton(tab)));
        return list;
    }

    private void AddRecentEvents(BoxContainer parent, CompanyManagementUiState state)
    {
        if (state.Logs.Count == 0)
            return;

        var header = new BoxContainer { Orientation = LayoutOrientation.Horizontal };
        header.AddChild(_styles.MakeSection(Loc.GetString("company-ui-recent")));
        parent.AddChild(header);

        foreach (var log in state.Logs.Take(RecentEvents))
            parent.AddChild(BuildLogRow(log));

        if (state.Logs.Count > RecentEvents)
        {
            var all = _styles.MakeButton(Loc.GetString("company-ui-recent-all", ("count", state.Logs.Count)));
            all.HorizontalAlignment = HAlignment.Right;
            all.OnPressed += _ => GoToTab(TabLogs);
            parent.AddChild(all);
        }
    }

    private Control BuildMembership(CompanyManagementUiState state)
    {
        var body = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 4 };
        body.AddChild(_styles.MakeText(Loc.GetString(state.RecruitingOpen
            ? "company-pda-recruiting-open"
            : "company-pda-recruiting-closed"), state.RecruitingOpen ? OnlineColor : null));
        if (state.IsOwner)
        {
            var recruiting = _styles.MakeButton(Loc.GetString(state.RecruitingOpen
                ? "company-pda-recruiting-close"
                : "company-pda-recruiting-open-action"));
            var open = !state.RecruitingOpen;
            recruiting.OnPressed += _ => Send(new CompanyManagementUiMessageEvent
            {
                Action = CompanyManagementUiAction.SetRecruitingOpen,
                BoolValue = open,
            });
            body.AddChild(_styles.MakeText(Loc.GetString("company-ui-recruiting-note"), _styles.Theme.SubText));
            body.AddChild(recruiting);
        }
        else
        {
            body.AddChild(ConfirmButton("leave", Loc.GetString("company-pda-leave"), () =>
                Send(new CompanyManagementUiMessageEvent { Action = CompanyManagementUiAction.LeaveCompany })));
        }

        return _styles.MakeCard(body);
    }

    private Control BuildBulletin(CompanyManagementUiState state)
    {
        var canEdit = state.IsOwner || (state.Permissions & CompanyPermission.EditBulletin) != 0;
        var bulletinText = string.IsNullOrWhiteSpace(state.Bulletin)
            ? Loc.GetString("company-pda-bulletin-empty")
            : state.Bulletin;

        if (_editingBulletin && canEdit)
        {
            var edit = new TextEdit
            {
                MinHeight = 110,
                HorizontalExpand = true,
                TextRope = new Rope.Leaf(_drafts.GetValueOrDefault(BulletinDraft) ?? state.Bulletin ?? string.Empty),
            };
            edit.OnTextChanged += _ => _drafts[BulletinDraft] = Rope.Collapse(edit.TextRope);

            var editFrame = new PanelContainer
            {
                HorizontalExpand = true,
                PanelOverride = _styles.MakePanelBox(_styles.Theme.LineEditBackground, _styles.Theme.EntryBorder, 1, new Thickness(4)),
            };
            editFrame.AddChild(edit);

            var body = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 6 };
            body.AddChild(editFrame);

            var row = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 6 };
            var save = _styles.MakeButton(Loc.GetString("company-pda-save"));
            save.OnPressed += _ =>
            {
                Send(new CompanyManagementUiMessageEvent
                {
                    Action = CompanyManagementUiAction.SetBulletin,
                    Text = Rope.Collapse(edit.TextRope),
                });
                _editingBulletin = false;
                _drafts.Remove(BulletinDraft);
                PreserveView(RebuildInfo);
            };
            var cancel = _styles.MakeButton(Loc.GetString("company-pda-cancel"));
            cancel.OnPressed += _ =>
            {
                _editingBulletin = false;
                _drafts.Remove(BulletinDraft);
                PreserveView(RebuildInfo);
            };
            row.AddChild(save);
            row.AddChild(cancel);
            body.AddChild(row);
            return _styles.MakeListPanel(body, verticalExpand: false);
        }

        var bulletinBody = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 6 };
        bulletinBody.AddChild(_styles.MakeText(bulletinText,
            string.IsNullOrWhiteSpace(state.Bulletin) ? _styles.Theme.SubText : null));
        if (canEdit)
        {
            var change = _styles.MakeButton(Loc.GetString("company-pda-edit-bulletin"));
            change.HorizontalAlignment = HAlignment.Right;
            change.OnPressed += _ =>
            {
                _editingBulletin = true;
                PreserveView(RebuildInfo);
            };
            bulletinBody.AddChild(change);
        }

        return _styles.MakeListPanel(bulletinBody, verticalExpand: false);
    }

    private void AddBlueprint(BoxContainer parent, CompanyManagementUiState state)
    {
        if (string.IsNullOrWhiteSpace(state.BlueprintText))
            return;

        var body = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 3 };
        body.AddChild(_styles.MakeText(state.BlueprintText));
        parent.AddChild(_styles.MakeCard(body));
    }

    private void AddVault(BoxContainer parent, CompanyManagementUiState state)
    {
        var canEdit = state.IsOwner || (state.Permissions & CompanyPermission.Vault) != 0;
        var body = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 3 };
        body.AddChild(_styles.MakeText(Loc.GetString(canEdit ? "company-vault-note" : "company-vault-note-read",
            ("slots", state.VaultSlots)), _styles.Theme.SubText));
        if (!canEdit)
        {
            parent.AddChild(_styles.MakeCard(body));
            return;
        }

        var open = _styles.MakeButton(Loc.GetString("company-vault-open",
            ("slots", state.VaultSlots)));
        open.OnPressed += _ => Send(new CompanyManagementUiMessageEvent
        {
            Action = CompanyManagementUiAction.OpenVault,
        });
        body.AddChild(open);
        parent.AddChild(_styles.MakeCard(body));
    }

    private void AddOutpost(BoxContainer parent, CompanyManagementUiState state)
    {
        if (!string.IsNullOrWhiteSpace(state.OutpostName))
        {
            var body = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 3 };
            body.AddChild(_styles.MakeText(Loc.GetString("company-pda-outpost", ("name", state.OutpostName))));
            parent.AddChild(_styles.MakeCard(body));
            return;
        }

        if (!state.CanFoundOutpost)
            return;

        var found = _styles.MakeButton(Loc.GetString("company-pda-found-outpost"));
        found.OnPressed += _ => Send(new CompanyManagementUiMessageEvent
        {
            Action = CompanyManagementUiAction.FoundOutpost,
        });
        parent.AddChild(found);
    }

    private void AddBank(BoxContainer parent, CompanyManagementUiState state)
    {
        var canDeposit = state.IsOwner || (state.Permissions & CompanyPermission.BankDeposit) != 0;
        var canWithdraw = state.IsOwner || (state.Permissions & CompanyPermission.BankWithdraw) != 0;

        var body = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 4 };
        body.AddChild(_styles.MakeHeading(Loc.GetString("company-pda-bank-balance", ("balance", Money(state.BankBalance)))));
        body.AddChild(_styles.MakeText(Loc.GetString("company-pda-personal-balance", ("balance", Money(state.PersonalBalance))), _styles.Theme.SubText));

        if (canDeposit || canWithdraw)
        {
            var amount = Draft(BankDraft, Loc.GetString("company-pda-amount"));
            body.AddChild(amount);
            body.AddChild(AmountChips(BankDraft,
                ("10K", 10_000),
                ("100K", 100_000),
                ("1M", 1_000_000),
                (Loc.GetString("company-ui-amount-all"), state.PersonalBalance)));

            var actions = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 6 };
            if (canDeposit)
            {
                var deposit = _styles.MakeButton(Loc.GetString("company-pda-deposit"));
                deposit.HorizontalExpand = true;
                deposit.OnPressed += _ =>
                {
                    if (!TryParseAmount(amount.Text, out var value))
                        return;
                    Send(new CompanyManagementUiMessageEvent { Action = CompanyManagementUiAction.BankDeposit, Amount = value });
                    ClearDraft(BankDraft);
                };
                actions.AddChild(deposit);
            }

            if (canWithdraw)
            {
                var withdraw = _styles.MakeButton(Loc.GetString("company-pda-withdraw"));
                withdraw.HorizontalExpand = true;
                withdraw.Disabled = state.AtWar;
                if (state.AtWar)
                    withdraw.ToolTip = Loc.GetString("company-ui-withdraw-war");
                withdraw.OnPressed += _ =>
                {
                    if (!TryParseAmount(amount.Text, out var value))
                        return;
                    Send(new CompanyManagementUiMessageEvent { Action = CompanyManagementUiAction.BankWithdraw, Amount = value });
                    ClearDraft(BankDraft);
                };
                actions.AddChild(withdraw);
            }

            body.AddChild(actions);
        }

        parent.AddChild(_styles.MakeCard(body));
    }
}
