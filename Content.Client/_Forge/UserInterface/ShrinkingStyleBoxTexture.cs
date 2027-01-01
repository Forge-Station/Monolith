using Robust.Client.Graphics;
using Robust.Shared.Maths;

namespace Content.Client._Forge.UserInterface;

/// <summary>
/// A nine-patch that can be drawn smaller than its corners. The engine shrinks the corners to fit exactly, and at some
/// UI scales rounding then leaves the middle with a negative size, which closes a debug client.
/// </summary>
public sealed class ShrinkingStyleBoxTexture : StyleBoxTexture
{
    /// <summary>How much of a box the corners may take, so rounding cannot make them overlap.</summary>
    private const float Fill = 0.99f;

    public ShrinkingStyleBoxTexture()
    {
    }

    public ShrinkingStyleBoxTexture(StyleBoxTexture copy) : base(copy)
    {
    }

    protected override void DoDraw(DrawingHandleScreen handle, UIBox2 box, float uiScale)
    {
        var width = box.Width + (ExpandMarginLeft + ExpandMarginRight) * uiScale;
        var height = box.Height + (ExpandMarginTop + ExpandMarginBottom) * uiScale;
        var horizontal = Shrink((PatchMarginLeft + PatchMarginRight) * TextureScale.X * uiScale, width);
        var vertical = Shrink((PatchMarginTop + PatchMarginBottom) * TextureScale.Y * uiScale, height);
        if (horizontal >= 1f && vertical >= 1f)
        {
            base.DoDraw(handle, box, uiScale);
            return;
        }

        var (left, top, right, bottom) = (PatchMarginLeft, PatchMarginTop, PatchMarginRight, PatchMarginBottom);
        try
        {
            PatchMarginLeft = left * horizontal;
            PatchMarginRight = right * horizontal;
            PatchMarginTop = top * vertical;
            PatchMarginBottom = bottom * vertical;
            base.DoDraw(handle, box, uiScale);
        }
        finally
        {
            PatchMarginLeft = left;
            PatchMarginRight = right;
            PatchMarginTop = top;
            PatchMarginBottom = bottom;
        }
    }

    private static float Shrink(float corners, float size)
    {
        return corners > 0f && size > 0f && corners > size * Fill ? size * Fill / corners : 1f;
    }
}
