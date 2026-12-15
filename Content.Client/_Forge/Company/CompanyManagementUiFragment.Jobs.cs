using System.Linq;
using Content.Shared._Forge.Company;
using Content.Shared.Hands.EntitySystems;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;
using static Robust.Client.UserInterface.Controls.BoxContainer;

namespace Content.Client._Forge.Company;

public sealed partial class CompanyManagementUiFragment
{
    private enum JobFilter : byte
    {
        All,
        Others,
        Ours,
    }

    private static readonly Color ItemRewardColor = Color.FromHex("#6fa8dc");

    private JobFilter _jobFilter = JobFilter.All;
    private bool _jobSortByReward;
    private bool _jobPostOpen;
    private Label? _jobHandLabel;
    private Label? _jobAmountHint;
    private EntityUid? _jobHandItem;
    private string? _jobAmountSeen;
    private readonly List<(Label Label, DateTime Deadline)> _jobTimers = new();
    private DateTime _nextJobTimerTick;

    private bool CanPostJobs(CompanyManagementUiState state)
    {
        return state.IsOwner || (state.Permissions & CompanyPermission.PostContracts) != 0;
    }

    private void RebuildJobs()
    {
        _jobsTab.RemoveAllChildren();
        _jobHandLabel = null;
        _jobAmountHint = null;
        _jobTimers.Clear();
        if (_state is not { HasCompany: true } state)
            return;

        var taken = state.Jobs.Find(job => job.TakenByUs);
        if (taken != null)
            _jobsTab.AddChild(BuildTakenJob(taken));

        var board = state.Jobs.Where(job => !job.TakenByUs).ToList();
        var others = board.Count(job => !job.Ours);
        var ours = board.Count(job => job.Ours);

        // Toolbar: what to show, how to order it, and the new-job form behind a button.
        var bar = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 4, Margin = new Thickness(0, 2, 0, 4) };
        AddJobFilter(bar, JobFilter.All, Loc.GetString("company-ui-jobs-all", ("count", board.Count)));
        AddJobFilter(bar, JobFilter.Others, Loc.GetString("company-ui-jobs-others", ("count", others)));
        AddJobFilter(bar, JobFilter.Ours, Loc.GetString("company-ui-jobs-ours", ("count", ours)));
        bar.AddChild(new Control { HorizontalExpand = true });
        bar.AddChild(new Label
        {
            Text = Loc.GetString("company-ui-jobs-our-record", ("record", Reliability(state.JobsDone, state.JobsFailed))),
            FontColorOverride = ReliabilityColor(state.JobsDone, state.JobsFailed),
            VerticalAlignment = VAlignment.Center,
            Margin = new Thickness(0, 0, 8, 0),
            ToolTip = Loc.GetString("company-ui-jobs-record-tip"),
        });
        bar.AddChild(ModeButton(Loc.GetString("company-ui-jobs-sort-reward"), _jobSortByReward, () =>
        {
            _jobSortByReward = true;
            PreserveView(RebuildJobs);
        }));
        bar.AddChild(ModeButton(Loc.GetString("company-ui-jobs-sort-board"), !_jobSortByReward, () =>
        {
            _jobSortByReward = false;
            PreserveView(RebuildJobs);
        }));
        if (CanPostJobs(state))
        {
            var post = _styles.MakeButton(Loc.GetString(_jobPostOpen ? "company-ui-jobs-post-hide" : "company-ui-jobs-post-show"));
            post.OnPressed += _ =>
            {
                _jobPostOpen = !_jobPostOpen;
                PreserveView(RebuildJobs);
            };
            bar.AddChild(post);
        }

        _jobsTab.AddChild(bar);

        if (_jobPostOpen && CanPostJobs(state))
            _jobsTab.AddChild(BuildJobPost(state));

        IEnumerable<CompanyJobData> shown = _jobFilter switch
        {
            JobFilter.Others => board.Where(job => !job.Ours),
            JobFilter.Ours => board.Where(job => job.Ours),
            _ => board,
        };
        if (_jobSortByReward)
        {
            shown = shown
                .OrderBy(job => job.RewardKind == CompanyJobReward.Credits ? 0 : 1)
                .ThenByDescending(job => job.RewardAmount);
        }

        var list = shown.ToList();
        if (list.Count == 0)
        {
            _jobsTab.AddChild(_styles.MakeText(Loc.GetString(board.Count == 0 ? "company-job-none" : "company-ui-jobs-filter-empty"), _styles.Theme.SubText));
            _jobsTab.AddChild(_styles.MakeText(Loc.GetString("company-job-intro"), _styles.Theme.SubText));
            return;
        }

