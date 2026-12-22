using System.Linq;
using Content.Server._WF.SectorControl.Systems;
using Content.Shared._Forge.Leviathans;
using Content.Shared._Forge.Leviathans.Components;
using Content.Shared._WF.SectorControl;
using Content.Shared.GameTicking;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Robust.Shared.Map;
using Robust.Shared.Player;
using Robust.Shared.Timing;

namespace Content.Server._Forge.Leviathans;

/// <summary>
/// Tracks which sector hex each living forge leviathan occupies and syncs those cells to clients for map paint.
/// </summary>
public sealed class LeviathanHabitatSystem : EntitySystem
{
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly MobStateSystem _mobState = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;
    [Dependency] private readonly WFSectorTerritorySystem _territory = default!;

    private static readonly TimeSpan SyncInterval = TimeSpan.FromSeconds(2);

    private TimeSpan _nextSync;
    private readonly HashSet<WFSectorCell> _cells = new();
    private readonly HashSet<WFSectorCell> _lastSent = new();
    private MapId _lastMap = MapId.Nullspace;
    private float _lastCellSize;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<LeviathanSectorHabitatComponent, MobStateChangedEvent>(OnMobState);
        SubscribeLocalEvent<LeviathanSectorHabitatComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<PlayerAttachedEvent>(OnPlayerAttached);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundRestart);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        if (_timing.CurTime < _nextSync)
            return;

        _nextSync = _timing.CurTime + SyncInterval;
        Sync(force: false);
    }

    private void OnMobState(Entity<LeviathanSectorHabitatComponent> ent, ref MobStateChangedEvent args)
    {
        if (args.NewMobState == MobState.Dead || args.NewMobState == MobState.Critical)
            Sync(force: true);
    }

    private void OnShutdown(Entity<LeviathanSectorHabitatComponent> ent, ref ComponentShutdown args)
    {
        Sync(force: true);
    }

    private void OnPlayerAttached(PlayerAttachedEvent args)
    {
        Sync(force: true, filter: Filter.SinglePlayer(args.Player));
    }

    private void OnRoundRestart(RoundRestartCleanupEvent args)
    {
        _cells.Clear();
        _lastSent.Clear();
        _lastMap = MapId.Nullspace;
        _lastCellSize = 0f;
    }

    private void Sync(bool force, Filter? filter = null)
    {
        _cells.Clear();
        var map = _territory.SectorMap;
        var cellSize = _territory.CellSize;
        if (map == MapId.Nullspace)
        {
            if (force || _lastSent.Count > 0)
                RaiseNetwork(map, cellSize, filter);
            return;
        }

        var query = EntityQueryEnumerator<LeviathanSectorHabitatComponent, TransformComponent, MobStateComponent>();
        while (query.MoveNext(out var uid, out _, out var xform, out var mob))
        {
            if (xform.MapID != map || _mobState.IsDead(uid, mob) || _mobState.IsCritical(uid, mob))
                continue;

            _cells.Add(WFSectorHex.CellOf(_transform.GetWorldPosition(xform), cellSize));
        }

        if (!force
            && map == _lastMap
            && Math.Abs(cellSize - _lastCellSize) < 0.01f
            && _cells.SetEquals(_lastSent))
            return;

        RaiseNetwork(map, cellSize, filter);
    }

    private void RaiseNetwork(MapId map, float cellSize, Filter? filter)
    {
        _lastMap = map;
        _lastCellSize = cellSize;
        _lastSent.Clear();
        foreach (var cell in _cells)
            _lastSent.Add(cell);

        var ev = new ForgeLeviathanHabitatEvent
        {
            Map = map,
            CellSize = cellSize,
            Cells = _cells.ToList()
        };

        if (filter != null)
            RaiseNetworkEvent(ev, filter);
        else
            RaiseNetworkEvent(ev);
    }
}
