using System.Numerics;
using Content.Server._WG.CombatConsole;
using Content.Shared._Mono.FireControl;
using Content.Shared.Shuttles.BUIStates;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;

namespace Content.Server._Mono.FireControl;

public sealed partial class FireControlSystem
{
    private TimeSpan? _wgDockSnapshotTime;
    private Dictionary<NetEntity, List<DockingPortState>> _wgDockSnapshot = new();

    /// <summary>Shares docking discovery across gunnery snapshots produced in the same server tick.</summary>
    private Dictionary<NetEntity, List<DockingPortState>> WgGetDocks()
    {
        if (_wgDockSnapshotTime != _timing.CurTime)
        {
            _wgDockSnapshotTime = _timing.CurTime;
            _wgDockSnapshot = _shuttleConsoleSystem.GetAllDocks();
        }
        return _wgDockSnapshot;
    }

    /// <summary>Finds a clear lane, preferring the direction away from the ship's center.</summary>
    public bool WgFlareTarget(EntityUid weapon, out NetCoordinates target)
    {
        var xform = Transform(weapon);
        var origin = _xform.GetWorldPosition(xform);
        var center = xform.GridUid is { } grid && TryComp<MapGridComponent>(grid, out var hull)
            ? _xform.ToMapCoordinates(new EntityCoordinates(grid, hull.LocalAABB.Center)).Position
            : origin;
        var outward = origin - center;
        var bearing = outward.LengthSquared() > 0.01f ? outward.ToAngle() : _xform.GetWorldRotation(xform);
        for (var i = 0; i < 16; i++)
        {
            var step = (i + 1) / 2 * (i % 2 == 0 ? -1 : 1);
            var point = origin + (bearing + Angle.FromDegrees(step * 22.5)).ToVec() * 30;
            if (!HasLineOfSight(weapon, origin, point, xform.MapID))
                continue;
            target = GetNetCoordinates(_xform.ToCoordinates(new MapCoordinates(point, xform.MapID)));
            return true;
        }
        target = default;
        return false;
    }

    /// <summary>Refreshes the original radar and weapon state after a console setting changes.</summary>
    public void WgRefreshConsole(EntityUid uid, bool periodic = false)
    {
        if (TerminatingOrDeleted(uid))
            return;
        var settings = EnsureComp<WGCombatConsoleComponent>(uid);
        if (periodic && settings.NextTelemetry > _timing.CurTime)
            return;
        if (periodic && settings.NextRadarTelemetry > _timing.CurTime &&
            TryComp<FireControlConsoleComponent>(uid, out var console) &&
            _ui.TryGetUiState<FireControlConsoleBoundInterfaceState>(uid, FireControlConsoleUiKey.Key, out var previous))
        {
            settings.NextTelemetry = _timing.CurTime + TimeSpan.FromSeconds(0.25);
            var combat = EntityManager.System<WGCombatConsoleSystem>();
            var state = new FireControlConsoleBoundInterfaceState(combat.TryGetServer(uid, console, out _, out _),
                previous.FireControllables, previous.NavState) { Combat = combat.GetState(uid, console) };
            WgPublishState(uid, state);
            return;
        }
        UpdateUi(uid);
    }

    /// <summary>Keeps unchanged snapshots stable so native windows and cockpit viewers avoid redundant updates.</summary>
    private void WgPublishState(EntityUid uid, FireControlConsoleBoundInterfaceState state)
    {
        if (_ui.TryGetUiState<FireControlConsoleBoundInterfaceState>(uid, FireControlConsoleUiKey.Key, out var previous) &&
            WGCombatSnapshotEquality.Same(previous, state))
            return;
        _ui.SetUiState(uid, FireControlConsoleUiKey.Key, state);
    }

    private void WgUpdateCombatState(EntityUid uid, FireControlConsoleComponent console,
        FireControlConsoleBoundInterfaceState state)
    {
        // Component shutdown unregisters the console and refreshes its UI; nothing may be added to it then.
        if (TerminatingOrDeleted(uid))
            return;

        var settings = EnsureComp<WGCombatConsoleComponent>(uid);
        settings.NextTelemetry = _timing.CurTime + TimeSpan.FromSeconds(0.25);
        settings.NextRadarTelemetry = _timing.CurTime + TimeSpan.FromSeconds(1);
        state.NavState.NetworkPortNames = new Dictionary<string, string>(state.NavState.NetworkPortNames);
        var system = EntityManager.System<WGCombatConsoleSystem>();
        state.Connected &= system.TryGetServer(uid, console, out _, out _);
        state.Combat = system.GetState(uid, console);
    }
}
