using System.Numerics;
using Content.Shared._Forge.PlanetExpeditions;
using Content.Shared._WF.Planets;
using Robust.Client.Graphics;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.Client._Forge.PlanetExpeditions;

/// <summary>
/// Draws every landable world's orbit zone on a helm plot: the circle a hull has to be inside to hop into orbit.
/// The world the hull's expedition is bound for is drawn brighter, with its site marked.
/// </summary>
public static class ForgePlanetZoneDrawer
{
    private const int Segments = 64;

    private static readonly Color ZoneColor = Color.FromHex("#4fb3ff");
    private static readonly Color TargetColor = Color.FromHex("#ffb347");
    private static readonly Color SiteColor = Color.FromHex("#ff6a3d");
    private static readonly Color AutopilotColor = Color.FromHex("#7dff8a");

    public static void Draw(
        DrawingHandleScreen handle,
        IEntityManager entMan,
        IPrototypeManager proto,
        SharedTransformSystem xformSystem,
        Font font,
        float uiScale,
        Matrix3x2 worldToView,
        MapId map,
        Vector2 pixelSize,
        EntityUid? hull,
        bool drawSite)
    {
        ForgeExpeditionTargetComponent? target = null;
        if (hull != null)
            entMan.TryGetComponent(hull, out target);

        // Pixels per metre on this plot.
        var scale = (Vector2.Transform(Vector2.UnitX, worldToView) - Vector2.Transform(Vector2.Zero, worldToView)).Length();
        if (scale <= 0f || !float.IsFinite(scale))
            return;

        Vector2? hullPosition = null;
        if (hull != null && entMan.TryGetComponent(hull, out TransformComponent? hullXform) && hullXform.MapID == map)
            hullPosition = xformSystem.GetWorldPosition(hullXform);

        var query = entMan.AllEntityQueryEnumerator<WFSectorPlanetComponent, TransformComponent>();
        while (query.MoveNext(out var body, out var sector, out var xform))
        {
            if (xform.MapID != map || sector.Surface is not { } surfaceId
                || !proto.TryIndex(surfaceId, out WFPlanetSurfacePrototype? surface))
            {
                continue;
            }

            var isTarget = target?.Body != null && entMan.GetNetEntity(body) == target.Body;
            var centre = xformSystem.GetWorldPosition(xform);
            var viewCentre = Vector2.Transform(centre, worldToView);
            var radius = MathF.Max(surface.OrbitRange * scale, 6f * uiScale);

            // Off the plot entirely.
            if (viewCentre.X + radius < 0 || viewCentre.Y + radius < 0
                || viewCentre.X - radius > pixelSize.X || viewCentre.Y - radius > pixelSize.Y)
            {
                // The expedition's world still shows which way it is.
                if (isTarget)
                {
                    var away = entMan.GetComponent<MetaDataComponent>(body).EntityName;
                    DrawPointer(handle, font, uiScale, viewCentre, pixelSize, TargetColor,
                        hullPosition is { } from
                            ? Loc.GetString("forge-planet-zone-away", ("world", away), ("km", Km(from, centre)))
                            : Loc.GetString("forge-planet-zone-target", ("world", away)));
                }

                continue;
            }

            var color = isTarget ? TargetColor : ZoneColor;
            handle.DrawCircle(viewCentre, radius, color.WithAlpha(isTarget ? 0.10f : 0.05f));
            DrawRing(handle, viewCentre, radius, color.WithAlpha(isTarget ? 0.9f : 0.55f), !isTarget);

            var name = entMan.GetComponent<MetaDataComponent>(body).EntityName;
            var label = isTarget
                ? Loc.GetString("forge-planet-zone-target", ("world", name))
                : Loc.GetString("forge-planet-zone", ("world", name));
            var labelScale = uiScale * 0.8f;
            var dimensions = handle.GetDimensions(font, label, labelScale);
            var labelPos = new Vector2(viewCentre.X - dimensions.X / 2f, viewCentre.Y - radius - dimensions.Y - 2f * uiScale);
            labelPos = Vector2.Clamp(labelPos, Vector2.Zero, Vector2.Max(Vector2.Zero, pixelSize - dimensions));
            handle.DrawString(font, labelPos, label, labelScale, color);

            if (drawSite && isTarget && target!.Site is { } site)
                DrawSite(handle, font, uiScale, Vector2.Transform(target.SitePosition, worldToView), Loc.GetString(site));
        }

        // Where the autopilot is taking the hull.
        if (hullPosition is { } start && target?.Autopilot is { } destination)
        {
            var end = Vector2.Transform(destination, worldToView);
            handle.DrawLine(Vector2.Transform(start, worldToView), end, AutopilotColor);
            DrawPointer(handle, font, uiScale, end, pixelSize, AutopilotColor,
                Loc.GetString("forge-planet-autopilot", ("km", Km(start, destination))));
        }
    }

    private static float Km(Vector2 from, Vector2 to)
    {
        return MathF.Round((to - from).Length() / 1000f, 1);
    }

    /// <summary>A labelled diamond, held at the edge of the plot when its point is outside it.</summary>
    private static void DrawPointer(
        DrawingHandleScreen handle,
        Font font,
        float uiScale,
        Vector2 position,
        Vector2 pixelSize,
        Color color,
        string label)
    {
        var size = 6f * uiScale;
        var inset = new Vector2(size + 2f * uiScale);
        position = Vector2.Clamp(position, inset, Vector2.Max(inset, pixelSize - inset));

        var top = position - new Vector2(0, size);
        var right = position + new Vector2(size, 0);
        var bottom = position + new Vector2(0, size);
        var left = position - new Vector2(size, 0);
        handle.DrawLine(top, right, color);
        handle.DrawLine(right, bottom, color);
        handle.DrawLine(bottom, left, color);
        handle.DrawLine(left, top, color);

        var labelScale = uiScale * 0.8f;
        var dimensions = handle.GetDimensions(font, label, labelScale);
        var x = position.X + size + 2f * uiScale;
        if (x + dimensions.X > pixelSize.X)
            x = position.X - size - 2f * uiScale - dimensions.X;

        handle.DrawString(font, new Vector2(MathF.Max(0, x), position.Y + size), label, labelScale, color);
    }

    private static void DrawRing(DrawingHandleScreen handle, Vector2 centre, float radius, Color color, bool dashed)
    {
        for (var i = 0; i < Segments; i++)
        {
            if (dashed && i % 2 == 1)
                continue;

            var a = MathF.Tau * i / Segments;
            var b = MathF.Tau * (i + 1) / Segments;
            handle.DrawLine(centre + new Vector2(MathF.Cos(a), MathF.Sin(a)) * radius,
                centre + new Vector2(MathF.Cos(b), MathF.Sin(b)) * radius, color);
        }
    }

    private static void DrawSite(DrawingHandleScreen handle, Font font, float uiScale, Vector2 position, string name)
    {
        var size = 5f * uiScale;
        handle.DrawLine(position - new Vector2(size, size), position + new Vector2(size, size), SiteColor);
        handle.DrawLine(position - new Vector2(size, -size), position + new Vector2(size, -size), SiteColor);
        handle.DrawCircle(position, size * 1.6f, SiteColor.WithAlpha(0.8f), false);
        handle.DrawString(font, position + new Vector2(size * 2f, -size), name, uiScale * 0.75f, SiteColor);
    }
}
