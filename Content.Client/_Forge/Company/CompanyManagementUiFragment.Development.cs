using System.Linq;
using Content.Shared._Forge.Company;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using static Robust.Client.UserInterface.Controls.BoxContainer;

namespace Content.Client._Forge.Company;

public sealed partial class CompanyManagementUiFragment
{
    private static readonly (string Kind, string Title)[] DevSections =
    {
        (CompanySpendKind.Research, "company-spend-section-research"),
        (CompanySpendKind.Project, "company-spend-section-projects"),
        (CompanySpendKind.Supply, "company-spend-section-supplies"),
        (CompanySpendKind.Ship, "company-spend-section-ships"),
        (CompanySpendKind.Contract, "company-spend-section-contracts"),
    };

    private string _devSection = CompanySpendKind.Research;
    private readonly CompanyResearchTrackControl _researchTrack = new();

    private void RebuildDevelopment()
    {
        _developmentTab.RemoveAllChildren();
        if (_state is not { HasCompany: true } state)
            return;

        _developmentTab.AddChild(BuildDevSummary(state));

        var present = DevSections.Where(s => state.Spends.Any(e => e.Kind == s.Kind)).ToList();
        if (present.Count == 0)
            return;
        if (present.All(s => s.Kind != _devSection))
            _devSection = present[0].Kind;

        // One section at a time instead of one endless scroll.
        var bar = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 4, Margin = new Thickness(0, 6, 0, 2) };
        foreach (var (kind, title) in present)
        {
            var entries = state.Spends.Where(e => e.Kind == kind).ToList();
            var text = kind is CompanySpendKind.Research or CompanySpendKind.Project
                ? Loc.GetString("company-ui-dev-section-count", ("title", Loc.GetString(title)), ("owned", entries.Count(e => e.Owned)), ("total", entries.Count))
                : Loc.GetString(title);
            if (kind == CompanySpendKind.Contract && !string.IsNullOrEmpty(state.ActiveContractId))
                text += " ●";

            var section = kind;
            bar.AddChild(ModeButton(text, kind == _devSection, () =>
            {
                _devSection = section;
                PreserveView(RebuildDevelopment);
            }));
        }

        _developmentTab.AddChild(bar);

        if (_devSection == CompanySpendKind.Research)
            _developmentTab.AddChild(BuildResearchTrack(state));
        if (_devSection == CompanySpendKind.Contract && !string.IsNullOrEmpty(state.ActiveContractId))
            _developmentTab.AddChild(BuildActiveContract(state));

        // Two equal columns; what is already bought sinks to the bottom.
        var columns = new CompanyColumnsContainer { Columns = 2, HorizontalExpand = true };
        foreach (var entry in state.Spends
                     .Where(e => e.Kind == _devSection)
                     .OrderBy(e => e.Owned)
                     .ThenBy(e => e.Cost))
        {
            columns.AddChild(entry.Kind switch
            {
                CompanySpendKind.Contract => BuildContractCard(entry, state),
                CompanySpendKind.Research => BuildResearchCard(entry, state),
                _ => BuildSpendCard(entry, state),
            });
        }

