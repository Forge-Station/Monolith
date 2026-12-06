using System.Numerics;
using Robust.Client.Graphics;
using Robust.Shared.Enums;

namespace Content.Client._Forge.PlanetEntry;

/// <summary>
/// Screen-space re-entry: a warm cast over the view, a white-hot rim flickering at the screen edges and plasma
/// streaking outward past the hull, all scaled by <see cref="ForgeAtmosphereEntrySystem.Intensity"/>.
/// The middle of the screen stays clear so the crew can still see their ship.
/// </summary>
public sealed class ForgeAtmosphereEntryOverlay : Robust.Client.Graphics.Overlay
{
    private const int StreakCount = 72;
    private const int EdgeVertices = 4 * 6;
    private const int StreakVertices = 6;

    /// <summary>Where streaks are born, as a fraction of the half-diagonal; inside it the view is left alone.</summary>
    private const float StreakInnerRadius = 0.32f;

    private static readonly Color Tint = Color.FromHex("#ff7426");
    private static readonly Color RimHot = Color.FromHex("#fff1c4");
    private static readonly Color RimWarm = Color.FromHex("#ff5a12");
    private static readonly Color PlasmaHead = Color.FromHex("#fff6d8");
    private static readonly Color PlasmaTail = Color.FromHex("#ff4a0a");

    private readonly ForgeAtmosphereEntrySystem _system;
    /// <summary>Cloud puffs the hull drops through, each a soft disc drawn as a fan of triangles.</summary>
    private const int CloudCount = 26;
    private const int CloudSegments = 16;
    private const int CloudVertices = CloudSegments * 3;

    private readonly DrawVertexUV2DColor[] _vertices =
        new DrawVertexUV2DColor[EdgeVertices + StreakCount * StreakVertices + CloudCount * CloudVertices];

    private readonly float[] _streakAngle = new float[StreakCount];
    private readonly float[] _streakSpeed = new float[StreakCount];
    private readonly float[] _streakPhase = new float[StreakCount];
    private readonly float[] _streakWidth = new float[StreakCount];
    private readonly float[] _streakLength = new float[StreakCount];

    private readonly float[] _cloudAngle = new float[CloudCount];
    private readonly float[] _cloudSpeed = new float[CloudCount];
    private readonly float[] _cloudPhase = new float[CloudCount];
    private readonly float[] _cloudSize = new float[CloudCount];

    public override OverlaySpace Space => OverlaySpace.ScreenSpace;

    public ForgeAtmosphereEntryOverlay(ForgeAtmosphereEntrySystem system)
    {
        _system = system;
        ZIndex = 5;

        for (var i = 0; i < StreakCount; i++)
        {
            _streakAngle[i] = Hash(i, 1) * MathF.Tau;
            _streakSpeed[i] = 0.45f + Hash(i, 2) * 0.9f;
            _streakPhase[i] = Hash(i, 3);
            _streakWidth[i] = Hash(i, 4);
            _streakLength[i] = 0.4f + Hash(i, 5) * 0.6f;
        }

        for (var i = 0; i < CloudCount; i++)
        {
            _cloudAngle[i] = Hash(i, 11) * MathF.Tau;
            _cloudSpeed[i] = 0.5f + Hash(i, 12) * 0.8f;
            _cloudPhase[i] = Hash(i, 13);
            _cloudSize[i] = Hash(i, 14);
        }
    }

    protected override bool BeforeDraw(in OverlayDrawArgs args)
    {
        return _system.Intensity > 0.001f;
    }

