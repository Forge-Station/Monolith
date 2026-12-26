using System.Linq;
using Content.Shared._Forge.Company;
using Robust.Client.UserInterface.Controls;
using static Robust.Client.UserInterface.Controls.BoxContainer;

namespace Content.Client._Forge.Company;

public sealed partial class CompanyManagementUiFragment
{
    private const string LogSearchDraft = "log-search";

    private static readonly CompanyLogCategory[] LogFilters =
    {
        CompanyLogCategory.All,
        CompanyLogCategory.Money,
        CompanyLogCategory.People,
        CompanyLogCategory.Diplomacy,
        CompanyLogCategory.Roles,
        CompanyLogCategory.Work,
    };

    private void RebuildLogs()
    {
        _logsTab.RemoveAllChildren();
        if (_state is not { } state)
            return;

        var filters = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 4, Margin = new Thickness(0, 0, 0, 6) };
        foreach (var filter in LogFilters)
        {
            var count = filter == CompanyLogCategory.All
                ? state.Logs.Count
                : state.Logs.Count(log => CompanyLogFormatter.Category(log.LogType) == filter);

            var picked = filter;
            var chip = ModeButton(Loc.GetString("company-ui-log-filter",
                ("name", Loc.GetString($"company-ui-log-cat-{filter.ToString().ToLowerInvariant()}")),
                ("count", count)), filter == _logFilter, () =>
            {
                _logFilter = picked;
                PreserveView(RebuildLogs);
            });
            chip.Disabled = count == 0 && filter != CompanyLogCategory.All;
            filters.AddChild(chip);
        }

        var search = Draft(LogSearchDraft, Loc.GetString("company-ui-log-search"));
        search.MinWidth = 160;
        search.OnTextChanged += _ => _deferredRebuild = RebuildLogs;
        filters.AddChild(search);
        _logsTab.AddChild(filters);

        var query = _drafts.GetValueOrDefault(LogSearchDraft)?.Trim();
        var shown = 0;
        foreach (var log in state.Logs)
        {
            if (_logFilter != CompanyLogCategory.All && CompanyLogFormatter.Category(log.LogType) != _logFilter)
                continue;

            if (!string.IsNullOrEmpty(query))
            {
                var haystack = $"{_logFormatter.Title(log.LogType)} {_logFormatter.Message(log)} {log.ActorName}";
                if (!haystack.Contains(query, StringComparison.CurrentCultureIgnoreCase))
                    continue;
            }

            _logsTab.AddChild(BuildLogRow(log));
            shown++;
        }

        if (shown == 0)
        {
            _logsTab.AddChild(_styles.MakeText(Loc.GetString(state.Logs.Count == 0
                ? "company-pda-logs-none"
                : "company-ui-log-nothing"), _styles.Theme.SubText));
        }
    }
}
