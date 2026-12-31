using System.Numerics;
using Content.Server.NPC.Components;
using Content.Server.NPC.Pathfinding;
using Content.Server.NPC.Systems;
using Content.Shared._Forge.LivingNpc.Components;
using Content.Shared.NPC;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;

namespace Content.Server._Forge.LivingNpc;

/// <summary>Wraps the shared NPC steering, which knows nothing of minds other than HTN.</summary>
public sealed partial class LivingNpcMovementSystem : EntitySystem
{
    [Dependency] private NPCSteeringSystem _steering = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    /// <summary>From this far on a walk gets the long path search.</summary>
    private const float LongWalk = 15f;

    /// <summary>Enough to search a whole station deck, several ticks' worth of the pathfinder's time.</summary>
    private const int LongWalkNodes = 12000;

    public void MoveTo(EntityUid uid, EntityCoordinates destination, float range = 0.85f)
    {
        // Steering never leaves NoPath by itself, so a failed walk has to start over.
        if (NoPath(uid))
            _steering.Unregister(uid);

        // Steering only moves entities that carry this marker.
        EnsureComp<ActiveNPCComponent>(uid);
        var steering = _steering.Register(uid, destination);
        steering.Range = range;
        // The pathfinder takes doors with an access lock only for those who can pry, whoever holds the right ID.
        // Officers have the access, so they open such doors by hand like any other.
        steering.Flags = HasComp<LivingNpcSecurityComponent>(uid)
            ? PathFlags.Interact | PathFlags.Prying
            : PathFlags.Interact;
        // Never lowered on the way: the last stretch may still lead round a wall.
        if (Transform(uid).Coordinates.TryDistance(EntityManager, destination, out var distance) && distance > LongWalk)
            steering.PathNodeLimit = LongWalkNodes;
    }

    /// <summary>Lets the shared NPC combat drive an entity that stands still.</summary>
    public void Activate(EntityUid uid)
    {
        EnsureComp<ActiveNPCComponent>(uid);
    }

    public void MoveToEntity(EntityUid uid, EntityUid target, float range = 1.2f)
    {
        MoveTo(uid, new EntityCoordinates(target, Vector2.Zero), range);
    }

    public void Stop(EntityUid uid)
    {
        if (HasComp<NPCSteeringComponent>(uid))
            _steering.Unregister(uid);
    }

    /// <summary>Stops the entity and hands its legs back, for a player or for a sleeping brain.</summary>
    public void Release(EntityUid uid)
    {
        Stop(uid);
        RemComp<ActiveNPCComponent>(uid);
    }

    public bool Arrived(EntityUid uid)
    {
        return TryComp<NPCSteeringComponent>(uid, out var steering) && steering.Status == SteeringStatus.InRange;
    }

    public bool NoPath(EntityUid uid)
    {
        return TryComp<NPCSteeringComponent>(uid, out var steering) && steering.Status == SteeringStatus.NoPath;
    }

    public bool Moving(EntityUid uid)
    {
        return TryComp<NPCSteeringComponent>(uid, out var steering) && steering.Status == SteeringStatus.Moving;
    }

    public bool InRange(EntityUid uid, EntityUid target, float range)
    {
        return Distance(uid, target) <= range;
    }

    /// <summary>NPCs walk on the grid they stand on and know no way to another.</summary>
    public bool SameGrid(EntityUid uid, EntityUid target)
    {
        return Transform(uid).GridUid == Transform(target).GridUid;
    }

    public float Distance(EntityUid uid, EntityUid target)
    {
        var a = _transform.GetMapCoordinates(uid);
        var b = _transform.GetMapCoordinates(target);
        return a.MapId == b.MapId ? (a.Position - b.Position).Length() : float.MaxValue;
    }

    /// <summary>Whether the place has a floor on the grid the entity stands on.</summary>
    public bool HasFloor(EntityUid uid, EntityCoordinates coordinates)
    {
        return Transform(uid).GridUid is { } grid
               && TryComp<MapGridComponent>(grid, out var gridComp)
               && _map.TryGetTileRef(grid, gridComp, coordinates, out var tile)
               && !tile.Tile.IsEmpty;
    }
}