        _developmentTab.AddChild(columns);
    }

    /// <summary>Money, archive, progress, and the closest things to aim for.</summary>
    private Control BuildDevSummary(CompanyManagementUiState state)
    {
        var root = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 4 };
        var research = state.Spends.Where(e => e.Kind == CompanySpendKind.Research).ToList();
        var projects = state.Spends.Where(e => e.Kind == CompanySpendKind.Project).ToList();

        var tiles = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 6 };
        tiles.AddChild(StatTile(Loc.GetString("company-ui-dev-spendable"), Money(state.SpendableBalance), GoldColor,
            state.AtWar ? WarFreezeText(state) : null));
        tiles.AddChild(StatTile(Loc.GetString("company-ui-dev-archive"), Money(state.ResearchPoints), _styles.Theme.Heading,
            Loc.GetString("company-research-intro")));
        if (research.Count > 0)
            tiles.AddChild(StatTile(Loc.GetString("company-ui-dev-research-open"), $"{research.Count(e => e.Owned)} / {research.Count}", OnlineColor));
        if (projects.Count > 0)
            tiles.AddChild(StatTile(Loc.GetString("company-ui-dev-goals-owned"), $"{projects.Count(e => e.Owned)} / {projects.Count}", OnlineColor));
        root.AddChild(tiles);

        var nextResearch = research.Where(e => !e.Owned).OrderBy(e => e.Cost).FirstOrDefault();
        var nextGoal = projects.Where(e => !e.Owned).OrderBy(e => e.Cost).FirstOrDefault();
        if (nextResearch == null && nextGoal == null && state.FundraiserProject == null)
            return root;

        var goals = new CompanyColumnsContainer { Columns = nextResearch != null && (nextGoal != null || state.FundraiserProject != null) ? 2 : 1, HorizontalExpand = true };
        if (nextResearch != null)
        {
            goals.AddChild(GoalRow(
                Loc.GetString("company-ui-dev-next-research", ("name", Display(nextResearch.Title))),
                state.ResearchPoints,
                nextResearch.Cost,
                CompanySpendKind.Research));
        }

        var fundGoal = state.FundraiserProject != null
            ? projects.Find(e => e.Id == state.FundraiserProject)
            : null;
        if (fundGoal != null)
        {
            goals.AddChild(GoalRow(
                Loc.GetString("company-ui-fund-summary", ("name", Display(fundGoal.Title))),
                state.FundraiserPool,
                fundGoal.Cost,
                CompanySpendKind.Project));
        }
        else if (nextGoal != null)
        {
            goals.AddChild(GoalRow(
                Loc.GetString("company-ui-dev-next-goal", ("name", Display(nextGoal.Title))),
                state.SpendableBalance,
                nextGoal.Cost,
                CompanySpendKind.Project));
        }

        root.AddChild(goals);
        return root;
    }

    private Control GoalRow(string title, long have, long cost, string section)
    {
        var body = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 1 };
        var head = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 6 };
        head.AddChild(new Label { Text = title, HorizontalExpand = true, ClipText = true });
        head.AddChild(new Label
        {
            Text = $"{Money(Math.Min(have, cost))} / {Money(cost)}",
            FontColorOverride = have >= cost ? OnlineColor : GoldColor,
        });
        body.AddChild(head);
        body.AddChild(Progress(have, cost, have >= cost ? OnlineColor : GoldColor));
        body.AddChild(new Label
        {
            Text = have >= cost
                ? Loc.GetString("company-ui-dev-ready")
                : Loc.GetString("company-ui-dev-left", ("amount", Money(cost - have))),
            FontColorOverride = _styles.Theme.SubText,
        });

        var open = _styles.MakeButton(Loc.GetString("company-ui-open"));
        open.OnPressed += _ =>
        {
            _devSection = section;
            PreserveView(RebuildDevelopment);
        };
        return StripeRow(have >= cost ? OnlineColor : GoldColor, body, open);
    }

    private Control BuildResearchTrack(CompanyManagementUiState state)
    {
        _researchTrack.Orphan();
        _researchTrack.SetTheme(
            _styles.Inner.GetBoldFont(11),
            _styles.Inner.GetRegularFont(10),
            _styles.Theme.CardBackground,
            _styles.Theme.Divider,
            _styles.Theme.Text,
            _styles.Theme.SubText);
        _researchTrack.SetData(state.Spends
            .Where(e => e.Kind == CompanySpendKind.Research)
            .Select(e => new CompanyResearchTrackControl.Step
            {
                Name = Display(e.Title),
                Purpose = Loc.GetString(e.Purpose, ("amount", e.Arg1), ("next", e.Arg2), ("refund", e.Arg1)),
                Cost = e.Cost,
                Owned = e.Owned,
            }), state.ResearchPoints);

        var box = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 2 };
        box.AddChild(_researchTrack);
        box.AddChild(_styles.MakeText(Loc.GetString("company-ui-dev-track-hint"), _styles.Theme.SubText));
        return _styles.MakeCard(box);
    }

    /// <summary>Title with the price on the right, then what it gives.</summary>
    private BoxContainer CardHead(string title, string price, Color priceColor, string? priceTooltip = null)
    {
        var root = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 3 };
        var head = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 8 };
        var name = _styles.MakeHeading(title);
        name.HorizontalExpand = true;
        name.ClipText = true;
        head.AddChild(name);
        head.AddChild(new Label
        {
            Text = price,
            StyleClasses = { "LabelHeading" },
            FontColorOverride = priceColor,
            VerticalAlignment = VAlignment.Center,
            ToolTip = priceTooltip,
        });
        root.AddChild(head);
        return root;
    }

    private Control BuildResearchCard(CompanySpendEntry entry, CompanyManagementUiState state)
    {
        var root = CardHead(Display(entry.Title), Money(entry.Cost), entry.Owned ? OnlineColor : GoldColor,
            Loc.GetString("company-research-need", ("cost", Money(entry.Cost))));
        root.AddChild(_styles.MakeText(Loc.GetString(entry.Purpose, ("amount", entry.Arg1), ("next", entry.Arg2), ("refund", entry.Arg1)),
            _styles.Theme.SubText));
        if (entry.Owned)
        {
            root.AddChild(_styles.MakeText(Loc.GetString("company-research-opened"), OnlineColor));
        }
        else
        {
            root.AddChild(Progress(state.ResearchPoints, entry.Cost, GoldColor));
            root.AddChild(_styles.MakeText(Loc.GetString("company-research-left", ("amount", Money(Math.Max(0, entry.Cost - state.ResearchPoints))))));
        }

        return Dimmed(_styles.MakeCard(root), entry.Owned);
    }

    private Control BuildSpendCard(CompanySpendEntry entry, CompanyManagementUiState state)
    {
        var affordable = state.SpendableBalance >= entry.Cost;
        var priceColor = entry.Owned ? OnlineColor : affordable ? GoldColor : CompanyDiplomacyMapControl.WarColor;
        var root = CardHead(Display(entry.Title), Money(entry.Cost), priceColor,
            entry.Discounted ? Loc.GetString("company-spend-discounted") : null);

        var purpose = Loc.GetString(entry.Purpose, ("amount", entry.Arg1), ("next", entry.Arg2), ("refund", entry.Arg1));
        if (entry.Kind == CompanySpendKind.Ship && !string.IsNullOrWhiteSpace(entry.Detail))
            purpose = Display(entry.Detail) + "\n" + purpose;
        root.AddChild(_styles.MakeText(purpose, _styles.Theme.SubText));

        if (entry.Discounted)
            root.AddChild(_styles.MakeText(Loc.GetString("company-ui-dev-discounted"), OnlineColor));

        if (entry.Owned)
        {
            root.AddChild(_styles.MakeText(Loc.GetString("company-spend-owned"), OnlineColor));
            return Dimmed(_styles.MakeCard(root), true);
        }

        if (entry.Kind == CompanySpendKind.Project && state.FundraiserProject == entry.Id)
        {
            AddFundraiser(root, entry, state);
            return _styles.MakeCard(root);
        }

        if (!affordable)
        {
            root.AddChild(Progress(state.SpendableBalance, entry.Cost, GoldColor));
            root.AddChild(_styles.MakeText(Loc.GetString("company-spend-short", ("amount", Money(entry.Cost - state.SpendableBalance)))));
        }

        if (!entry.CanBuy)
        {
            root.AddChild(_styles.MakeText(Loc.GetString("company-spend-no-permission"), _styles.Theme.SubText));
            return _styles.MakeCard(root);
        }

        var action = entry.Kind switch
        {
            CompanySpendKind.Supply => CompanyManagementUiAction.BuySupply,
            CompanySpendKind.Ship => CompanyManagementUiAction.BuyShip,
            _ => CompanyManagementUiAction.BuyProject,
        };
        var button = _styles.MakeButton(Loc.GetString(entry.Kind == CompanySpendKind.Project
            ? "company-spend-buy"
            : "company-spend-order"));
        button.Disabled = !affordable;
        // Where the crate lands is the same for every card: a tooltip, not a paragraph on each.
        if (entry.Kind is CompanySpendKind.Supply or CompanySpendKind.Ship)
            button.ToolTip = Loc.GetString("company-spend-cargo-only");
        var id = entry.Id;
        button.OnPressed += _ => Send(new CompanyManagementUiMessageEvent { Action = action, Text = id });

        if (entry.Kind != CompanySpendKind.Project)
        {
            root.AddChild(button);
            return _styles.MakeCard(root);
        }

        // A goal the treasury cannot cover yet can be raised for by the members.
        var row = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 4 };
        button.HorizontalExpand = true;
        row.AddChild(button);
        var start = _styles.MakeButton(Loc.GetString("company-ui-fund-start"));
        start.HorizontalExpand = true;
        start.Disabled = state.FundraiserProject != null;
        start.ToolTip = Loc.GetString(state.FundraiserProject != null ? "company-ui-fund-start-busy" : "company-ui-fund-start-tip");
        start.OnPressed += _ => Send(new CompanyManagementUiMessageEvent { Action = CompanyManagementUiAction.StartFundraiser, Text = id });
        row.AddChild(start);
        root.AddChild(row);
        return _styles.MakeCard(root);
    }

    /// <summary>The running fundraiser on its goal card: the pool, who gave what, and a way to chip in.</summary>
    private void AddFundraiser(BoxContainer root, CompanySpendEntry entry, CompanyManagementUiState state)
    {
        var left = Math.Max(0, entry.Cost - state.FundraiserPool);
        root.AddChild(new Label { Text = Loc.GetString("company-ui-fund-title"), FontColorOverride = GoldColor });
        root.AddChild(Progress(state.FundraiserPool, entry.Cost, GoldColor));
        root.AddChild(_styles.MakeText(Loc.GetString("company-ui-fund-progress",
            ("pool", Money(state.FundraiserPool)),
            ("cost", Money(entry.Cost)),
            ("left", Money(left)))));

        if (state.FundraiserPledges.Count > 0)
        {
            var list = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 0 };
            foreach (var given in state.FundraiserPledges.Take(5))
            {
                var line = new BoxContainer { Orientation = LayoutOrientation.Horizontal };
                line.AddChild(new Label { Text = given.Name, HorizontalExpand = true, ClipText = true, FontColorOverride = _styles.Theme.SubText });
                line.AddChild(new Label { Text = Money(given.Amount), FontColorOverride = GoldColor });
                list.AddChild(line);
            }

            if (state.FundraiserPledges.Count > 5)
            {
                list.AddChild(new Label
                {
                    Text = Loc.GetString("company-ui-fund-more", ("count", state.FundraiserPledges.Count - 5)),
                    FontColorOverride = _styles.Theme.SubText,
                });
            }

            root.AddChild(list);
        }
        else
        {
            root.AddChild(_styles.MakeText(Loc.GetString("company-ui-fund-empty"), _styles.Theme.SubText));
        }

        var amount = Draft("fund-amount", Loc.GetString("company-ui-fund-amount", ("personal", Money(state.PersonalBalance))));
        root.AddChild(amount);
        root.AddChild(AmountChips("fund-amount",
            ("10K", 10_000),
            ("100K", 100_000),
            ("1M", 1_000_000),
            (Loc.GetString("company-ui-fund-rest"), Math.Min(left, state.PersonalBalance))));
        var pledge = _styles.MakeButton(Loc.GetString("company-ui-fund-pledge"));
        pledge.OnPressed += _ =>
        {
            if (!TryParseAmount(amount.Text, out var value))
                return;
            Send(new CompanyManagementUiMessageEvent { Action = CompanyManagementUiAction.PledgeFundraiser, Amount = value });
            ClearDraft("fund-amount");
        };
        root.AddChild(pledge);

        if (!entry.CanBuy)
            return;

        var row = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 4 };
        var finish = _styles.MakeButton(Loc.GetString("company-ui-fund-finish", ("amount", Money(left))));
        finish.HorizontalExpand = true;
        finish.Disabled = state.SpendableBalance < left;
        finish.ToolTip = Loc.GetString("company-ui-fund-finish-tip");
        finish.OnPressed += _ => Send(new CompanyManagementUiMessageEvent { Action = CompanyManagementUiAction.FinishFundraiser });
        row.AddChild(finish);
        var cancel = ConfirmButton("fund-cancel", Loc.GetString("company-ui-fund-cancel"),
            () => Send(new CompanyManagementUiMessageEvent { Action = CompanyManagementUiAction.CancelFundraiser }));
        cancel.ToolTip = Loc.GetString("company-ui-fund-cancel-tip");
        row.AddChild(cancel);
        root.AddChild(row);
    }

    private static Control Dimmed(Control card, bool dim)
    {
        if (dim)
            card.Modulate = Color.White.WithAlpha(0.6f);
        return card;
    }

    private Control BuildContractCard(CompanySpendEntry entry, CompanyManagementUiState state)
    {
        var root = CardHead(Display(entry.Title), Money(entry.Cost), GoldColor);
        root.AddChild(_styles.MakeText(Loc.GetString(entry.Purpose), _styles.Theme.SubText));
        root.AddChild(_styles.MakeText(Loc.GetString("company-spend-contract-market",
            ("member", Money(entry.Arg1)),
            ("treasury", Money(entry.Cost - entry.Arg1)))));
        root.AddChild(_styles.MakeText(Loc.GetString("company-spend-contract-funded",
            ("escrow", Money(entry.Cost)),
            ("member", Money(entry.Arg2)),
            ("treasury", Money(entry.Cost - entry.Arg2))), _styles.Theme.SubText));

        var busy = !string.IsNullOrEmpty(state.ActiveContractId);
        if (busy)
            root.AddChild(_styles.MakeText(Loc.GetString("company-spend-contract-busy"), _styles.Theme.SubText));

        var buttons = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 4 };
        var market = _styles.MakeButton(Loc.GetString("company-spend-contract-take"));
        market.HorizontalExpand = true;
        market.Disabled = busy;
        var id = entry.Id;
        market.OnPressed += _ => Send(new CompanyManagementUiMessageEvent
        {
            Action = CompanyManagementUiAction.AcceptContract,
            Text = id,
        });
        buttons.AddChild(market);

        if (entry.CanFund)
        {
            var fund = _styles.MakeButton(Loc.GetString("company-spend-contract-fund"));
            fund.HorizontalExpand = true;
            fund.Disabled = busy || state.SpendableBalance < entry.Cost;
            if (state.SpendableBalance < entry.Cost)
                fund.ToolTip = Loc.GetString("company-spend-short", ("amount", Money(entry.Cost - state.SpendableBalance)));
            fund.OnPressed += _ => Send(new CompanyManagementUiMessageEvent
            {
                Action = CompanyManagementUiAction.FundContract,
                Text = id,
            });
            buttons.AddChild(fund);
        }

        root.AddChild(buttons);
        if (!entry.CanFund)
            root.AddChild(_styles.MakeText(Loc.GetString("company-spend-no-fund-permission"), _styles.Theme.SubText));

        return _styles.MakeCard(root);
    }

    private Control BuildActiveContract(CompanyManagementUiState state)
    {
        var body = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 3 };
        body.AddChild(new Label { Text = Loc.GetString("company-spend-contract-active"), FontColorOverride = GoldColor });
        body.AddChild(_styles.MakeHeading(Display(state.ActiveContractTitle)));
        body.AddChild(_styles.MakeText(Loc.GetString("company-spend-contract-bring", ("count", state.ActiveContractCount))));
        body.AddChild(_styles.MakeText(state.ActiveContractFunded
            ? Loc.GetString("company-spend-contract-funded",
                ("escrow", Money(state.ActiveContractMemberPay + state.ActiveContractTreasuryPay)),
                ("member", Money(state.ActiveContractMemberPay)),
                ("treasury", Money(state.ActiveContractTreasuryPay)))
            : Loc.GetString("company-spend-contract-market",
                ("member", Money(state.ActiveContractMemberPay)),
                ("treasury", Money(state.ActiveContractTreasuryPay)))));
        body.AddChild(_styles.MakeText(Loc.GetString("company-job-board-where"), _styles.Theme.SubText));

        var cancel = ConfirmButton("contract-cancel", Loc.GetString("company-spend-contract-cancel"),
            () => Send(new CompanyManagementUiMessageEvent { Action = CompanyManagementUiAction.CancelContract }));
        return StripeRow(GoldColor, body, cancel);
    }
}
