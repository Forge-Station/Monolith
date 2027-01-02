using System.Numerics;
using Content.Shared._WG.CCVar;
using Content.Shared._WG.Planets;
using Content.Shared.NPC;
using Robust.Shared.Configuration;

namespace Content.Server.NPC.Pathfinding;

/// <summary>
/// Builds a planet layer's navmesh only where someone is: round players and awake NPCs, and the way of a path asked
/// for, a slice an update, nearest first. A preloaded world dirties every chunk it has, and upstream built them all in one tick and kept them all.
/// </summary>
// What isn't built stays dirty and is built when someone comes near, or a path is asked for across it (WGPlanetPathWake).
public sealed partial class PathfindingSystem
{

    /// <summary>Seconds before an unbuilt planet chunk with nobody near is looked at again.</summary>
    private static readonly TimeSpan WgIdleRecheck = TimeSpan.FromSeconds(1);

    private readonly List<Vector2> _wgInterest = new();
    private readonly List<(float Distance, Vector2i Origin)> _wgNear = new();
    private readonly List<Vector2i> _wgBuild = new();
    private readonly HashSet<Vector2i> _wgPicked = new();

    /// <summary>
    /// The dirty chunks of a grid to build this update: all of them, except on or over a planet layer, where only those
    /// near someone go, at most <see cref="PlanetCVars.PathfindingChunkBudget"/> of them.
    /// </summary>
    private List<Vector2i> WgChunksToBuild(EntityUid grid, GridPathfindingComponent comp)
    {
        _wgBuild.Clear();

        if (!WgOnPlanet(grid) || !_configManager.GetCVar(PlanetCVars.PathfindingLazy))
        {
            _wgBuild.AddRange(comp.DirtyChunks);
            return _wgBuild;
        }

        WgInterest(grid);
        var range = _configManager.GetCVar(PlanetCVars.PathfindingRange);
        var rangeSq = range * range;
        _wgNear.Clear();
        _wgPicked.Clear();

        if (_wgInterest.Count > 0)
        {
            var half = new Vector2(ChunkSize / 2f);
            foreach (var origin in comp.DirtyChunks)
            {
                var centre = origin * ChunkSize + half;
                var nearest = float.MaxValue;
                foreach (var pos in _wgInterest)
                {
                    nearest = MathF.Min(nearest, Vector2.DistanceSquared(centre, pos));
                }

                if (nearest <= rangeSq)
                {
                    _wgNear.Add((nearest, origin));
                    _wgPicked.Add(origin);
                }
            }
        }

        WgAddWanted(grid, comp);

        if (_wgNear.Count == 0)
        {
            comp.NextUpdate = _timing.CurTime + WgIdleRecheck;
            return _wgBuild;
        }

        _wgNear.Sort(static (a, b) => a.Distance.CompareTo(b.Distance));
        var budget = Math.Max(1, _configManager.GetCVar(PlanetCVars.PathfindingChunkBudget));
        for (var i = 0; i < _wgNear.Count && i < budget; i++)
        {
            _wgBuild.Add(_wgNear[i].Origin);
        }

        return _wgBuild;
    }

    /// <summary>Drops what was built from the dirty set; the rest waits, and is looked at again next update.</summary>
    private void WgClearBuilt(GridPathfindingComponent comp, List<Vector2i> built)
    {
        if (built.Count == comp.DirtyChunks.Count)
        {
            comp.DirtyChunks.Clear();
            return;
        }

        foreach (var origin in built)
        {
            comp.DirtyChunks.Remove(origin);
        }
    }

    /// <summary>Whether a grid is a planet layer's ground or stands on one, such as a city's upper level or a wreck.</summary>
    private bool WgOnPlanet(EntityUid grid)
    {
        return HasComp<WGPlanetLayerComponent>(grid)
            || TryComp(grid, out TransformComponent? xform) && HasComp<WGPlanetLayerComponent>(xform.MapUid);
    }

    /// <summary>Where on a grid's map players and awake NPCs stand, in the grid's own frame.</summary>
    private void WgInterest(EntityUid grid)
    {
        _wgInterest.Clear();
        if (!TryComp(grid, out TransformComponent? gridXform) || gridXform.MapUid is not { } map)
            return;

        var invMatrix = _transform.GetInvWorldMatrix(gridXform);
        foreach (var session in _playerManager.Sessions)
        {
            if (session.AttachedEntity is { } body
                && TryComp(body, out TransformComponent? xform)
                && xform.MapUid == map)
                _wgInterest.Add(Vector2.Transform(_transform.GetWorldPosition(xform), invMatrix));
        }

        var npcs = EntityQueryEnumerator<ActiveNPCComponent, TransformComponent>();
        while (npcs.MoveNext(out _, out _, out var xform))
        {
            if (xform.MapUid == map)
                _wgInterest.Add(Vector2.Transform(_transform.GetWorldPosition(xform), invMatrix));
        }
    }
}
