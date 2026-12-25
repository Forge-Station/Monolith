using System.Linq;
using System.Numerics;
using Content.Shared._Forge.ShipWorkshop;
using Content.Shared.Input;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Shared.Input;
using Robust.Shared.Prototypes;

namespace Content.Client._Forge.ShipWorkshop;

public enum ShipDesignTool : byte
{
    Brush,
    Line,
    Rectangle,
    Frame,
    Fill,
    Pipette,
}

/// <summary>
/// The drawing board: a top-down grid of tiles, north up. Left button paints, right erases, the wheel zooms and the
/// middle button drags the sheet.
/// </summary>
public sealed class ShipDesignCanvas : Control
{
    private const float MaxZoom = 8f;
    private const int MaxHistory = 60;

    /// <summary>Drawings before each change, newest last.</summary>
    private readonly List<ShipDesignCell[]> _undo = new();
    private readonly List<ShipDesignCell[]> _redo = new();

    private ShipDesignTool _tool;

    /// <summary>The corner a line or rectangle is being dragged from.</summary>
    private (int X, int Y)? _from;
    private (int X, int Y)? _to;

    private readonly IPrototypeManager _prototype;
    private readonly Font _font;

    /// <summary>Keyed by cell, layer and, for cables, part: what may share a cell.</summary>
    private readonly Dictionary<(byte X, byte Y, ShipPartLayer Layer, string Cable), ShipDesignCell> _cells = new();

    private bool _painting;
    private bool _erasing;
    private (int X, int Y)? _last;
    private int _size = 40;
    private float _zoom = 1f;

    /// <summary>Offset of the sheet from the middle of the control, in pixels.</summary>
    private Vector2 _pan;

    private bool _panning;
    private Vector2 _panFrom;
    private readonly ShipPartVisuals _visuals;

    public ShipPartPrototype? Brush;
    public byte Rotation;
    public bool Mirror;

    /// <summary>Cells the design check complains about.</summary>
    public HashSet<(int X, int Y)> Marked = new();

    public event Action? Changed;
    public event Action? Rotated;

    /// <summary>The pipette took a brush off the board.</summary>
    public event Action<ShipPartPrototype>? Picked;

    public ShipDesignTool Tool
    {
        get => _tool;
        set
        {
            _tool = value;
            _from = null;
        }
    }

    public ShipDesignCanvas(IPrototypeManager prototype, IResourceCache resources, ShipPartVisuals visuals)
    {
        _prototype = prototype;
        _visuals = visuals;
        _font = new VectorFont(resources.GetResource<FontResource>("/Fonts/NotoSans/NotoSans-Bold.ttf"), 8);
        MouseFilter = MouseFilterMode.Stop;
        RectClipContent = true;
        HorizontalExpand = true;
        VerticalExpand = true;
        MinSize = new Vector2(360, 360);
    }

    public int GridSize
    {
        get => _size;
        set => _size = Math.Clamp(value, 1, 64);
    }

    public List<ShipDesignCell> Cells => _cells.Values.ToList();

    public void Undo()
    {
        Restore(_undo, _redo);
    }

    public void Redo()
    {
        Restore(_redo, _undo);
    }

    private void Restore(List<ShipDesignCell[]> from, List<ShipDesignCell[]> to)
    {
        if (from.Count == 0)
            return;

        to.Add(_cells.Values.ToArray());
        var cells = from[^1];
        from.RemoveAt(from.Count - 1);
        Set(cells);
    }

    private void Remember()
    {
        _undo.Add(_cells.Values.ToArray());
        if (_undo.Count > MaxHistory)
            _undo.RemoveAt(0);

        _redo.Clear();
    }

    public void Load(IEnumerable<ShipDesignCell> cells)
    {
        Remember();
        Set(cells);
    }

    private void Set(IEnumerable<ShipDesignCell> cells)
    {
        _cells.Clear();
        foreach (var cell in cells)
        {
            if (cell.X < _size && cell.Y < _size && _prototype.TryIndex<ShipPartPrototype>(cell.Part, out var part))
                _cells[Key(cell.X, cell.Y, part)] = cell;
        }

        Changed?.Invoke();
    }

