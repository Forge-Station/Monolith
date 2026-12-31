using System.Numerics;

namespace Content.Client._Forge.UserInterface;

/// <summary>
/// Builds <see cref="UIBox2"/> for hand-drawn controls. A control squeezed by its layout can be smaller than its own
/// insets; the engine asserts on the resulting inverted box and takes the client down, so collapse it to zero size.
/// </summary>
public static class ForgeBox
{
    public static UIBox2 New(float left, float top, float right, float bottom)
    {
        return new UIBox2(left, top, MathF.Max(left, right), MathF.Max(top, bottom));
    }

    public static UIBox2 New(Vector2 topLeft, Vector2 bottomRight)
    {
        return new UIBox2(topLeft, Vector2.Max(topLeft, bottomRight));
    }

    public static UIBox2 FromDimensions(float left, float top, float width, float height)
    {
        return UIBox2.FromDimensions(left, top, MathF.Max(0, width), MathF.Max(0, height));
    }

    public static UIBox2 FromDimensions(Vector2 position, Vector2 size)
    {
        return UIBox2.FromDimensions(position, Vector2.Max(Vector2.Zero, size));
    }
}
