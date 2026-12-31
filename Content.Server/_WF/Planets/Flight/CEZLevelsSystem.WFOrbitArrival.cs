// Ported from Wolfgate: https://github.com/VanguardControl/Wolfgate/pull/914 (without loose-rider adoption and the wall-region cache)
using System.Numerics;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Content.Server._WF.Planets.Bounds;
using Robust.Shared.Maths;

namespace Content.Server._CE.ZLevels.Core;

/// <summary>
/// A set climbing into a planet's orbit layer arrives clear of the grids parked there. A climb keeps its x and y, and
/// <c>TryExitTransit</c> crushes whatever the arriving hull overlaps with an explosion, which blew apart a ship that
/// lifted off under one parked in orbit and killed its crew (Fervidus, 30 Nov).
/// </summary>
public sealed partial class CEZLevelsSystem
{
    /// <summary>World units an arriving set keeps from any other grid in orbit.</summary>
    public const float WFOrbitArrivalMargin = 8f;

    private const int WFOrbitArrivalRings = 16;
    private const int WFOrbitArrivalSamples = 16;

    [Dependency] private WFPlanetBoundsSystem _wfArrivalBounds = default!;

    private List<Entity<MapGridComponent>> _wfArrivalFound = new();

    /// <summary>
    /// Moves every grid of an exiting convoy so the layer arriving in orbit overlaps no grid there, searching outward in
    /// rings of the set's own size, starting toward the planet's centre. An offset is taken only if every layer stays
    /// inside its destination's circle, so the edge turn-back can't push it back into what it avoided. The first offset
    /// that clears every layer wins; failing that, the first that clears orbit. Leaves the convoy where it is when orbit
    /// is clear or nothing is found.
    /// </summary>
    private void WfClearOrbitArrival(List<(EntityUid ConvoyMap, EntityUid Destination, int Depth)> plans)
    {
        var layers = new List<(HashSet<EntityUid> Grids, Box2 Bounds, EntityUid Destination, bool Orbit)>(plans.Count);
        Box2? orbitBounds = null;
        var orbitMap = EntityUid.Invalid;

        foreach (var (convoyMap, destination, _) in plans)
        {
            var grids = CollectGridsOnMap(convoyMap);
            if (WfArrivalBounds(grids) is not { } bounds)
                continue;

            var orbit = WfIsOrbitLayer(destination);
            layers.Add((grids, bounds, destination, orbit));
            if (orbit)
            {
                orbitBounds = bounds;
                orbitMap = destination;
            }
        }

        if (orbitBounds is not { } blocked || WfConvoyArrivesClear(layers, Vector2.Zero, orbitOnly: true))
            return;

        // Inward first: an outward step near the edge is the one most likely to be refused.
        var start = Angle.Zero;
        if (_wfArrivalBounds.TryGetBounds(orbitMap, out var centre, out _) && (centre - blocked.Center).LengthSquared() > 0.01f)
            start = (centre - blocked.Center).ToWorldAngle();

        var step = MathF.Max(MathF.Max(blocked.Width, blocked.Height), 1f);
        Vector2? fallback = null;
        var hitInPlace = new HashSet<EntityUid>();
        WfLowerLayerHits(layers, Vector2.Zero, hitInPlace);
        var hitThere = new HashSet<EntityUid>();
        for (var ring = 1; ring <= WFOrbitArrivalRings; ring++)
        {
            for (var sample = 0; sample < WFOrbitArrivalSamples; sample++)
            {
                var offset = (start + new Angle(Math.Tau * sample / WFOrbitArrivalSamples)).ToWorldVec() * step * ring;
                if (!WfConvoyInsideBounds(layers, offset))
                    continue;

                if (WfConvoyArrivesClear(layers, offset, orbitOnly: false))
                {
                    WfShiftConvoy(layers, offset);
                    return;
                }

                // The fallback spares orbit only if it crushes nothing on the lower layers that staying put would have spared.
                if (fallback == null && WfConvoyArrivesClear(layers, offset, orbitOnly: true))
                {
                    hitThere.Clear();
                    WfLowerLayerHits(layers, offset, hitThere);
                    if (hitThere.IsSubsetOf(hitInPlace))
                        fallback = offset;
                }
            }
        }

        if (fallback is { } orbitClear)
            WfShiftConvoy(layers, orbitClear);
    }

