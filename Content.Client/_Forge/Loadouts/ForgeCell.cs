using System.Numerics;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client._Forge.Loadouts;

/// <summary>
/// A cell with two cut corners (top right and bottom left) instead of a plain square: the Forge loadout's own
/// shape. Children fill it. When <see cref="Marked"/> it also gets short ticks on the other two corners.
/// </summary>
public sealed class ForgeCell : Control
{
    // A plain array: stackalloc is not allowed in the client sandbox.
    private readonly Vector2[] _shape = new Vector2[6];

    public Color Fill = ForgeLoadoutColors.Cell;
    public Color Line = ForgeLoadoutColors.Border;
    public float Thickness = 1;
    public float Cut = 9;
    public bool Marked;

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var w = PixelWidth;
        var h = PixelHeight;
        var c = Cut * UIScale;

        var shape = _shape;
        shape[0] = new Vector2(0, 0);
        shape[1] = new Vector2(w - c, 0);
        shape[2] = new Vector2(w, c);
        shape[3] = new Vector2(w, h);
        shape[4] = new Vector2(c, h);
        shape[5] = new Vector2(0, h - c);

        handle.DrawPrimitives(DrawPrimitiveTopology.TriangleFan, shape, Fill);

        for (var i = 0; i < shape.Length; i++)
        {
            handle.DrawLine(shape[i], shape[(i + 1) % shape.Length], Line);
        }

        if (!Marked)
            return;

        // Ticks on the two square corners.
        var tick = 6 * UIScale;
        handle.DrawLine(new Vector2(0, 0), new Vector2(tick, 0), Line);
        handle.DrawLine(new Vector2(0, 0), new Vector2(0, tick), Line);
        handle.DrawLine(new Vector2(w, h), new Vector2(w - tick, h), Line);
        handle.DrawLine(new Vector2(w, h), new Vector2(w, h - tick), Line);
    }
}

/// <summary>
/// Draws thin leader lines from the slot cells to the frame of the character, ending in a small dot, so the slots
/// read as attached to the body instead of floating beside it. Sits under the slot columns and takes no input.
/// </summary>
public sealed class ForgeLinkLayer : Control
{
    private readonly List<(Control Cell, bool Left, Func<Color> Tint)> _links = new();
    private readonly Control _frame;

    public ForgeLinkLayer(Control frame)
    {
        _frame = frame;
        MouseFilter = MouseFilterMode.Ignore;
    }

    public void Add(Control cell, bool left, Func<Color> tint)
    {
        _links.Add((cell, left, tint));
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        if (!_frame.Visible || _frame.PixelSize.Y <= 0)
            return;

        var origin = GlobalPixelPosition;
        var frameTop = _frame.GlobalPixelPosition.Y - origin.Y;
        var frameBottom = frameTop + _frame.PixelSize.Y;
        var frameLeft = _frame.GlobalPixelPosition.X - origin.X;
        var frameRight = frameLeft + _frame.PixelSize.X;

        foreach (var (cell, left, tint) in _links)
        {
            if (!cell.Visible || cell.PixelSize.Y <= 0)
                continue;

            var pos = cell.GlobalPixelPosition - origin;
            var y = pos.Y + cell.PixelSize.Y / 2f;
            var from = new Vector2(left ? pos.X + cell.PixelSize.X : pos.X, y);

            // Aim at the body: straight across when level with the frame, else to its nearest edge point.
            var targetY = Math.Clamp(y, frameTop + 12 * UIScale, frameBottom - 12 * UIScale);
            var to = new Vector2(left ? frameLeft : frameRight, targetY);

            var color = tint();
            if (color.A <= 0f)
                continue;

            var knee = new Vector2(from.X + (to.X - from.X) * 0.45f, y);
            handle.DrawLine(from, knee, color);
            handle.DrawLine(knee, to, color);

            var dot = 2 * UIScale;
            handle.DrawRect(new UIBox2(to.X - dot, to.Y - dot, to.X + dot, to.Y + dot), color);
        }
    }
}
