using System.Numerics;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Shared.Timing;

namespace Content.Client._Forge.Company;

/// <summary>
/// The research thresholds as one track: the archive fills it from the left, opened steps glow green,
/// the next one pulses gold. Hovering a step shows what it gives.
/// </summary>
public sealed class CompanyResearchTrackControl : Control
{
    public sealed class Step
    {
        public string Name = string.Empty;
        public string Purpose = string.Empty;
        public long Cost;
        public bool Owned;
    }

    public static readonly Color OwnedColor = Color.FromHex("#5dba8c");
    public static readonly Color GoldColor = Color.FromHex("#d9b44a");

    private readonly IGameTiming _timing;
    private readonly List<Step> _steps = new();
    private readonly Vector2[] _quad = new Vector2[6];
    private long _points;
    private int _hovered = -1;

    private Font? _font;
    private Font? _small;
    private Color _track = Color.FromHex("#2c2c2c");
    private Color _text = Color.FromHex("#d0d0d0");
    private Color _subText = Color.FromHex("#8a8a8a");
    private Color _background = Color.FromHex("#141414");

    public CompanyResearchTrackControl()
    {
        _timing = IoCManager.Resolve<IGameTiming>();
        MouseFilter = MouseFilterMode.Stop;
        HorizontalExpand = true;
        MinSize = new Vector2(300, 86);
    }

    public void SetTheme(Font font, Font small, Color background, Color track, Color text, Color subText)
    {
        _font = font;
        _small = small;
        _background = background;
        _track = track;
        _text = text;
        _subText = subText;
    }

    public void SetData(IEnumerable<Step> steps, long points)
    {
        _steps.Clear();
        _steps.AddRange(steps);
        _steps.Sort((a, b) => a.Cost.CompareTo(b.Cost));
        _points = points;
    }

    private float Scale => UIScale;

    private float Pad => 70f * Scale;

    private float TrackY => PixelSize.Y / 2f;

    private float NodeX(int index)
    {
        var width = PixelSize.X - Pad * 2f;
        return _steps.Count <= 1 ? PixelSize.X / 2f : Pad + width * index / (_steps.Count - 1);
    }

    /// <summary>How far along the track the archive has come, in pixels.</summary>
    private float FillX()
    {
        if (_steps.Count == 0)
            return 0;

        var startX = Pad * 0.35f;
        if (_points < _steps[0].Cost)
            return startX + (NodeX(0) - startX) * (float) Math.Clamp((double) _points / Math.Max(1, _steps[0].Cost), 0, 1);

        for (var i = 0; i < _steps.Count - 1; i++)
        {
            if (_points >= _steps[i + 1].Cost)
                continue;

            var span = Math.Max(1, _steps[i + 1].Cost - _steps[i].Cost);
            var part = (float) Math.Clamp((double) (_points - _steps[i].Cost) / span, 0, 1);
            return NodeX(i) + (NodeX(i + 1) - NodeX(i)) * part;
        }

        return NodeX(_steps.Count - 1);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);
        if (_steps.Count == 0)
            return;

        var y = TrackY;
        var startX = Pad * 0.35f;
        var endX = NodeX(_steps.Count - 1);
        var fill = FillX();
        var t = (float) _timing.RealTime.TotalSeconds;

        ThickLine(handle, new Vector2(startX, y), new Vector2(endX, y), 6f * Scale, _track);
        ThickLine(handle, new Vector2(startX, y), new Vector2(fill, y), 6f * Scale, GoldColor.WithAlpha(0.85f));
        // A bright bead where the archive is right now.
        handle.DrawCircle(new Vector2(fill, y), 4f * Scale, GoldColor);

