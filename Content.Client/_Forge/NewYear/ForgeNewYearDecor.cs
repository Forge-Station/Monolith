using System.Numerics;
using Content.Client.Resources;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Shared.Timing;

namespace Content.Client._Forge.NewYear;

/// <summary>
/// Decorations over the lobby: a fir garland with lights along the top of the window and snow lying on its controls.
/// Hidden together with the lobby menu, so the character editor stays clear.
/// </summary>
public sealed partial class ForgeNewYearDecor : ForgeNewYearControl
{
    private const float SwagWidth = 320;
    private const int BulbsPerSwag = 7;
    private const float CapHeight = 26;
    /// <summary>How far the snow reaches above the control it lies on.</summary>
    private const float CapRise = 9;
    /// <summary>Width of the rounded ends of the snow texture.</summary>
    private const float CapEnd = 32;

    private static readonly Color[] BulbColors =
    {
        Color.FromHex("#FF5252"),
        Color.FromHex("#FFCD5C"),
        Color.FromHex("#5CE084"),
        Color.FromHex("#60B8FF"),
        Color.FromHex("#F082FF"),
    };

    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IResourceCache _cache = default!;

    /// <summary>The decorations are drawn only while this control is on screen.</summary>
    public Control? Menu;

    /// <summary>The controls snow lies on, and the size of the snow: smaller on buttons, to keep off their text.</summary>
    public (Control Control, float Scale)[] Snowy = Array.Empty<(Control, float)>();

    private Texture? _garland;
    private Texture _bulb = default!;
    private Texture _glow = default!;
    private Texture _cap = default!;

    public ForgeNewYearDecor()
    {
        IoCManager.InjectDependencies(this);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        if (Menu is not { VisibleInTree: true })
            return;

        if (_garland == null)
        {
            _garland = _cache.GetTexture(ForgeNewYearSkin.TextureRoot + "garland.png");
            _bulb = _cache.GetTexture(ForgeNewYearSkin.TextureRoot + "bulb.png");
            _glow = _cache.GetTexture(ForgeNewYearSkin.TextureRoot + "glow.png");
            _cap = _cache.GetTexture(ForgeNewYearSkin.TextureRoot + "snow_cap.png");
        }

        foreach (var (control, scale) in Snowy)
        {
            if (control.VisibleInTree)
                DrawCap(handle, (Vector2) (control.GlobalPixelPosition - GlobalPixelPosition), control.PixelSize.X, scale * UIScale);
        }

        DrawGarland(handle, _garland);
    }

    private void DrawCap(DrawingHandleScreen handle, Vector2 at, float width, float scale)
    {
        var end = CapEnd * scale;
        if (width < end * 2)
            return;

        var top = at.Y - CapRise * scale;
        var bottom = top + CapHeight * scale;
        var middle = _cap.Width - 2 * CapEnd;
        handle.DrawTextureRectRegion(_cap, new UIBox2(at.X, top, at.X + end, bottom),
            new UIBox2(0, 0, CapEnd, _cap.Height));
        handle.DrawTextureRectRegion(_cap, new UIBox2(at.X + width - end, top, at.X + width, bottom),
            new UIBox2(_cap.Width - CapEnd, 0, _cap.Width, _cap.Height));

        // A whole number of repeats, stretched slightly to meet both ends.
        var span = width - 2 * end;
        var count = Math.Max(1, (int) MathF.Round(span / (middle * scale)));
        var step = span / count;
        for (var i = 0; i < count; i++)
        {
            var left = at.X + end + i * step;
            handle.DrawTextureRectRegion(_cap, new UIBox2(left, top, left + step, bottom),
                new UIBox2(CapEnd, 0, CapEnd + middle, _cap.Height));
        }
    }

    private void DrawGarland(DrawingHandleScreen handle, Texture garland)
    {
        var count = Math.Max(1, (int) MathF.Round(PixelSize.X / (SwagWidth * UIScale)));
        var step = PixelSize.X / (float) count;
        var height = garland.Height * UIScale;
        for (var i = 0; i < count; i++)
        {
            handle.DrawTextureRect(garland, new UIBox2(i * step, 0, (i + 1) * step, height));
        }

        var time = Simplified ? 0 : _timing.RealTime.TotalSeconds;
        var bulbSize = new Vector2(_bulb.Width, _bulb.Height) * UIScale * 0.62f;
        for (var i = 0; i < count * BulbsPerSwag; i++)
        {
            var along = (i % BulbsPerSwag + 0.5f) / BulbsPerSwag;
            // The curve of the swag in generate_textures.py, lowered to the edge of the needles.
            var at = new Vector2((i / BulbsPerSwag + along) * step, (11 + 20 * MathF.Sin(along * MathF.PI)) * UIScale);
            var color = BulbColors[i % BulbColors.Length];
            // Neighbours are a third of a turn apart, so the light runs along the garland.
            var lit = Simplified ? 1f : 0.5f + 0.5f * MathF.Sin((float) (time * 2.2 % Math.Tau) - i * MathF.Tau / 3);
            var glow = 23 * UIScale;
            handle.DrawTextureRect(_glow,
                UIBox2.FromDimensions(at + new Vector2(-glow, bulbSize.Y / 2 - glow), new Vector2(glow * 2, glow * 2)),
                color.WithAlpha(0.65f * lit));
            handle.DrawTextureRect(_bulb,
                UIBox2.FromDimensions(at - new Vector2(bulbSize.X / 2, 0), bulbSize),
                Color.InterpolateBetween(color, Color.White, 0.25f * lit).WithAlpha(0.7f + 0.3f * lit));
        }
    }
}