    public void Fit()
    {
        _zoom = 1f;
        _pan = Vector2.Zero;
    }

    /// <summary>Side of one cell on screen, in pixels.</summary>
    private float CellSide => MathF.Min(PixelSize.X, PixelSize.Y) / _size * _zoom;

    /// <summary>Top left corner of the sheet on screen, in pixels.</summary>
    private Vector2 Origin => ((Vector2) PixelSize - new Vector2(CellSide * _size)) / 2 + _pan;

    public void Turn(int quarters)
    {
        Rotation = (byte) ((Rotation + quarters + 4) % 4);
        Rotated?.Invoke();
    }

    private static (byte, byte, ShipPartLayer, string) Key(int x, int y, ShipPartPrototype part)
    {
        return ((byte) x, (byte) y, part.Layer, part.Layer == ShipPartLayer.Wiring ? part.ID : string.Empty);
    }

    protected override void KeyBindDown(GUIBoundKeyEventArgs args)
    {
        base.KeyBindDown(args);

        if (args.Function == ContentKeyFunctions.MouseMiddle)
        {
            _panning = true;
            _panFrom = args.RelativePosition;
            args.Handle();
            return;
        }

        var left = args.Function == EngineKeyFunctions.UIClick;
        if (!left && args.Function != EngineKeyFunctions.UIRightClick)
            return;

        args.Handle();
        if (CellAt(args.RelativePosition) is not { } at)
            return;

        if (Tool == ShipDesignTool.Pipette)
        {
            if (left)
                Pick(at);
            return;
        }

        _painting = left;
        _erasing = !left;

        // One press is one step of undo, however far it is dragged.
        Remember();
        switch (Tool)
        {
            case ShipDesignTool.Brush:
                _last = null;
                Stroke(at);
                break;
            case ShipDesignTool.Fill:
                PlaceAll(FillArea(at));
                break;
            default:
                _from = at;
                _to = at;
                break;
        }
    }

    protected override void KeyBindUp(GUIBoundKeyEventArgs args)
    {
        base.KeyBindUp(args);

        if (args.Function == ContentKeyFunctions.MouseMiddle)
        {
            _panning = false;
            return;
        }

        var left = args.Function == EngineKeyFunctions.UIClick;
        if (left ? !_painting : args.Function != EngineKeyFunctions.UIRightClick || !_erasing)
            return;

        if (_from != null)
            PlaceAll(Shape());

        _from = null;
        _painting = false;
        _erasing = false;
    }

    protected override void MouseMove(GUIMouseMoveEventArgs args)
    {
        base.MouseMove(args);

        if (_panning)
        {
            _pan += (args.RelativePosition - _panFrom) * UIScale;
            _panFrom = args.RelativePosition;
            return;
        }

        if (!_painting && !_erasing || CellAt(args.RelativePosition) is not { } at)
            return;

        if (Tool == ShipDesignTool.Brush)
            Stroke(at);
        else if (_from != null)
            _to = at;
    }

    protected override void MouseWheel(GUIMouseWheelEventArgs args)
    {
        base.MouseWheel(args);

        // The point under the cursor stays where it is.
        var cursor = args.RelativePosition * UIScale;
        var at = (cursor - Origin) / CellSide;
        _zoom = Math.Clamp(_zoom * (args.Delta.Y > 0 ? 1.25f : 0.8f), 1f, MaxZoom);
        var centered = ((Vector2) PixelSize - new Vector2(CellSide * _size)) / 2;
        _pan = _zoom <= 1f ? Vector2.Zero : cursor - at * CellSide - centered;
        args.Handle();
    }

    private (int X, int Y)? CellAt(Vector2 position)
    {
        var at = (position * UIScale - Origin) / CellSide;
        var x = (int) MathF.Floor(at.X);
        var y = _size - 1 - (int) MathF.Floor(at.Y);
        return x < 0 || y < 0 || x >= _size || y >= _size ? null : (x, y);
    }

    private void Stroke((int X, int Y) at)
    {
        if (_last == at)
            return;

        _last = at;
        PlaceAll(new[] { at });
    }

