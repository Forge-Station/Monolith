using System.Numerics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Maths;

namespace Content.Client._Forge.ShipWorkshop;

/// <summary>
/// A centre between side panels, which take their width first. A horizontal <see cref="BoxContainer"/> measures in order,
/// so wrapping text or buttons in the middle take the whole row and push what comes after them out of the window.
/// </summary>
public sealed class SidePanelRow : Container
{
    private readonly Control? _left;
    private readonly Control _centre;
    private readonly Control? _right;

    public SidePanelRow(Control? left, Control centre, Control? right)
    {
        _left = left;
        _centre = centre;
        _right = right;

        if (left != null)
            AddChild(left);
        AddChild(centre);
        if (right != null)
            AddChild(right);
    }

    protected override Vector2 MeasureOverride(Vector2 availableSize)
    {
        var size = Vector2.Zero;
        MeasurePart(_left, availableSize, ref size);
        MeasurePart(_right, availableSize, ref size);
        MeasurePart(_centre, availableSize, ref size);
        return size;
    }

    private static void MeasurePart(Control? part, Vector2 available, ref Vector2 size)
    {
        if (part == null)
            return;

        part.Measure(new Vector2(Math.Max(0f, available.X - size.X), available.Y));
        size = new Vector2(size.X + part.DesiredSize.X, Math.Max(size.Y, part.DesiredSize.Y));
    }

    protected override Vector2 ArrangeOverride(Vector2 finalSize)
    {
        var left = _left?.DesiredSize.X ?? 0f;
        var right = Math.Max(left, finalSize.X - (_right?.DesiredSize.X ?? 0f));
        _left?.Arrange(new UIBox2(0f, 0f, left, finalSize.Y));
        _centre.Arrange(new UIBox2(left, 0f, right, finalSize.Y));
        _right?.Arrange(new UIBox2(right, 0f, finalSize.X, finalSize.Y));
        return finalSize;
    }
}