        var next = _steps.FindIndex(s => !s.Owned);
        var spacing = _steps.Count <= 1 ? PixelSize.X : NodeX(1) - NodeX(0);
        for (var i = 0; i < _steps.Count; i++)
        {
            var step = _steps[i];
            var p = new Vector2(NodeX(i), y);
            var r = (i == _hovered ? 13f : 11f) * Scale;

            if (i == next)
            {
                var pulse = 0.5f + 0.5f * MathF.Sin(t * 3f);
                handle.DrawCircle(p, r + (4f + pulse * 4f) * Scale, GoldColor.WithAlpha(0.18f));
            }

            var ring = step.Owned ? OwnedColor : i == next ? GoldColor : _subText.WithAlpha(0.6f);
            handle.DrawCircle(p, r + 2f * Scale, ring);
            handle.DrawCircle(p, r, step.Owned ? OwnedColor.WithAlpha(0.85f) : _background);

            if (step.Owned)
            {
                // A check mark: the font may not have one.
                ThickLine(handle, p + new Vector2(-5f, 0f) * Scale, p + new Vector2(-1.5f, 4f) * Scale, 2.5f * Scale, _background);
                ThickLine(handle, p + new Vector2(-1.5f, 4f) * Scale, p + new Vector2(5.5f, -4.5f) * Scale, 2.5f * Scale, _background);
            }
            else if (_small != null)
            {
                var number = (i + 1).ToString();
                var dims = handle.GetDimensions(_small, number, 1f);
                handle.DrawString(_small, p - dims / 2f, number, i == next ? GoldColor : _subText);
            }

            DrawCentered(handle, _font, Fit(handle, _font, step.Name, spacing - 8f * Scale), new Vector2(p.X, y - r - 6f * Scale), true,
                step.Owned ? OwnedColor : i == next ? _text : _subText);
            DrawCentered(handle, _small, CompanyManagementUiFragment.FormatMoney(step.Cost), new Vector2(p.X, y + r + 6f * Scale), false,
                step.Owned ? OwnedColor.WithAlpha(0.8f) : i == next ? GoldColor : _subText);
        }
    }

    private static string Fit(DrawingHandleScreen handle, Font? font, string text, float width)
    {
        if (font == null || handle.GetDimensions(font, text, 1f).X <= width)
            return text;

        for (var len = text.Length - 1; len > 1; len--)
        {
            var cut = text[..len] + "…";
            if (handle.GetDimensions(font, cut, 1f).X <= width)
                return cut;
        }

        return text[..1] + "…";
    }

    private void DrawCentered(DrawingHandleScreen handle, Font? font, string text, Vector2 anchor, bool above, Color color)
    {
        if (font == null || string.IsNullOrEmpty(text))
            return;

        var dims = handle.GetDimensions(font, text, 1f);
        var x = Math.Clamp(anchor.X - dims.X / 2f, 2f, MathF.Max(2f, PixelSize.X - dims.X - 2f));
        handle.DrawString(font, new Vector2(x, above ? anchor.Y - dims.Y : anchor.Y), text, color);
    }

    private void ThickLine(DrawingHandleScreen handle, Vector2 a, Vector2 b, float width, Color color)
    {
        var dir = b - a;
        if (dir.LengthSquared() < 0.01f)
            return;

        var n = Vector2.Normalize(new Vector2(-dir.Y, dir.X)) * (width / 2f);
        _quad[0] = a + n;
        _quad[1] = b + n;
        _quad[2] = b - n;
        _quad[3] = a + n;
        _quad[4] = b - n;
        _quad[5] = a - n;
        handle.DrawPrimitives(DrawPrimitiveTopology.TriangleList, _quad, color);
    }

    protected override void MouseMove(GUIMouseMoveEventArgs args)
    {
        base.MouseMove(args);
        var hit = -1;
        for (var i = 0; i < _steps.Count; i++)
        {
            if (Vector2.Distance(args.RelativePixelPosition, new Vector2(NodeX(i), TrackY)) <= 20f * Scale)
                hit = i;
        }

        if (hit == _hovered)
            return;

        _hovered = hit;
        ToolTip = hit >= 0 ? $"{_steps[hit].Name}\n{_steps[hit].Purpose}" : null;
    }

    protected override void MouseExited()
    {
        base.MouseExited();
        _hovered = -1;
        ToolTip = null;
    }
}
