using System.Numerics;
using Robust.Client.Graphics;

namespace Content.Client._Forge.UserInterface;

/// <summary>
/// The cell shape of the Jobs tab as a style box, for controls styled by the stylesheet: a filled outline with the
/// top right and bottom left corners cut off.
/// </summary>
public sealed class ForgeCutStyleBox : StyleBox
{
    private const float Cut = 9;

    // A plain array: stackalloc is not allowed in the client sandbox.
    private readonly Vector2[] _shape = new Vector2[6];

    public Color Fill;
    public Color Line;

    protected override void DoDraw(DrawingHandleScreen handle, UIBox2 box, float uiScale)
    {
        var cut = MathF.Min(Cut * uiScale, MathF.Min(box.Width, box.Height) / 2);

        _shape[0] = box.TopLeft;
        _shape[1] = new Vector2(box.Right - cut, box.Top);
        _shape[2] = new Vector2(box.Right, box.Top + cut);
        _shape[3] = box.BottomRight;
        _shape[4] = new Vector2(box.Left + cut, box.Bottom);
        _shape[5] = new Vector2(box.Left, box.Bottom - cut);

        handle.DrawPrimitives(DrawPrimitiveTopology.TriangleFan, _shape, Fill);

        for (var i = 0; i < _shape.Length; i++)
        {
            handle.DrawLine(_shape[i], _shape[(i + 1) % _shape.Length], Line);
        }
    }
}
