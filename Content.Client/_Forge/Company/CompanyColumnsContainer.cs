using System.Numerics;
using Robust.Client.UserInterface;

namespace Content.Client._Forge.Company;

/// <summary>
/// Lays children out in equal-width columns, row by row. Each child is measured at the column width,
/// so wrapping text wraps there. A BoxContainer or GridContainer instead measures text at its full line
/// length and lets the first card take the whole row.
/// </summary>
public sealed class CompanyColumnsContainer : Control
{
    public int Columns { get; set; } = 2;
    public float Gap { get; set; } = 6f;

    private float ColumnWidth(float width)
    {
        var columns = Math.Max(1, Columns);
        return MathF.Max(0f, (width - Gap * (columns - 1)) / columns);
    }

    protected override Vector2 MeasureOverride(Vector2 availableSize)
    {
        var width = float.IsFinite(availableSize.X) ? availableSize.X : 600f;
        var column = ColumnWidth(width);
        var columns = Math.Max(1, Columns);

        var height = 0f;
        var row = 0f;
        var index = 0;
        foreach (var child in Children)
        {
            child.Measure(new Vector2(column, float.PositiveInfinity));
            row = MathF.Max(row, child.DesiredSize.Y);
            if (++index % columns == 0)
            {
                height += row;
                row = 0f;
            }
        }

        return new Vector2(width, height + row);
    }

    protected override Vector2 ArrangeOverride(Vector2 finalSize)
    {
        var column = ColumnWidth(finalSize.X);
        var columns = Math.Max(1, Columns);
        var children = new List<Control>(Children);

        var y = 0f;
        for (var start = 0; start < children.Count; start += columns)
        {
            var row = 0f;
            for (var i = start; i < Math.Min(start + columns, children.Count); i++)
            {
                children[i].Measure(new Vector2(column, float.PositiveInfinity));
                row = MathF.Max(row, children[i].DesiredSize.Y);
            }

            for (var i = start; i < Math.Min(start + columns, children.Count); i++)
            {
                var x = (i - start) * (column + Gap);
                children[i].Arrange(UIBox2.FromDimensions(new Vector2(x, y), new Vector2(column, row)));
            }

            y += row;
        }

        return finalSize;
    }
}
