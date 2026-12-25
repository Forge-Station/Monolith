namespace Content.Server.Shuttles.Systems;

public sealed partial class ShuttleConsoleSystem
{
    /// <summary>
    /// A grid refresh rebuilds every console state on the grid, including all docks, and autopilot braking
    /// asks for one almost every tick as it toggles inertia dampening.
    /// </summary>
    private static readonly TimeSpan GridRefreshInterval = TimeSpan.FromSeconds(0.25);

    private readonly Dictionary<EntityUid, TimeSpan> _nextGridRefresh = new();
    private readonly HashSet<EntityUid> _deferredGridRefresh = new();
    private readonly List<EntityUid> _dueGridRefresh = new();

    private bool TryDeferGridRefresh(EntityUid gridUid)
    {
        if (_nextGridRefresh.TryGetValue(gridUid, out var next) && _timing.CurTime < next)
        {
            _deferredGridRefresh.Add(gridUid);
            return true;
        }

        _nextGridRefresh[gridUid] = _timing.CurTime + GridRefreshInterval;
        _deferredGridRefresh.Remove(gridUid);
        return false;
    }

    private void UpdateDeferredGridRefreshes()
    {
        _dueGridRefresh.Clear();

        // Expired entries are dropped, so deleted grids do not pile up.
        foreach (var (gridUid, next) in _nextGridRefresh)
        {
            if (_timing.CurTime >= next)
                _dueGridRefresh.Add(gridUid);
        }

        foreach (var gridUid in _dueGridRefresh)
        {
            _nextGridRefresh.Remove(gridUid);

            if (_deferredGridRefresh.Remove(gridUid) && !TerminatingOrDeleted(gridUid))
                RefreshShuttleConsoles(gridUid);
        }
    }
}
