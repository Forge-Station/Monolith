using System.Numerics;
using Content.Shared._Forge.Leviathans.Components;
using Content.Shared._Mono.Radar;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Shuttles.Components;
using Robust.Shared.Map;
using Robust.Shared.Physics.Components;

namespace Content.Server._Mono.Radar;

/// <summary>
/// Forge: void-worm mass-scanner signature.
/// Emits head+body blips that share the worm's map velocity so the client can extrapolate
/// between radar packets instead of rubber-banding a frozen hitscan polyline.
/// </summary>
public sealed partial class RadarBlipSystem
{
    private static readonly BlipConfig VoidWormHeadConfig = new()
    {
        Color = Color.FromHex("#c4b5ff"),
        Shape = RadarBlipShape.Diamond,
        Bounds = new Box2(-3.6f, -3.6f, 3.6f, 3.6f),
    };

    private static readonly BlipConfig VoidWormBodyConfig = new()
    {
        Color = Color.FromHex("#9b8cff"),
        Shape = RadarBlipShape.Circle,
        Bounds = new Box2(-2.0f, -2.0f, 2.0f, 2.0f),
    };

    private void AssembleVoidWormTrails(List<Vector2> sourcePositions, RadarConsoleComponent component)
    {
        var query = EntityQueryEnumerator<VoidWormComponent, TransformComponent, MobStateComponent, PhysicsComponent>();
        while (query.MoveNext(out var uid, out var worm, out var xform, out var mob, out var physics))
        {
            if (mob.CurrentState == MobState.Dead)
                continue;

            var head = _xform.GetWorldPosition(xform);
            if (!NearAnySources(head, sourcePositions, component.MaxRange) &&
                !WormPathNearSources(worm, sourcePositions, component.MaxRange))
                continue;

            if (xform.MapUid is not { } mapUid)
                continue;

            var netUid = GetNetEntity(uid);
            var velocity = _physics.GetMapLinearVelocity(uid, physics, xform);
            var rotation = _xform.GetWorldRotation(xform);
            var headCfg = GetOrAddConfig(VoidWormHeadConfig);
            var bodyCfg = GetOrAddConfig(VoidWormBodyConfig);

            AddWormBlip(netUid, mapUid, head, velocity, rotation, headCfg);

            foreach (var point in worm.Path)
            {
                if (!point.Alive)
                    continue;

                if (!NearAnySources(point.Position, sourcePositions, component.MaxRange))
                    continue;

                AddWormBlip(netUid, mapUid, point.Position, velocity, point.Angle, bodyCfg);
            }
        }
    }

    private void AddWormBlip(
        NetEntity netUid,
        EntityUid mapUid,
        Vector2 worldPos,
        Vector2 velocity,
        Angle rotation,
        ushort configIdx)
    {
        var coord = new EntityCoordinates(mapUid, worldPos);
        _tempBlipsCache.Add(new(
            netUid,
            GetNetCoordinates(coord),
            velocity,
            rotation,
            configIdx,
            null));
    }

    private static bool WormPathNearSources(VoidWormComponent worm, List<Vector2> sources, float range)
    {
        foreach (var point in worm.Path)
        {
            if (point.Alive && NearAnySources(point.Position, sources, range))
                return true;
        }

        return false;
    }
}