    /// <summary>Paints or erases the cells, and their mirror images when mirroring.</summary>
    private void PlaceAll(IEnumerable<(int X, int Y)> cells)
    {
        var done = new HashSet<(int, int)>();
        foreach (var (x, y) in cells)
        {
            if (done.Add((x, y)))
                Place(x, y, Rotation);

            // Mirrored across the vertical middle line, with east and west swapped.
            var mirrored = _size - 1 - x;
            if (Mirror && done.Add((mirrored, y)))
                Place(mirrored, y, Rotation is 1 or 3 ? (byte) (4 - Rotation) : Rotation);
        }

        Changed?.Invoke();
    }

    /// <summary>The cells of the line or rectangle being dragged.</summary>
    private IEnumerable<(int X, int Y)> Shape()
    {
        if (_from is not { } from || _to is not { } to)
            yield break;

        if (Tool == ShipDesignTool.Line)
        {
            var steps = Math.Max(Math.Abs(to.X - from.X), Math.Abs(to.Y - from.Y));
            for (var i = 0; i <= steps; i++)
            {
                var t = steps == 0 ? 0f : (float) i / steps;
                yield return ((int) MathF.Round(from.X + (to.X - from.X) * t),
                    (int) MathF.Round(from.Y + (to.Y - from.Y) * t));
            }

            yield break;
        }

        int minX = Math.Min(from.X, to.X), maxX = Math.Max(from.X, to.X);
        int minY = Math.Min(from.Y, to.Y), maxY = Math.Max(from.Y, to.Y);
        for (var x = minX; x <= maxX; x++)
        {
            for (var y = minY; y <= maxY; y++)
            {
                if (Tool == ShipDesignTool.Rectangle || x == minX || x == maxX || y == minY || y == maxY)
                    yield return (x, y);
            }
        }
    }

    /// <summary>The area around a cell that holds the same as it on the layer being worked on.</summary>
    private List<(int X, int Y)> FillArea((int X, int Y) start)
    {
        var layer = Brush?.Layer ?? ShipPartLayer.Floor;

        string Content((int X, int Y) at)
        {
            var found = _cells.Keys
                .Where(k => k.X == at.X && k.Y == at.Y && k.Layer == layer)
                .Select(k => _cells[k].Part)
                .OrderBy(part => part);
            return string.Join(',', found);
        }

        var wanted = Content(start);
        var seen = new HashSet<(int, int)>();
        var area = new List<(int X, int Y)>();
        var open = new Stack<(int X, int Y)>();
        open.Push(start);
        while (open.TryPop(out var at))
        {
            if (at.X < 0 || at.Y < 0 || at.X >= _size || at.Y >= _size || !seen.Add(at) || Content(at) != wanted)
                continue;

            area.Add(at);
            open.Push((at.X + 1, at.Y));
            open.Push((at.X - 1, at.Y));
            open.Push((at.X, at.Y + 1));
            open.Push((at.X, at.Y - 1));
        }

        return area;
    }

    private void Pick((int X, int Y) at)
    {
        var top = _cells
            .Where(pair => pair.Key.X == at.X && pair.Key.Y == at.Y)
            .OrderByDescending(pair => pair.Key.Layer)
            .Select(pair => pair.Value)
            .FirstOrDefault();

        if (top.Part == null || !_prototype.TryIndex<ShipPartPrototype>(top.Part, out var part))
            return;

        Brush = part;
        Rotation = top.Rotation;
        Picked?.Invoke(part);
    }

