using System.Numerics;
using Content.Client._Forge.Leviathans;
using Content.Client._Forge.PlanetExpeditions;
using Robust.Shared.Prototypes;
using Content.Shared._Forge.Leviathans.Components;
using Content.Shared._Forge.Shuttles.Components;
using Content.Shared._Mono.Radar;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Robust.Client.Graphics;
using Robust.Shared.Map;

namespace Content.Client.Shuttles.UI;

public partial class ShuttleNavControl
{
    private static readonly Color VoidWormRadarColor = Color.FromHex("#9b8cff").WithAlpha(0.9f);
    private static readonly Color VoidWormRadarHeadColor = Color.FromHex("#c4b5ff").WithAlpha(0.95f);

    /// <summary>Plots the helm's saved markers, including tracked targets and off-screen positions.</summary>
    private void DrawForgeNavMarkers(DrawingHandleScreen handle, Matrix3x2 worldToView, MapId map)
    {
        // The orbit zones near the hull; the site itself is already a POI signal on the radar.
        ForgePlanetZoneDrawer.Draw(handle, EntManager, IoCManager.Resolve<IPrototypeManager>(), _transform, Font,
            UIScale, worldToView, map, new Vector2(PixelWidth, PixelHeight),
            EntManager.GetComponentOrNull<TransformComponent>(_consoleEntity)?.GridUid, false);

        if (!EntManager.TryGetComponent<TransformComponent>(_consoleEntity, out var console) ||
            !EntManager.TryGetComponent<ShuttleNavMarkerComponent>(console.GridUid, out var markers))
            return;

        var size = 6f * UIScale;
        var inset = new Vector2(size + 2f * UIScale);
        foreach (var marker in markers.Markers)
        {
            var coordinates = new MapCoordinates(marker.Coordinates, new MapId(marker.MapId));
            if (marker.Kind == ShuttleNavMarkerKind.Entity && marker.Target is { } net &&
                EntManager.TryGetEntity(net, out var target))
            {
                var tracked = _transform.GetMapCoordinates(target.Value);
                if (tracked.MapId != MapId.Nullspace)
                    coordinates = tracked;
            }

            if (coordinates.MapId != map)
                continue;

            var position = Vector2.Clamp(Vector2.Transform(coordinates.Position, worldToView),
                inset, Vector2.Max(inset, new Vector2(PixelWidth, PixelHeight) - inset));
            var top = position - new Vector2(0, size);
            var right = position + new Vector2(size, 0);
            var bottom = position + new Vector2(0, size);
            var left = position - new Vector2(size, 0);
            handle.DrawLine(top, right, marker.Color);
            handle.DrawLine(right, bottom, marker.Color);
            handle.DrawLine(bottom, left, marker.Color);
            handle.DrawLine(left, top, marker.Color);

            var dimensions = handle.GetDimensions(Font, marker.Name, UIScale * 0.8f);
            var labelX = position.X + size + 2f * UIScale;
            if (labelX + dimensions.X > PixelWidth)
                labelX = position.X - size - 2f * UIScale - dimensions.X;
            handle.DrawString(Font, new Vector2(Math.Max(0, labelX), position.Y - dimensions.Y / 2f),
                marker.Name, UIScale * 0.8f, marker.Color);
        }
    }

    /// <summary>
    /// Smooth void-worm body on the mass scanner: uses the same client-predicted path as the world overlay,
    /// so the radar trail stays glued to the head instead of snapping every blip packet.
    /// </summary>
    private void DrawForgeVoidWorms(DrawingHandleScreen handle, Matrix3x2 worldToView, MapId map, Box2 viewBounds)
    {
        if (!EntManager.TrySystem(out VoidWormVisualsSystem? visuals))
            return;

        var query = EntManager.EntityQueryEnumerator<VoidWormComponent, TransformComponent, MobStateComponent>();
        while (query.MoveNext(out var uid, out var worm, out var xform, out var mob))
        {
            if (xform.MapID != map || mob.CurrentState == MobState.Dead)
                continue;

            var headWorld = _transform.GetWorldPosition(xform);
            var headView = Vector2.Transform(headWorld, worldToView);
            var path = visuals.GetPredictedPath(uid) ?? worm.Path;

            var prev = headView;
            var thickness = Math.Clamp(MinimapScale * 0.55f, 1.5f, 4f);

            foreach (var point in path)
            {
                if (!point.Alive)
                    continue;

                var next = Vector2.Transform(point.Position, worldToView);
                if (viewBounds.Contains(prev) || viewBounds.Contains(next))
                    DrawForgeRadarThickLine(handle, prev, next, VoidWormRadarColor, thickness);

                prev = next;
            }

            if (!viewBounds.Contains(headView))
                continue;

            var headSize = Math.Clamp(MinimapScale * 1.1f, 4f, 10f);
            var headBox = new Box2Rotated(Box2.CenteredAround(headView, new Vector2(headSize, headSize)), 0, headView);
            DrawBlipShape(handle, headView, headBox, VoidWormRadarHeadColor, RadarBlipShape.Diamond);
        }
    }

    private static void DrawForgeRadarThickLine(
        DrawingHandleScreen handle,
        Vector2 start,
        Vector2 end,
        Color color,
        float thickness)
    {
        handle.DrawLine(start, end, color);
        var delta = end - start;
        if (delta.LengthSquared() < 0.0001f || thickness <= 1f)
            return;

        var dir = delta.Normalized();
        var perpendicular = new Vector2(-dir.Y, dir.X) * 0.5f;
        for (var i = 1f; i <= thickness; i += 1f)
        {
            var offset = perpendicular * i;
            handle.DrawLine(start + offset, end + offset, color);
            handle.DrawLine(start - offset, end - offset, color);
        }
    }

    /// <summary>True when this radar blip is owned by a locally-known void worm (drawn by <see cref="DrawForgeVoidWorms"/>).</summary>
    private bool IsLocalVoidWormBlip(NetEntity netUid)
    {
        return EntManager.TryGetEntity(netUid, out var uid) && EntManager.HasComponent<VoidWormComponent>(uid.Value);
    }
}