        var columns = new CompanyColumnsContainer { Columns = 2, HorizontalExpand = true };
        foreach (var job in list)
            columns.AddChild(BuildOpenJob(job, state, taken != null));
        _jobsTab.AddChild(columns);
    }

    private void AddJobFilter(BoxContainer bar, JobFilter filter, string text)
    {
        bar.AddChild(ModeButton(text, _jobFilter == filter, () =>
        {
            _jobFilter = filter;
            PreserveView(RebuildJobs);
        }));
    }

    /// <summary>Posted → taken → reported → approved, with the current step lit.</summary>
    private Control JobStages(CompanyJobData job)
    {
        var current = job.Approved ? 3 : job.Reported ? 2 : job.TakenByUs || job.TakenByOther ? 1 : 0;
        var row = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 6 };
        for (var i = 0; i < 4; i++)
        {
            if (i > 0)
            {
                row.AddChild(new Label
                {
                    Text = "—",
                    FontColorOverride = i <= current ? OnlineColor : _styles.Theme.SubText.WithAlpha(0.5f),
                });
            }

            row.AddChild(new Label
            {
                Text = Loc.GetString($"company-ui-job-stage-{i}"),
                FontColorOverride = i < current
                    ? OnlineColor
                    : i == current
                        ? _styles.Theme.Heading
                        : _styles.Theme.SubText.WithAlpha(0.6f),
            });
        }

        return row;
    }

    /// <summary>Poster's emblem and name on the left, the reward large on the right.</summary>
    private Control JobHead(CompanyJobData job)
    {
        var head = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 8 };
        var poster = _state?.InviteableCompanies.Find(c => c.Id == job.PosterId);
        if (poster != null)
            head.AddChild(CompanyEmblem(poster.IconId, poster.Color, 30));
        else if (job.Ours && _state != null)
            head.AddChild(CompanyEmblem(_state.CompanyIconId, _state.CompanyColor, 30));

        var name = _styles.MakeHeading(Display(job.PosterName));
        name.HorizontalExpand = true;
        name.ClipText = true;
        name.VerticalAlignment = VAlignment.Center;
        head.AddChild(name);
        head.AddChild(new Label
        {
            Text = JobRewardShort(job),
            StyleClasses = { "LabelHeading" },
            FontColorOverride = job.RewardKind == CompanyJobReward.Items ? ItemRewardColor : GoldColor,
            VerticalAlignment = VAlignment.Center,
            ToolTip = JobRewardText(job),
        });
        return head;
    }

    private Control BuildTakenJob(CompanyJobData job)
    {
        var body = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 4 };
        body.AddChild(new Label { Text = Loc.GetString("company-job-taken-title"), FontColorOverride = GoldColor });
        body.AddChild(JobHead(job));
        body.AddChild(_styles.MakeText(job.Description));
        body.AddChild(JobStages(job));
        if (!job.Reported && !job.Approved)
            body.AddChild(JobTimer(job));
        body.AddChild(_styles.MakeText(Loc.GetString(job.Approved
            ? "company-job-status-approved"
            : job.Reported
                ? "company-job-status-reported"
                : "company-job-status-taken"), _styles.Theme.SubText));

        var buttons = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 4 };
        if (!job.Reported && !job.Approved)
        {
            var report = _styles.MakeButton(Loc.GetString("company-job-report"));
            report.HorizontalExpand = true;
            report.OnPressed += _ => Send(new CompanyManagementUiMessageEvent { Action = CompanyManagementUiAction.ReportJobDone });
            buttons.AddChild(report);
        }

        if (!job.Approved)
        {
            var abandon = ConfirmButton("job-abandon", Loc.GetString("company-job-abandon"),
                () => Send(new CompanyManagementUiMessageEvent { Action = CompanyManagementUiAction.AbandonJob }));
            buttons.AddChild(abandon);
        }

        if (buttons.ChildCount > 0)
            body.AddChild(buttons);

        var card = StripeRow(job.Approved ? OnlineColor : GoldColor, body);
        card.Margin = new Thickness(0, 0, 0, 6);
        return card;
    }

    private Control BuildJobPost(CompanyManagementUiState state)
    {
        var root = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 4 };
        root.AddChild(_styles.MakeHeading(Loc.GetString("company-job-post")));
        var description = Draft("job-desc", Loc.GetString("company-job-desc-hint"));
        root.AddChild(description);

        // Two ways to pay, side by side.
        var ways = new CompanyColumnsContainer { Columns = 2, HorizontalExpand = true };

        var credits = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 3 };
        credits.AddChild(new Label { Text = Loc.GetString("company-ui-jobs-pay-credits"), FontColorOverride = GoldColor });
        var amount = Draft("job-amount", Loc.GetString("company-job-amount-hint"));
        credits.AddChild(amount);
        credits.AddChild(AmountChips("job-amount", ("10K", 10_000), ("100K", 100_000), ("1M", 1_000_000)));
        _jobAmountHint = new Label { FontColorOverride = _styles.Theme.SubText };
        _jobAmountSeen = null;
        credits.AddChild(_jobAmountHint);
        var postCredits = _styles.MakeButton(Loc.GetString("company-job-post-credits"));
        postCredits.OnPressed += _ =>
        {
            if (!TryParseAmount(amount.Text, out var value))
                return;
            Send(new CompanyManagementUiMessageEvent
            {
                Action = CompanyManagementUiAction.PostCreditJob,
                Text = description.Text,
                Amount = value,
            });
            ClearDraft("job-desc");
            ClearDraft("job-amount");
        };
        credits.AddChild(postCredits);
        ways.AddChild(_styles.MakeEntry(credits));

        var items = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 3 };
        items.AddChild(new Label { Text = Loc.GetString("company-ui-jobs-pay-item"), FontColorOverride = ItemRewardColor });
        _jobHandLabel = new Label { FontColorOverride = _styles.Theme.Text };
        _jobHandItem = null;
        items.AddChild(_jobHandLabel);
        items.AddChild(_styles.MakeText(Loc.GetString("company-ui-jobs-item-note"), _styles.Theme.SubText));
        var postItems = _styles.MakeButton(Loc.GetString("company-job-post-items"));
        postItems.OnPressed += _ =>
        {
            Send(new CompanyManagementUiMessageEvent
            {
                Action = CompanyManagementUiAction.PostItemJob,
                Text = description.Text,
            });
            ClearDraft("job-desc");
        };
        items.AddChild(postItems);
        ways.AddChild(_styles.MakeEntry(items));

        root.AddChild(ways);
        root.AddChild(_styles.MakeText(Loc.GetString("company-job-post-note"), _styles.Theme.SubText));
        UpdateJobFormHints(force: true);
        return _styles.MakeCard(root);
    }

    /// <summary>Keeps the form honest without a server round-trip: what is in hand, and whether the treasury covers the sum.</summary>
    private void UpdateJobFormHints(bool force = false)
    {
        if (_jobHandLabel is { Disposed: false } hand)
        {
            var entities = IoCManager.Resolve<IEntityManager>();
            EntityUid? item = _players.LocalEntity is { } player
                ? entities.System<SharedHandsSystem>().GetActiveItem(player)
                : null;
            if (force || item != _jobHandItem)
            {
                _jobHandItem = item;
                hand.Text = item is { } held && entities.TryGetComponent(held, out MetaDataComponent? meta)
                    ? Loc.GetString("company-ui-jobs-in-hand", ("item", meta.EntityName))
                    : Loc.GetString("company-ui-jobs-hand-empty");
                hand.FontColorOverride = item != null ? _styles.Theme.Text : _styles.Theme.SubText;
            }
        }

        if (_jobAmountHint is not { Disposed: false } hint || _state == null)
            return;

        var text = _drafts.GetValueOrDefault("job-amount") ?? string.Empty;
        if (!force && text == _jobAmountSeen)
            return;

        _jobAmountSeen = text;
        if (!TryParseAmount(text, out var value))
        {
            hint.Text = Loc.GetString("company-ui-jobs-amount-free", ("amount", Money(_state.SpendableBalance)));
            hint.FontColorOverride = _styles.Theme.SubText;
        }
        else if (value > _state.SpendableBalance)
        {
            hint.Text = Loc.GetString("company-spend-short", ("amount", Money(value - _state.SpendableBalance)));
            hint.FontColorOverride = CompanyDiplomacyMapControl.WarColor;
        }
        else
        {
            hint.Text = Loc.GetString("company-ui-jobs-amount-split", ("pay", Money(value * 7L / 10)), ("treasury", Money(value - value * 7L / 10)));
            hint.FontColorOverride = OnlineColor;
        }
    }

    private Control BuildOpenJob(CompanyJobData job, CompanyManagementUiState state, bool busy)
    {
        if (job.Ours && job.TakenByOther && job.Reported && !job.Approved)
            return BuildJobReview(job, CanPostJobs(state));

        var root = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 4 };
        root.AddChild(JobHead(job));
        root.AddChild(_styles.MakeText(job.Description));

        if (job.Ours)
        {
            root.AddChild(JobStages(job));
            if (job.TakenByOther)
            {
                root.AddChild(_styles.MakeText(Loc.GetString("company-job-taken-by", ("taker", Display(job.TakerName)))));
                root.AddChild(new Label
                {
                    Text = Loc.GetString("company-ui-jobs-taker-record", ("record", Reliability(job.TakerDone, job.TakerFailed))),
                    FontColorOverride = ReliabilityColor(job.TakerDone, job.TakerFailed),
                    ToolTip = Loc.GetString("company-ui-jobs-record-tip"),
                });
                if (!job.Reported && !job.Approved)
                    root.AddChild(JobTimer(job));
                root.AddChild(_styles.MakeText(Loc.GetString(job.Approved
                    ? "company-job-poster-approved"
                    : "company-job-poster-working"), _styles.Theme.SubText));
            }
            else
            {
                var id = job.Id;
                root.AddChild(ConfirmButton($"job-cancel-{id}", Loc.GetString("company-job-cancel"), () => Send(new CompanyManagementUiMessageEvent
                {
                    Action = CompanyManagementUiAction.CancelJob,
                    Text = id,
                })));
            }
        }
        else
        {
            var accept = _styles.MakeButton(Loc.GetString("company-job-accept"));
            accept.Disabled = busy;
            if (busy)
                accept.ToolTip = Loc.GetString("company-job-busy");
            var id = job.Id;
            accept.OnPressed += _ => Send(new CompanyManagementUiMessageEvent
            {
                Action = CompanyManagementUiAction.AcceptJob,
                Text = id,
            });
            root.AddChild(accept);
        }

        var stripe = job.RewardKind == CompanyJobReward.Items ? ItemRewardColor : GoldColor;
        var card = StripeRow(stripe, root);
        if (job.Ours)
            card.ToolTip = Loc.GetString("company-ui-jobs-ours-tip");
        return card;
    }

    /// <summary>Time left on a taken job, ticking down while the tab is open.</summary>
    private Control JobTimer(CompanyJobData job)
    {
        var label = new Label { ToolTip = Loc.GetString("company-ui-jobs-deadline-tip") };
        if (job.DeadlineUnix <= 0)
            return label;

        var deadline = DateTimeOffset.FromUnixTimeSeconds(job.DeadlineUnix).UtcDateTime;
        _jobTimers.Add((label, deadline));
        SetTimerText(label, deadline);
        return label;
    }

    private void SetTimerText(Label label, DateTime deadline)
    {
        var left = deadline - DateTime.UtcNow;
        if (left < TimeSpan.Zero)
            left = TimeSpan.Zero;

        label.Text = Loc.GetString("company-ui-jobs-deadline", ("time", $"{(int) left.TotalMinutes:00}:{left.Seconds:00}"));
        label.FontColorOverride = left.TotalMinutes < 10 ? CompanyDiplomacyMapControl.WarColor : left.TotalMinutes < 20 ? GoldColor : _styles.Theme.SubText;
    }

    private void UpdateJobTimers()
    {
        if (_jobTimers.Count == 0 || DateTime.UtcNow < _nextJobTimerTick)
            return;

        _nextJobTimerTick = DateTime.UtcNow + TimeSpan.FromSeconds(1);
        foreach (var (label, deadline) in _jobTimers)
        {
            if (!label.Disposed)
                SetTimerText(label, deadline);
        }
    }

    /// <summary>"92% · 12 done, 1 failed", or a note that there is no history yet.</summary>
    private static string Reliability(int done, int failed)
    {
        var total = done + failed;
        return total == 0
            ? Loc.GetString("company-ui-jobs-record-none")
            : Loc.GetString("company-ui-jobs-record", ("percent", done * 100 / total), ("done", done), ("failed", failed));
    }

    private Color ReliabilityColor(int done, int failed)
    {
        var total = done + failed;
        if (total == 0)
            return _styles.Theme.SubText;

        var percent = done * 100 / total;
        return percent >= 80 ? OnlineColor : percent >= 50 ? GoldColor : CompanyDiplomacyMapControl.WarColor;
    }

    private string JobRewardShort(CompanyJobData job)
    {
        if (job.RewardKind != CompanyJobReward.Items)
            return Loc.GetString("company-ui-jobs-reward-credits", ("amount", Money(job.RewardAmount)));

        var name = _proto.TryIndex<EntityPrototype>(job.RewardProto, out var proto)
            ? Display(proto.Name)
            : job.RewardProto;
        return job.RewardAmount > 1 ? $"{name} × {job.RewardAmount}" : name;
    }

    private string JobRewardText(CompanyJobData job)
    {
        if (job.RewardKind == CompanyJobReward.Items)
        {
            var name = _proto.TryIndex<EntityPrototype>(job.RewardProto, out var proto)
                ? Display(proto.Name)
                : job.RewardProto;
            return Loc.GetString("company-job-reward-items", ("count", job.RewardAmount), ("item", name));
        }

        return Loc.GetString("company-job-reward-credits", ("amount", Money(job.RewardAmount)));
    }
}