    protected override void Draw(in OverlayDrawArgs args)
    {
        var handle = args.ScreenHandle;
        var bounds = args.ViewportBounds;
        var intensity = _system.Heat;
        var cloud = _system.Cloud;
        var haze = _system.Haze;
        var time = _system.Time;

        var left = (float) bounds.Left;
        var top = (float) bounds.Top;
        var right = (float) bounds.Right;
        var bottom = (float) bounds.Bottom;
        var width = right - left;
        var height = bottom - top;
        if (width <= 0f || height <= 0f)
            return;

        var view = new UIBox2(left, top, right, bottom);
        var centre = new Vector2(left + width / 2f, top + height / 2f);
        var halfDiagonal = MathF.Sqrt(width * width + height * height) / 2f;
        var sky = Color.InterpolateBetween(_system.SkyColor, Color.White, 0.35f);

        // The world's air over everything, thickening as the hull gets lower.
        if (haze > 0.001f)
            handle.DrawRect(view, _system.SkyColor.WithAlpha(haze));

        // The whole view runs warm while the air burns.
        if (intensity > 0.001f)
            handle.DrawRect(view, Tint.WithAlpha(0.08f * intensity));

        var count = 0;

        // Dropping through the cloud deck: puffs swell out of the middle and sweep past the edges.
        if (cloud > 0.001f)
        {
            for (var i = 0; i < CloudCount; i++)
            {
                var progress = Fraction(_cloudPhase[i] + time * _cloudSpeed[i] * 0.35f);
                var direction = new Vector2(MathF.Cos(_cloudAngle[i]), MathF.Sin(_cloudAngle[i]));
                var position = centre + direction * halfDiagonal * (0.15f + 1.1f * progress * progress);
                var radius = halfDiagonal * (0.18f + 0.55f * _cloudSize[i]) * (0.3f + progress);
                var alpha = cloud * MathF.Sin(MathF.PI * progress) * 0.55f;
                AddPuff(ref count, position, radius, sky.WithAlpha(alpha));
            }

            // Inside the deck the whole view greys out a little.
            handle.DrawRect(view, sky.WithAlpha(0.22f * cloud));
        }

        if (intensity <= 0.001f)
        {
            handle.DrawPrimitives(DrawPrimitiveTopology.TriangleList, Texture.White,
                new ReadOnlySpan<DrawVertexUV2DColor>(_vertices, 0, count));
            return;
        }

        // A rim of burning air along every edge, flickering.
        var flicker = 1f + 0.10f * MathF.Sin(time * 23f) + 0.06f * MathF.Sin(time * 41f + 1.3f);
        var thickness = MathF.Min(width, height) * (0.07f + 0.13f * intensity) * flicker;
        var rim = Color.InterpolateBetween(RimWarm, RimHot, 0.35f * intensity).WithAlpha(0.8f * intensity);
        var clear = RimWarm.WithAlpha(0f);

        AddEdge(ref count, new Vector2(left, top), new Vector2(right, top), new Vector2(0f, thickness), rim, clear);
        AddEdge(ref count, new Vector2(right, bottom), new Vector2(left, bottom), new Vector2(0f, -thickness), rim, clear);
        AddEdge(ref count, new Vector2(left, bottom), new Vector2(left, top), new Vector2(thickness, 0f), rim, clear);
        AddEdge(ref count, new Vector2(right, top), new Vector2(right, bottom), new Vector2(-thickness, 0f), rim, clear);

        // Plasma racing outward past the hull: the ship is diving into the screen.
        var inner = halfDiagonal * StreakInnerRadius;
        var rush = 0.55f + intensity;

        for (var i = 0; i < StreakCount; i++)
        {
            var progress = Fraction(_streakPhase[i] + time * _streakSpeed[i] * rush);
            var eased = progress * progress;
            var direction = new Vector2(MathF.Cos(_streakAngle[i]), MathF.Sin(_streakAngle[i]));
            var headRadius = inner + (halfDiagonal * 1.05f - inner) * eased;
            var length = (30f + 170f * intensity) * _streakLength[i] * (0.4f + eased);
            var tailRadius = MathF.Max(inner * 0.85f, headRadius - length);
            var streakWidth = (1.2f + 2.8f * _streakWidth[i]) * (0.6f + 0.7f * intensity);
            var alpha = intensity * MathF.Sin(MathF.PI * progress) * 0.85f;

            var normal = new Vector2(-direction.Y, direction.X);
            var head = centre + direction * headRadius;
            var tail = centre + direction * tailRadius;
            var headColor = PlasmaHead.WithAlpha(alpha);
            var tailColor = PlasmaTail.WithAlpha(0f);

            AddQuad(ref count,
                tail + normal * streakWidth * 0.2f, tail - normal * streakWidth * 0.2f,
                head - normal * streakWidth * 0.5f, head + normal * streakWidth * 0.5f,
                tailColor, tailColor, headColor, headColor);
        }

        handle.DrawPrimitives(DrawPrimitiveTopology.TriangleList, Texture.White,
            new ReadOnlySpan<DrawVertexUV2DColor>(_vertices, 0, count));
    }

    /// <summary>A soft round puff: opaque-ish in the middle, nothing at the rim.</summary>
    private void AddPuff(ref int count, Vector2 centre, float radius, Color color)
    {
        if (count + CloudVertices > _vertices.Length)
            return;

        var inner = Color.FromSrgb(color);
        var outer = Color.FromSrgb(color.WithAlpha(0f));
        var uv = new Vector2(0.5f, 0.5f);

        for (var s = 0; s < CloudSegments; s++)
        {
            var a = MathF.Tau * s / CloudSegments;
            var b = MathF.Tau * (s + 1) / CloudSegments;
            _vertices[count++] = new DrawVertexUV2DColor(centre, uv, inner);
            _vertices[count++] = new DrawVertexUV2DColor(centre + new Vector2(MathF.Cos(a), MathF.Sin(a)) * radius, uv, outer);
            _vertices[count++] = new DrawVertexUV2DColor(centre + new Vector2(MathF.Cos(b), MathF.Sin(b)) * radius, uv, outer);
        }
    }

    /// <summary>A strip along one edge: solid at the edge, fading to nothing <paramref name="inward"/> from it.</summary>
    private void AddEdge(ref int count, Vector2 from, Vector2 to, Vector2 inward, Color edge, Color clear)
    {
        var along = Vector2.Normalize(to - from) * inward.Length();
        AddQuad(ref count, from, to, to + inward - along, from + inward + along, edge, edge, clear, clear);
    }

    private void AddQuad(ref int count, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color ca, Color cb, Color cc, Color cd)
    {
        if (count + 6 > _vertices.Length)
            return;

        var la = Color.FromSrgb(ca);
        var lb = Color.FromSrgb(cb);
        var lc = Color.FromSrgb(cc);
        var ld = Color.FromSrgb(cd);
        var uv = new Vector2(0.5f, 0.5f);

        _vertices[count++] = new DrawVertexUV2DColor(a, uv, la);
        _vertices[count++] = new DrawVertexUV2DColor(b, uv, lb);
        _vertices[count++] = new DrawVertexUV2DColor(c, uv, lc);
        _vertices[count++] = new DrawVertexUV2DColor(a, uv, la);
        _vertices[count++] = new DrawVertexUV2DColor(c, uv, lc);
        _vertices[count++] = new DrawVertexUV2DColor(d, uv, ld);
    }

    private static float Fraction(float value)
    {
        return value - MathF.Floor(value);
    }

    /// <summary>A fixed pseudo-random number in [0, 1) for a streak and a salt, so the pattern is stable.</summary>
    private static float Hash(int index, int salt)
    {
        var value = MathF.Sin(index * 12.9898f + salt * 78.233f) * 43758.547f;
        return Fraction(value);
    }
}
