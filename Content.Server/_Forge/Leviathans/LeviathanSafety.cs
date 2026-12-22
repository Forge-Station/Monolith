using System.Numerics;
using Content.Server._Mono.Cleanup;
using Content.Server._NF.Shuttles.Components;
using Content.Server.Shuttles.Components;
using Content.Shared.NPC.Systems;
using Content.Shared.Shuttles.Components;
using Content.Shared.Tiles;
using Robust.Shared.Map;
using Robust.Shared.Maths;

namespace Content.Server._Forge.Leviathans;

/// <summary>
/// Shared safe-zone / POI rules for forge leviathans.
/// </summary>
public static class LeviathanSafety
{
    /// <summary>No hunting inside this radius of map origin (0, 0).</summary>
    public const float SafeZoneRadius = 10000f;

    /// <summary>How far from origin fleeing leviathans run to.</summary>
    public const float FleeDistance = 15000f;

    /// <summary>Flee speed while escaping the safe zone.</summary>
    public const float FleeSpeed = 300f;

    public static bool IsInsideSafeZone(Vector2 worldPos)
    {
        return worldPos.LengthSquared() < SafeZoneRadius * SafeZoneRadius;
    }

    public static bool IsInsideSafeZone(MapCoordinates coords)
    {
        return IsInsideSafeZone(coords.Position);
    }

    /// <summary>
    /// Radial flee point at <see cref="FleeDistance"/> from origin, along the current bearing.
    /// </summary>
    public static Vector2 GetFleePoint(Vector2 worldPos, int seed)
    {
        Vector2 dir;
        if (worldPos.LengthSquared() > 1f)
            dir = worldPos.Normalized();
        else
            dir = Angle.FromDegrees((seed * 47) % 360).ToVec();

        return dir * FleeDistance;
    }

    /// <summary>
    /// True for anything in the Leviathan faction (wormlings, polyps, other leviathans) — they never hurt their own.
    /// </summary>
    public static bool IsLeviathanKin(EntityManager ent, EntityUid uid)
    {
        return ent.System<NpcFactionSystem>().IsMember(uid, "Leviathan");
    }

    /// <summary>
    /// True when the entity sits on a grid leviathans must not touch.
    /// </summary>
    public static bool IsOnForbiddenGrid(EntityManager ent, EntityUid uid)
    {
        var grid = ent.GetComponent<TransformComponent>(uid).GridUid;
        return grid != null && IsForbiddenGrid(ent, grid.Value);
    }

    /// <summary>
    /// True for POIs, protected stations, force-anchored outposts — never hunt or chew these.
    /// </summary>
    public static bool IsForbiddenGrid(EntityManager ent, EntityUid grid)
    {
        if (!ent.EntityExists(grid))
            return true;

        if (ent.HasComponent<ProtectedGridComponent>(grid) ||
            ent.HasComponent<ForceAnchorComponent>(grid) ||
            ent.HasComponent<PoiCaptureComponent>(grid))
            return true;

        // Mobile POIs: CleanupImmune from BaseMobilePOI, and not a player shuttle.
        if (ent.HasComponent<CleanupImmuneComponent>(grid))
        {
            if (!ent.TryGetComponent(grid, out IFFComponent? iff) ||
                (iff.Flags & IFFFlags.IsPlayerShuttle) == 0)
                return true;
        }

        return false;
    }
}