    /// <summary>Moves every grid of the convoy by the offset.</summary>
    private void WfShiftConvoy(List<(HashSet<EntityUid> Grids, Box2 Bounds, EntityUid Destination, bool Orbit)> layers, Vector2 offset)
    {
        foreach (var (grids, _, _, _) in layers)
        {
            foreach (var grid in grids)
            {
                _transform.SetWorldPosition(grid, _transform.GetWorldPosition(grid) + offset);
            }
        }
    }

    /// <summary>Whether every grid of the convoy, moved by the offset, lies inside its destination's circle with margin.</summary>
    private bool WfConvoyInsideBounds(List<(HashSet<EntityUid> Grids, Box2 Bounds, EntityUid Destination, bool Orbit)> layers, Vector2 offset)
    {
        foreach (var (grids, _, destination, _) in layers)
        {
            if (!_wfArrivalBounds.TryGetBounds(destination, out var centre, out var radius))
                continue;

            foreach (var grid in grids)
            {
                var reach = _wfArrivalBounds.HullReach(grid) + WFPlanetBoundsSystem.HullMargin;
                if (Vector2.Distance(_wfArrivalBounds.HullCentre(grid) + offset, centre) + reach > radius)
                    return false;
            }
        }

        return true;
    }

    /// <summary>Whether every layer of the convoy, moved by the offset, overlaps no grid at its destination.</summary>
    private bool WfConvoyArrivesClear(
        List<(HashSet<EntityUid> Grids, Box2 Bounds, EntityUid Destination, bool Orbit)> layers,
        Vector2 offset,
        bool orbitOnly)
    {
        foreach (var (grids, bounds, destination, orbit) in layers)
        {
            if (orbitOnly && !orbit)
                continue;

            if (!WfArrivalClear(destination, bounds.Translated(offset), grids))
                return false;
        }

        return true;
    }

    /// <summary>
    /// Adds every grid that one of the lower layers' hulls, moved by the offset, would actually overlap at its destination.
    /// Each hull's own footprint is used, with no margin, so a grid merely near the convoy in place doesn't count as hit.
    /// </summary>
    private void WfLowerLayerHits(
        List<(HashSet<EntityUid> Grids, Box2 Bounds, EntityUid Destination, bool Orbit)> layers,
        Vector2 offset,
        HashSet<EntityUid> hits)
    {
        foreach (var (grids, _, destination, orbit) in layers)
        {
            if (orbit || !TryComp<MapComponent>(destination, out var map))
                continue;

            foreach (var grid in grids)
            {
                if (!_mapGridQuery.TryComp(grid, out var gridComp))
                    continue;

                var footprint = _transform.GetWorldMatrix(grid).TransformBox(gridComp.LocalAABB).Translated(offset);
                _wfArrivalFound.Clear();
                _map.FindGridsIntersecting(map.MapId, footprint, ref _wfArrivalFound);
                foreach (var other in _wfArrivalFound)
                {
                    if (other.Owner != destination && !grids.Contains(other.Owner))
                        hits.Add(other.Owner);
                }
            }
        }
    }

    /// <summary>The set's world bounds grown by the arrival margin, or null for a set with no grid.</summary>
    private Box2? WfArrivalBounds(HashSet<EntityUid> grids)
    {
        Box2? bounds = null;
        foreach (var grid in grids)
        {
            if (!_mapGridQuery.TryComp(grid, out var gridComp))
                continue;

            var box = _transform.GetWorldMatrix(grid).TransformBox(gridComp.LocalAABB);
            bounds = bounds is { } union ? union.Union(box) : box;
        }

        return bounds?.Enlarged(WFOrbitArrivalMargin);
    }

    /// <summary>Whether no grid on the map, other than the arriving set and a layer's own ground, lies in the box.</summary>
    private bool WfArrivalClear(EntityUid destination, Box2 box, HashSet<EntityUid> arriving)
    {
        if (!TryComp<MapComponent>(destination, out var map))
            return true;

        _wfArrivalFound.Clear();
        _map.FindGridsIntersecting(map.MapId, box, ref _wfArrivalFound);
        foreach (var other in _wfArrivalFound)
        {
            if (other.Owner != destination && !arriving.Contains(other.Owner))
                return false;
        }

        return true;
    }
}
