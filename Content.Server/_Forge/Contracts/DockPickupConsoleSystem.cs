using System.Numerics;
using Content.Server._WG.Contracts;
using Content.Server.Atmos.EntitySystems;
using Content.Server.Shuttles.Components;
using Content.Server.Station.Systems;
using Content.Shared.Access.Systems;
using Content.Shared.Doors.Components;
using Content.Shared.Maps;
using Content.Shared.Physics;
using Content.Shared.SubFloor;
using Content.Shared.Tag;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Prototypes;

namespace Content.Server._Forge.Contracts;

/// <summary>
/// Gives a station whose map has no contract pickup terminal one by its docks, so couriers are not sent for their
/// cargo into the middle of somebody else's outpost. A terminal put on the map by hand always wins.
/// </summary>
public sealed partial class DockPickupConsoleSystem : EntitySystem
{
    [Dependency] private AccessReaderSystem _access = default!;
    [Dependency] private AtmosphereSystem _atmos = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private ServerStationSystem _station = default!;
    [Dependency] private TagSystem _tag = default!;
    [Dependency] private TurfSystem _turf = default!;
    [Dependency] private WGContractSystem _contracts = default!;

    private static readonly ProtoId<TagPrototype> Catwalk = "Catwalk";
    private static readonly EntProtoId Console = "WGContractPickupConsole";

    /// <summary>How many tiles are walked from a dock in search of a place.</summary>
    private const int SearchTiles = 150;

    private const float MinPressure = 50f;

    private const CollisionGroup Blockers =
        CollisionGroup.Impassable | CollisionGroup.MidImpassable | CollisionGroup.LowImpassable;

    private static readonly Vector2i[] Sides = { new(0, -1), new(1, 0), new(0, 1), new(-1, 0) };

    /// <summary>The eight tiles around one, in walking order.</summary>
    private static readonly Vector2i[] Ring =
    {
        new(0, 1), new(1, 1), new(1, 0), new(1, -1), new(0, -1), new(-1, -1), new(-1, 0), new(-1, 1),
    };

    /// <summary>Puts a terminal by the docks of a station that has none. False when it has none and no room was found.</summary>
    public bool EnsureConsole(EntityUid station)
    {
        if (_contracts.HasPickupConsole(station))
            return true;

        if (FindPlace(station) is not { } place)
            return false;

        var console = Spawn(Console, place.Coordinates);
        Transform(console).LocalRotation = place.Rotation;
        Log.Info($"Placed {ToPrettyString(console)} by the docks of {ToPrettyString(station)}");
        return true;
    }

    /// <summary>A clear tile against a wall near a dock anyone can walk to, with the terminal's back to the wall.</summary>
    public (EntityCoordinates Coordinates, Angle Rotation)? FindPlace(EntityUid station)
    {
        if (_station.GetLargestGrid(station) is not { } grid || !TryComp<MapGridComponent>(grid, out var comp)
            || Transform(grid).MapUid is not { } map)
            return null;

        var docks = new List<Vector2i>();
        var query = EntityQueryEnumerator<DockingComponent, TransformComponent>();
        while (query.MoveNext(out _, out _, out var xform))
        {
            if (xform.GridUid == grid && xform.Anchored)
                docks.Add(_map.TileIndicesFor(grid, comp, xform.Coordinates));
        }

        // Some outposts lock everything behind their docks and leave visitors an open pier: better there than nowhere.
        foreach (var indoors in new[] { true, false })
        {
            foreach (var dock in docks)
            {
                if (Search((grid, comp), map, dock, indoors) is { } found)
                    return found;
            }
        }

        return null;
    }

    private (EntityCoordinates, Angle)? Search(Entity<MapGridComponent> grid, EntityUid map, Vector2i dock, bool indoors)
    {
        var seen = new HashSet<Vector2i> { dock };
        var queue = new Queue<Vector2i>();
        queue.Enqueue(dock);
        while (queue.TryDequeue(out var tile) && seen.Count <= SearchTiles)
        {
            if (tile != dock && BackWall(grid, map, tile, indoors) is { } wall)
                return (_map.GridTileToLocal(grid, grid.Comp, tile), (-new Vector2(wall.X, wall.Y)).ToWorldAngle());

            foreach (var side in Sides)
            {
                var next = tile + side;
                if (seen.Add(next) && CanWalk(grid, next))
                    queue.Enqueue(next);
            }
        }

        return null;
    }

    /// <summary>Whether a visitor gets onto a tile: floor without walls, or a door that asks for no access.</summary>
    private bool CanWalk(Entity<MapGridComponent> grid, Vector2i tile)
    {
        if (!_map.TryGetTileRef(grid, grid.Comp, tile, out var tileRef) || tileRef.Tile.IsEmpty)
            return false;

        if (Door(grid, tile) is { } door)
            return !_access.GetMainAccessReader(door, out var reader) || reader.Value.Comp.AccessLists.Count == 0;

        return !_turf.IsTileBlocked(grid, tile, CollisionGroup.Impassable, grid.Comp);
    }

    /// <summary>The side a terminal on this tile turns its back to, or null when it would not fit or would block a passage.</summary>
    private Vector2i? BackWall(Entity<MapGridComponent> grid, EntityUid map, Vector2i tile, bool indoors)
    {
        if (!IsFree(grid, tile)
            || indoors && (_atmos.GetTileMixture(grid.Owner, map, tile) is not { } air || air.Pressure < MinPressure))
            return null;

        // The free tiles around must stay one piece without this one, or the terminal would cut the way.
        var runs = 0;
        var free = 0;
        for (var i = 0; i < Ring.Length; i++)
        {
            var here = tile + Ring[i];
            if (Door(grid, here) != null)
                return null;

            if (!IsClear(grid, here))
                continue;

            free++;
            if (!IsClear(grid, tile + Ring[(i + 1) % Ring.Length]))
                runs++;
        }

        if (free < 5 || runs != 1)
            return null;

        foreach (var side in Sides)
        {
            if (_turf.IsTileBlocked(grid, tile + side, CollisionGroup.Impassable, grid.Comp) && IsClear(grid, tile - side))
                return side;
        }

        return null;
    }

    /// <summary>A tile one can step on.</summary>
    private bool IsClear(Entity<MapGridComponent> grid, Vector2i tile)
    {
        return _map.TryGetTileRef(grid, grid.Comp, tile, out var tileRef) && !tileRef.Tile.IsEmpty
            && !_turf.IsTileBlocked(grid, tile, Blockers, grid.Comp);
    }

    /// <summary>A tile with nothing standing on it; pipes, cables and the catwalk over them do not count.</summary>
    private bool IsFree(Entity<MapGridComponent> grid, Vector2i tile)
    {
        if (!IsClear(grid, tile))
            return false;

        var anchored = _map.GetAnchoredEntitiesEnumerator(grid, grid.Comp, tile);
        while (anchored.MoveNext(out var uid))
        {
            if (!HasComp<SubFloorHideComponent>(uid) && !_tag.HasTag(uid.Value, Catwalk))
                return false;
        }

        return true;
    }

    private EntityUid? Door(Entity<MapGridComponent> grid, Vector2i tile)
    {
        var anchored = _map.GetAnchoredEntitiesEnumerator(grid, grid.Comp, tile);
        while (anchored.MoveNext(out var uid))
        {
            if (HasComp<DoorComponent>(uid) && !HasComp<FirelockComponent>(uid))
                return uid;
        }

        return null;
    }
}
