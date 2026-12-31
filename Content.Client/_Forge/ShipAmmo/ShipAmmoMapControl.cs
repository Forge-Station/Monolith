using System.Numerics;
using Content.Shared._Lua.AmmoLoader;
using Content.Shared._Mono.ShipGuns;
using Robust.Client.Graphics;
using Robust.Client.Input;
using Robust.Client.UserInterface;
using Robust.Shared.Input;
using Robust.Shared.Map.Components;
using Key = Robust.Client.Input.Keyboard.Key;

namespace Content.Client._Forge.ShipAmmo;

/// <summary>
/// Top-down plan of the ship with its guns as markers, coloured by ammo state. Click selects,
/// Shift adds to the selection, dragging a box selects a group, right click asks for a menu.
/// </summary>
public sealed partial class ShipAmmoMapControl : Control
{
    [Dependency] private IEntityManager _entMan = default!;
    [Dependency] private IInputManager _input = default!;

    private static Color Background => ShipAmmoTheme.MapBackground;
    private static Color TileColor => ShipAmmoTheme.MapTile;
    private static Color Accent => ShipAmmoTheme.Accent;

    private readonly List<Vector2i> _tiles = new();
    private readonly List<AmmoLoaderLinkedTurret> _guns = new();
    private EntityUid? _grid;
    private float _tileSize = 1f;
    private Vector2 _min;
    private Vector2 _max;
    private Vector2? _loader;
    private Vector2? _dragStart;
    private Vector2 _dragNow;
    private bool _dragging;

    /// <summary>The selection, owned by the panel.</summary>
    public HashSet<NetEntity> Selected { get; set; } = new();

    public NetEntity? Hovered { get; set; }

    public event Action<NetEntity?, bool>? OnClickGun;
    public event Action<List<NetEntity>, bool>? OnBox;
    public event Action<NetEntity>? OnContext;
    public event Action<NetEntity?>? OnHoverChanged;

    public ShipAmmoMapControl()
    {
        IoCManager.InjectDependencies(this);
        MouseFilter = MouseFilterMode.Stop;
        RectClipContent = true;
        MinSize = new Vector2(340, 300);
        HorizontalExpand = true;
        VerticalExpand = true;
    }

    public void SetGrid(EntityUid? grid)
    {
        _grid = grid;
    }

    public void SetLoader(Vector2 loader)
    {
        _loader = loader;
    }

    /// <summary>Replaces the guns shown, for example after a filter change.</summary>
    public void SetStateGuns(List<AmmoLoaderLinkedTurret> guns)
    {
        _guns.Clear();
        _guns.AddRange(guns);
        RefreshTiles();
    }

    private void RefreshTiles()
    {
        _tiles.Clear();
        _tileSize = 1f;

        if (_grid is { } gridUid && _entMan.TryGetComponent(gridUid, out MapGridComponent? grid))
        {
            _tileSize = grid.TileSize;
            var maps = _entMan.System<SharedMapSystem>();
            var tiles = maps.GetAllTiles(gridUid, grid);
            while (tiles.MoveNext(out var tile))
                _tiles.Add(tile.Value.GridIndices);
        }

        var min = new Vector2(float.MaxValue);
        var max = new Vector2(float.MinValue);
        foreach (var idx in _tiles)
        {
            min = Vector2.Min(min, new Vector2(idx.X, idx.Y) * _tileSize);
            max = Vector2.Max(max, new Vector2(idx.X + 1, idx.Y + 1) * _tileSize);
        }

        foreach (var gun in _guns)
        {
            min = Vector2.Min(min, gun.LocalPosition - new Vector2(1f));
            max = Vector2.Max(max, gun.LocalPosition + new Vector2(1f));
        }

        if (_loader is { } loader)
        {
            min = Vector2.Min(min, loader - new Vector2(1f));
            max = Vector2.Max(max, loader + new Vector2(1f));
        }

        if (min.X > max.X)
        {
            min = Vector2.Zero;
            max = Vector2.One;
        }

        _min = min;
        _max = max;
    }

