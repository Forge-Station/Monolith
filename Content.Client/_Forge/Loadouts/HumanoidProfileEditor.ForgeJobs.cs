using System.Linq;
using Content.Client._Forge.Loadouts;
using Content.Shared.Clothing;
using Content.Shared.Preferences;
using Content.Shared.Preferences.Loadouts;
using Content.Shared.Roles;
using Content.Shared._WF.CCVar;
using Robust.Client.UserInterface.Controls;

namespace Content.Client.Lobby.UI;

/// <summary>
/// Forge: the Jobs tab holds <see cref="ForgeLoadoutPanel"/> instead of the job list, so the profession, its
/// priority and its loadout are picked in one screen. The panel keeps no state; this side applies every change
/// to the profile and answers with a refresh.
/// </summary>
public sealed partial class HumanoidProfileEditor
{
    /// <summary>Index of the Jobs tab in <c>TabContainer</c>.</summary>
    private const int ForgeJobsTab = 2;

    private ForgeLoadoutPanel? _forgeJobs;
    private bool _forgeTabHooked;

    /// <summary>
    /// Replaces the job list with the panel. Returns true when the tab is taken over, false to leave the old list
    /// in place (no room to put the panel).
    /// </summary>
    private bool ForgeBuildJobEntry()
    {
        if (_forgeJobs != null)
        {
            _forgeJobs.Orphan();
            _forgeJobs.Cleanup();
            _forgeJobs = null;
        }

        if (JobList.Parent is not ScrollContainer scroll || scroll.Parent is not BoxContainer host)
            return false;

        scroll.Visible = false;

        var collection = IoCManager.Instance;
        if (collection == null || _playerManager.LocalSession == null || Profile == null)
            return true;

        if (!_forgeTabHooked)
        {
            _forgeTabHooked = true;
            TabContainer.OnTabChanged += OnForgeTabChanged;
            _cfgManager.OnValueChanged(WolfgateCVars.UiStyle, OnForgeSkinChanged);
        }

        var session = _playerManager.LocalSession;
        var working = new Dictionary<string, RoleLoadout>();

        RoleLoadout? LoadoutFor(string jobId)
        {
            var roleId = LoadoutSystem.GetJobPrototype(jobId);
            if (!_prototypeManager.TryIndex<RoleLoadoutPrototype>(roleId, out var proto))
                return null;

            if (working.TryGetValue(jobId, out var held))
                return held;

            // Clone so the saved loadout isn't modified until the editor applies the change.
            RoleLoadout? existing = null;
            Profile?.Loadouts.TryGetValue(roleId, out existing);
            var loadout = existing?.Clone();
            if (loadout == null)
            {
                loadout = new RoleLoadout(proto.ID);
                loadout.SetDefault(Profile, session, _prototypeManager);
            }

            working[jobId] = loadout;
            return loadout;
        }

        var start = Profile.JobPriorities
            .Where(p => p.Value == JobPriority.High)
            .Select(p => _prototypeManager.TryIndex<JobPrototype>(p.Key, out var job) ? job : null)
            .FirstOrDefault(job => job != null);

        var panel = new ForgeLoadoutPanel(
            Profile,
            start,
            session,
            collection,
            LoadoutFor,
            job => _requirements.IsAllowed(job, SavedProfile(), out var reason) ? null : reason);
        _forgeJobs = panel;

        void Applied(string jobId)
        {
            if (Profile == null)
                return;

            panel.Refresh(Profile, panel.CurrentJob?.ID is { } open ? LoadoutFor(open) : null);
        }

        // WOLFGATE(Roles): the custom title is written into the panel's working loadout, so a later pick can't write the old one back.
        panel.OnCustomJobTitleRequested += job =>
        {
            var roleId = LoadoutSystem.GetJobPrototype(job.ID);
            if (!_prototypeManager.TryIndex<Content.Shared._WF.Roles.CustomJobTitlePrototype>(roleId, out var rules) ||
                LoadoutFor(job.ID) is not { } loadout)
            {
                return;
            }

            CloseCustomJobTitle();
            _customJobTitleWindow = new Content.Client._WF.Roles.CustomJobTitleWindow(job.LocalizedName, loadout.CustomJobTitle, rules);
            _customJobTitleWindow.OnTitleChanged += title =>
            {
                if (Profile == null || loadout.CustomJobTitle == title)
                    return;

                loadout.CustomJobTitle = title;
                Profile = Profile.WithLoadout(loadout);
                SetDirty();
                Applied(job.ID);
            };
            _customJobTitleWindow.OnClose += () => _customJobTitleWindow = null;
            _customJobTitleWindow.OpenCentered();
        };

        panel.OnSaveRequested += () => Save?.Invoke();

        panel.OnNameChanged += (jobId, name) =>
        {
            if (LoadoutFor(jobId) is not { } loadout || Profile == null)
                return;

            loadout.EntityName = name;
            Profile = Profile.WithLoadout(loadout);
            SetDirty();
        };

        panel.OnLoadoutPressed += (jobId, group, item) =>
        {
            if (LoadoutFor(jobId) is not { } loadout || Profile == null)
                return;

            loadout.AddLoadout(group, item, _prototypeManager);
            Profile = Profile.WithLoadout(loadout);
            Applied(jobId);
        };

        panel.OnLoadoutUnpressed += (jobId, group, item) =>
        {
            if (LoadoutFor(jobId) is not { } loadout || Profile == null)
                return;

            loadout.RemoveLoadout(group, item, _prototypeManager);
            Profile = Profile.WithLoadout(loadout);
            Applied(jobId);
        };

        panel.OnPriorityChanged += (jobId, priority) =>
        {
            if (Profile == null)
                return;

            Profile = Profile.WithJobPriority(jobId, priority);

            // Only one high priority at a time: any other drops to medium.
            if (priority == JobPriority.High)
            {
                foreach (var (other, value) in Profile.JobPriorities.ToList())
                {
                    if (other != jobId && value == JobPriority.High)
                        Profile = Profile.WithJobPriority(other, JobPriority.Medium);
                }
            }

            SetDirty();
            Applied(jobId);
        };

        host.AddChild(panel);
        return true;
    }

    /// <summary>The panel takes its colours when it is built, so a skin switch builds it anew.</summary>
    private void OnForgeSkinChanged(string skin)
    {
        // Deferred: the stylesheet is rebuilt by another subscriber of the same setting.
        UserInterfaceManager.DeferAction(() =>
        {
            if (!Disposed && _forgeJobs != null)
                ForgeBuildJobEntry();
        });
    }

    private bool _forgeFocused;

    /// <summary>On the Jobs tab only the panel and the tab bar are left; the slot list, name card and preview step aside.</summary>
    private void OnForgeTabChanged(int tab)
    {
        if (_forgeJobs == null)
            return;

        var focus = tab == ForgeJobsTab;
        if (focus == _forgeFocused)
            return;

        _forgeFocused = focus;

        // Character slots: the other children of the row that holds this editor.
        if (Parent?.Parent is BoxContainer row)
        {
            foreach (var child in row.Children)
            {
                if (child != Parent && child != this)
                    child.Visible = !focus;
            }
        }

        // Preview column and the name card.
        if (SpriteView.Parent?.Parent?.Parent is PanelContainer preview) // sprite, frame, column, panel
            preview.Visible = !focus;

        if (NameEdit.Parent?.Parent?.Parent is PanelContainer nameCard)
            nameCard.Visible = !focus;

        if (!focus)
        {
            CloseCustomJobTitle();

            // Priorities and loadouts changed while the preview was away.
            ReloadPreview();
        }
    }
}