    private void Place(int x, int y, byte rotation)
    {
        if (_erasing)
        {
            var top = _cells.Keys
                .Where(k => k.X == x && k.Y == y)
                .OrderByDescending(k => k.Layer)
                .Cast<(byte, byte, ShipPartLayer, string)?>()
                .FirstOrDefault();
            if (top != null)
                _cells.Remove(top.Value);
            return;
        }

        if (Brush is not { } brush)
            return;

        if (brush.Max > 0 &&
            !_cells.ContainsKey(Key(x, y, brush)) &&
            _cells.Values.Count(c => c.Part == brush.ID) >= brush.Max)
        {
            return;
        }

        // Everything stands on a floor; lay plain plating under a part drawn into the void.
        if (brush.Layer != ShipPartLayer.Floor &&
            !_cells.ContainsKey(((byte) x, (byte) y, ShipPartLayer.Floor, string.Empty)))
        {
            var floor = _prototype.EnumeratePrototypes<ShipPartPrototype>()
                .Where(p => p.Layer == ShipPartLayer.Floor)
                .MinBy(p => p.Order);
            if (floor != null)
                _cells[Key(x, y, floor)] = new ShipDesignCell((byte) x, (byte) y, floor.ID, 0);
        }

        _cells[Key(x, y, brush)] = new ShipDesignCell((byte) x, (byte) y, brush.ID, brush.Rotatable ? rotation : (byte) 0);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var cell = CellSide;
        var origin = Origin;
        var side = cell * _size;
        handle.DrawRect(new UIBox2(0, 0, PixelSize.X, PixelSize.Y), Color.FromHex("#08080a"));
        handle.DrawRect(new UIBox2(origin.X, origin.Y, origin.X + side, origin.Y + side), Color.FromHex("#050507"));

        var line = Color.FromHex("#ffffff10");
        for (var i = 0; i <= _size; i++)
        {
            handle.DrawLine(origin + new Vector2(i * cell, 0), origin + new Vector2(i * cell, side), line);
            handle.DrawLine(origin + new Vector2(0, i * cell), origin + new Vector2(side, i * cell), line);
        }

        foreach (var placed in _cells.Values.OrderBy(c => Order(c)))
        {
            if (!_prototype.TryIndex<ShipPartPrototype>(placed.Part, out var part))
                continue;

            var left = origin.X + placed.X * cell;
            var top = origin.Y + (_size - 1 - placed.Y) * cell;
            var box = new UIBox2(left, top, left + cell, top + cell);

            if (_visuals.Texture(part, placed.Rotation) is { } texture)
            {
                handle.DrawTextureRect(texture, box);
            }
            else
            {
                handle.DrawRect(box, part.Color);
                if (part.Glyph.Length > 0)
                    handle.DrawString(_font, new Vector2(left + cell * 0.25f, top + cell * 0.1f), part.Glyph, Color.Black);
            }

            if (part.Entity is { Id: "Thruster" or "SmallThruster" })
            {
                var nozzle = ShipDesignCheck.Nozzle(placed.Rotation);
                var middle = new Vector2(left + cell / 2, top + cell / 2);
                var side2 = new Vector2(nozzle.X, -nozzle.Y);
                handle.DrawLine(middle + side2 * cell * 0.2f, middle + side2 * cell * 0.6f, Color.Orange);
            }
            else if (part.Rotatable)
            {
                var direction = placed.Rotation switch
                {
                    1 => new Vector2(1, 0),
                    2 => new Vector2(0, -1),
                    3 => new Vector2(-1, 0),
                    _ => new Vector2(0, 1),
                };
                var center = new Vector2(left + cell / 2, top + cell / 2);
                handle.DrawLine(center + direction * cell * 0.3f, center + direction * cell * 0.5f, Color.Yellow);
            }
        }

        foreach (var (x, y) in Marked)
        {
            handle.DrawRect(CellBox(x, y), Color.Red, false);
        }

        if (_from != null)
        {
            var preview = _erasing ? Color.FromHex("#ff505060") : Color.FromHex("#60ff8060");
            foreach (var (x, y) in Shape())
            {
                handle.DrawRect(CellBox(x, y), preview);
            }
        }

        if (Mirror)
        {
            handle.DrawLine(origin + new Vector2(side / 2, 0), origin + new Vector2(side / 2, side),
                Color.FromHex("#40a0ff80"));
        }
    }

    private UIBox2 CellBox(int x, int y)
    {
        var cell = CellSide;
        var corner = Origin + new Vector2(x * cell, (_size - 1 - y) * cell);
        return new UIBox2(corner.X, corner.Y, corner.X + cell, corner.Y + cell);
    }

    private ShipPartLayer Order(ShipDesignCell cell)
    {
        return _prototype.TryIndex<ShipPartPrototype>(cell.Part, out var part) ? part.Layer : ShipPartLayer.Floor;
    }
}