    private bool TryLayout(out float scale, out Vector2 origin)
    {
        scale = 1f;
        origin = default;

        var extent = _max - _min;
        if (extent.X <= 0f || extent.Y <= 0f)
            return false;

        const float pad = 24f;
        var size = new Vector2(PixelSize.X, PixelSize.Y);
        scale = MathF.Min((size.X - 2f * pad) / extent.X, (size.Y - 2f * pad) / extent.Y);
        if (scale <= 0f)
            return false;

        origin = new Vector2((size.X - extent.X * scale) / 2f, (size.Y - extent.Y * scale) / 2f);
        return true;
    }

    // Grid +Y is up on the plan, so the vertical axis is flipped.
    private Vector2 ToPixel(Vector2 local, float scale, Vector2 origin)
    {
        return new Vector2(origin.X + (local.X - _min.X) * scale, origin.Y + (_max.Y - local.Y) * scale);
    }

    private static float MarkerHalf(float scale)
    {
        return MathF.Max(7f, scale * 0.45f);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);
        handle.DrawRect(UIBox2.FromDimensions(Vector2.Zero, new Vector2(PixelSize.X, PixelSize.Y)), Background);

        if (!TryLayout(out var scale, out var origin))
            return;

        var tilePx = scale * _tileSize;
        foreach (var idx in _tiles)
        {
            var topLeft = ToPixel(new Vector2(idx.X * _tileSize, (idx.Y + 1) * _tileSize), scale, origin);
            handle.DrawRect(UIBox2.FromDimensions(topLeft, new Vector2(tilePx + 0.5f, tilePx + 0.5f)), TileColor);
        }

        var half = MarkerHalf(scale);

        if (_loader is { } loader)
        {
            var c = ToPixel(loader, scale, origin);
            var box = UIBox2.FromDimensions(c - new Vector2(half), new Vector2(half * 2f));
            handle.DrawRect(box, Accent, false);
            handle.DrawRect(UIBox2.FromDimensions(c - new Vector2(half * 0.4f), new Vector2(half * 0.8f)), Accent);
        }

        foreach (var gun in _guns)
        {
            var c = ToPixel(gun.LocalPosition, scale, origin);
            var color = ShipAmmoVisuals.StatusColor(gun.Status);
            var box = UIBox2.FromDimensions(c - new Vector2(half), new Vector2(half * 2f));

            var typeColor = ShipAmmoVisuals.TypeColor(gun.GunType);
            handle.DrawRect(box, ShipAmmoTheme.MapDeck);
            handle.DrawRect(box, typeColor.WithAlpha(0.18f));
            if (gun.AmmoCapacity > 0)
            {
                var frac = Math.Clamp(gun.AmmoCount / (float) gun.AmmoCapacity, 0f, 1f);
                var fill = UIBox2.FromDimensions(
                    new Vector2(box.Left, box.Bottom - box.Height * frac),
                    new Vector2(box.Width, box.Height * frac));
                handle.DrawRect(fill, color.WithAlpha(0.55f));
            }
            else if (gun.Status != Content.Shared._Forge.ShipAmmo.ShipAmmoGunStatus.NotApplicable)
            {
                handle.DrawRect(box, color.WithAlpha(0.25f));
            }

            handle.DrawRect(box, color, false);
            handle.DrawRect(Grow(box, -1f), color, false);

            // The strip on top tells the class of the gun: copper ballistic, violet missile, aqua energy.
            handle.DrawRect(UIBox2.FromDimensions(box.TopLeft, new Vector2(box.Width, MathF.Max(4f, half * 0.35f))), typeColor);

            if (Selected.Contains(gun.Turret))
                handle.DrawRect(Grow(box, 3f), Color.White, false);

            if (Hovered == gun.Turret)
                handle.DrawRect(Grow(box, 5f), Accent, false);
        }

