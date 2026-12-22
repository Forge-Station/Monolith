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

/// <summary>
/// The drawing board: a top-down grid of tiles, north up. Left button paints, right erases, the wheel zooms and the
/// middle button drags the sheet.
/// </summary>
public sealed class ShipDesignCanvas : Control
{
    private const float MaxZoom = 8f;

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

    public event Action? Changed;
    public event Action? Rotated;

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

    public void Load(IEnumerable<ShipDesignCell> cells)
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

        if (args.Function == EngineKeyFunctions.UIClick)
            _painting = true;
        else if (args.Function == EngineKeyFunctions.UIRightClick)
            _erasing = true;
        else
            return;

        _last = null;
        Apply(args.RelativePosition);
        args.Handle();
    }

    protected override void KeyBindUp(GUIBoundKeyEventArgs args)
    {
        base.KeyBindUp(args);

        if (args.Function == ContentKeyFunctions.MouseMiddle)
            _panning = false;
        else if (args.Function == EngineKeyFunctions.UIClick)
            _painting = false;
        else if (args.Function == EngineKeyFunctions.UIRightClick)
            _erasing = false;
    }

    protected override void MouseMove(GUIMouseMoveEventArgs args)
    {
        base.MouseMove(args);

        if (_panning)
        {
            _pan += (args.RelativePosition - _panFrom) * UIScale;
            _panFrom = args.RelativePosition;
        }
        else if (_painting || _erasing)
        {
            Apply(args.RelativePosition);
        }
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

    private void Apply(Vector2 position)
    {
        var at = (position * UIScale - Origin) / CellSide;
        var x = (int) MathF.Floor(at.X);
        var y = _size - 1 - (int) MathF.Floor(at.Y);
        if (x < 0 || y < 0 || x >= _size || y >= _size || _last == (x, y))
            return;

        _last = (x, y);
        Place(x, y, Rotation);

        // Mirrored across the vertical middle line, with east and west swapped.
        var mirrored = _size - 1 - x;
        if (Mirror && mirrored != x)
            Place(mirrored, y, Rotation is 1 or 3 ? (byte) (4 - Rotation) : Rotation);

        Changed?.Invoke();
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

            if (part.Rotatable)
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

        if (Mirror)
        {
            handle.DrawLine(origin + new Vector2(side / 2, 0), origin + new Vector2(side / 2, side),
                Color.FromHex("#40a0ff80"));
        }
    }

    private ShipPartLayer Order(ShipDesignCell cell)
    {
        return _prototype.TryIndex<ShipPartPrototype>(cell.Part, out var part) ? part.Layer : ShipPartLayer.Floor;
    }
}
