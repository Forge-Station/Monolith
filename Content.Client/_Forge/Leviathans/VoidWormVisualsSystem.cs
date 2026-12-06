using System.Numerics;
using Content.Shared._Forge.Leviathans.Components;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Robust.Client.Graphics;
using Robust.Shared.Timing;

namespace Content.Client._Forge.Leviathans;

/// <summary>
/// Client-predicted void-worm body path so the overlay stays glued to the interpolated head,
/// instead of lagging on the networked Path buffer.
/// </summary>
public sealed class VoidWormVisualsSystem : EntitySystem
{
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly IOverlayManager _overlays = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;

    private VoidWormOverlay? _overlay;
    private readonly Dictionary<EntityUid, List<VoidWormPathPoint>> _predicted = new();

    public override void Initialize()
    {
        base.Initialize();
        _overlay = new VoidWormOverlay(this, EntityManager);
        _overlays.AddOverlay(_overlay);

        SubscribeLocalEvent<VoidWormComponent, ComponentRemove>(OnRemove);
    }

    public override void Shutdown()
    {
        base.Shutdown();
        if (_overlay != null)
            _overlays.RemoveOverlay(_overlay);
        _predicted.Clear();
    }

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);

        if (!_timing.IsFirstTimePredicted)
            return;

        var query = EntityQueryEnumerator<VoidWormComponent, TransformComponent, MobStateComponent>();
        while (query.MoveNext(out var uid, out var worm, out var xform, out var mob))
        {
            if (mob.CurrentState == MobState.Dead || worm.Path.Count == 0)
            {
                _predicted.Remove(uid);
                continue;
            }

            if (!_predicted.TryGetValue(uid, out var visual))
            {
                visual = ClonePath(worm.Path);
                _predicted[uid] = visual;
            }
            else if (visual.Count != worm.Path.Count)
            {
                visual.Clear();
                visual.AddRange(ClonePath(worm.Path));
            }
            else
            {
                for (var i = 0; i < worm.Path.Count; i++)
                {
                    var net = worm.Path[i];
                    var local = visual[i];
                    if (net.Alive && !local.Alive)
                        local = net;
                    local.Alive = net.Alive;
                    visual[i] = local;
                }
            }

            var headPos = _transform.GetWorldPosition(xform);
            var headRot = _transform.GetWorldRotation(xform);
            var spacing = MathF.Max(0.5f, worm.SegmentSpacing);

            // Head warped / FTL / first huge desync — snap instead of rubber-banding for seconds.
            if (TryGetFirstAlive(visual, out var first) &&
                (first.Position - headPos).LengthSquared() > spacing * spacing * 16f)
            {
                Snap(visual, headPos, headRot.ToVec(), spacing);
                continue;
            }

            Follow(visual, headPos, headRot, spacing);
        }
    }

    /// <summary>Predicted body points for overlay draw; null if none.</summary>
    public List<VoidWormPathPoint>? GetPredictedPath(EntityUid uid)
    {
        return _predicted.TryGetValue(uid, out var path) ? path : null;
    }

    private void OnRemove(Entity<VoidWormComponent> ent, ref ComponentRemove args)
    {
        _predicted.Remove(ent.Owner);
    }

    private static List<VoidWormPathPoint> ClonePath(List<VoidWormPathPoint> source)
    {
        var list = new List<VoidWormPathPoint>(source.Count);
        foreach (var point in source)
            list.Add(point);
        return list;
    }

    private static bool TryGetFirstAlive(List<VoidWormPathPoint> path, out VoidWormPathPoint point)
    {
        foreach (var p in path)
        {
            if (!p.Alive)
                continue;

            point = p;
            return true;
        }

        point = default;
        return false;
    }

    private static void Follow(List<VoidWormPathPoint> path, Vector2 headPos, Angle headRot, float spacing)
    {
        var prev = headPos;
        var prevRot = headRot;

        for (var i = 0; i < path.Count; i++)
        {
            var point = path[i];
            if (!point.Alive)
                continue;

            var away = point.Position - prev;
            if (away.LengthSquared() < 0.0001f)
                away = -prevRot.ToVec();

            var pos = prev + away.Normalized() * spacing;
            var towardHead = prev - pos;
            var angle = towardHead.LengthSquared() > 0.0001f
                ? towardHead.ToWorldAngle()
                : prevRot;

            point.Position = pos;
            point.Angle = angle;
            path[i] = point;

            prev = pos;
            prevRot = angle;
        }
    }

    private static void Snap(List<VoidWormPathPoint> path, Vector2 headPos, Vector2 forward, float spacing)
    {
        if (forward.LengthSquared() < 0.0001f)
            forward = Vector2.UnitX;
        else
            forward = forward.Normalized();

        var back = -forward;
        var angle = forward.ToWorldAngle();
        var aliveIndex = 0;
        for (var i = 0; i < path.Count; i++)
        {
            var point = path[i];
            if (!point.Alive)
                continue;

            aliveIndex++;
            point.Position = headPos + back * spacing * aliveIndex;
            point.Angle = angle;
            path[i] = point;
        }
    }
}