        if (_dragging && _dragStart is { } start)
        {
            var rect = new UIBox2(
                MathF.Min(start.X, _dragNow.X), MathF.Min(start.Y, _dragNow.Y),
                MathF.Max(start.X, _dragNow.X), MathF.Max(start.Y, _dragNow.Y));
            handle.DrawRect(rect, Accent.WithAlpha(0.15f));
            handle.DrawRect(rect, Accent, false);
        }
    }

    private static UIBox2 Grow(UIBox2 box, float by)
    {
        return new UIBox2(box.Left - by, box.Top - by, box.Right + by, box.Bottom + by);
    }

    private NetEntity? Hit(Vector2 pixel)
    {
        if (!TryLayout(out var scale, out var origin))
            return null;

        var reach = MarkerHalf(scale) + 3f;
        NetEntity? best = null;
        var bestDistance = float.MaxValue;
        foreach (var gun in _guns)
        {
            var c = ToPixel(gun.LocalPosition, scale, origin);
            var d = pixel - c;
            if (MathF.Abs(d.X) > reach || MathF.Abs(d.Y) > reach)
                continue;

            var distance = d.LengthSquared();
            if (distance >= bestDistance)
                continue;

            bestDistance = distance;
            best = gun.Turret;
        }

        return best;
    }

    protected override void KeyBindDown(GUIBoundKeyEventArgs args)
    {
        base.KeyBindDown(args);

        if (args.Function == EngineKeyFunctions.UIClick)
        {
            _dragStart = args.RelativePixelPosition;
            _dragNow = args.RelativePixelPosition;
            _dragging = false;
            args.Handle();
        }
        else if (args.Function == EngineKeyFunctions.UIRightClick)
        {
            if (Hit(args.RelativePixelPosition) is { } gun)
                OnContext?.Invoke(gun);

            args.Handle();
        }
    }

    protected override void KeyBindUp(GUIBoundKeyEventArgs args)
    {
        base.KeyBindUp(args);
        if (args.Function != EngineKeyFunctions.UIClick || _dragStart == null)
            return;

        var additive = _input.IsKeyDown(Key.Shift);
        if (_dragging)
        {
            var start = _dragStart.Value;
            var end = args.RelativePixelPosition;
            var rect = new UIBox2(
                MathF.Min(start.X, end.X), MathF.Min(start.Y, end.Y),
                MathF.Max(start.X, end.X), MathF.Max(start.Y, end.Y));

            var inside = new List<NetEntity>();
            if (TryLayout(out var scale, out var origin))
            {
                foreach (var gun in _guns)
                {
                    if (rect.Contains(ToPixel(gun.LocalPosition, scale, origin)))
                        inside.Add(gun.Turret);
                }
            }

            OnBox?.Invoke(inside, additive);
        }
        else
        {
            OnClickGun?.Invoke(Hit(args.RelativePixelPosition), additive);
        }

        _dragStart = null;
        _dragging = false;
        args.Handle();
    }

    protected override void MouseMove(GUIMouseMoveEventArgs args)
    {
        base.MouseMove(args);
        _dragNow = args.RelativePixelPosition;

        if (_dragStart is { } start)
        {
            if (!_dragging && (_dragNow - start).Length() > 6f)
                _dragging = true;

            return;
        }

        var hit = Hit(args.RelativePixelPosition);
        if (hit == Hovered)
            return;

        Hovered = hit;
        ToolTip = null;
        if (hit is { } net)
        {
            foreach (var gun in _guns)
            {
                if (gun.Turret != net)
                    continue;

                ToolTip = $"{gun.TurretName}, {ShipAmmoVisuals.TypeText(gun.GunType)} ({gun.AmmoCount}/{gun.AmmoCapacity})";
                break;
            }
        }

        OnHoverChanged?.Invoke(hit);
    }

    protected override void MouseExited()
    {
        base.MouseExited();
        if (Hovered == null)
            return;

        Hovered = null;
        OnHoverChanged?.Invoke(null);
    }
}
