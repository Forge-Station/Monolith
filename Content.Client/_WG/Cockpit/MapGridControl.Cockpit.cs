using System.Numerics;
using Content.Client._WG.Cockpit;
using Robust.Client.Input;
using Robust.Client.UserInterface;
using Robust.Shared.Timing;
using Robust.Shared.Map;

namespace Content.Client.UserInterface.Controls;

public partial class MapGridControl
{
    [Dependency] private IInputManager _wgCockpitInput = default!;

    private bool _wgCockpitPanDown;
    private bool _wgCockpitPanning;
    private Vector2? _wgCockpitMouse;

    /// <summary>Uses shared cockpit panning and compact map annotations.</summary>
    public bool WgCockpitControls { get; private set; }

    /// <summary>Enables right-mouse panning until the borrowed map returns to its console.</summary>
    public void WgCockpitInteraction(WGCockpitLease lease)
    {
        var enabled = WgCockpitControls;
        WgCockpitControls = true;
        _draggin = false;
        WgEndCockpitPan();
        lease.Remember(() =>
        {
            WgCockpitControls = enabled;
            _draggin = false;
            WgEndCockpitPan();
        });
    }

    protected override void EnteredTree()
    {
        base.EnteredTree();
        _wgCockpitInput.FirstChanceOnKeyEvent += WgCockpitPanKey;
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);
        WgUpdateCockpitPan(_wgCockpitInput.MouseScreenPosition, DisplayManager.IsFocused);
    }

    protected override void VisibilityChanged(bool newVisible)
    {
        base.VisibilityChanged(newVisible);
        if (WgCockpitControls)
            WgEndCockpitPan();
    }

    protected override void ExitedTree()
    {
        _wgCockpitInput.FirstChanceOnKeyEvent -= WgCockpitPanKey;
        base.ExitedTree();
        if (WgCockpitControls)
            WgEndCockpitPan();
    }

    private void WgCockpitPanKey(KeyEventArgs args, KeyEventType type) =>
        WgCockpitPanKey(args, type, _wgCockpitInput.MouseScreenPosition);

    /// <summary>Captures only a fresh right-button press on this plot before context menus can open.</summary>
    private void WgCockpitPanKey(KeyEventArgs args, KeyEventType type, ScreenCoordinates mouse)
    {
        if (args.Key != Keyboard.Key.MouseRight)
            return;
        if (_wgCockpitPanDown)
        {
            args.Handle();
            if (type == KeyEventType.Up)
                WgEndCockpitPan();
            return;
        }
        if (args.Handled || type != KeyEventType.Down || args.IsRepeat || !WgCockpitControls ||
            !VisibleInTree || !DisplayManager.IsFocused || !mouse.IsValid || args.Shift || args.Control || args.Alt ||
            UserInterfaceManager.MouseGetControl(mouse) != this)
            return;
        args.Handle();
        _wgCockpitPanDown = _wgCockpitPanning = true;
        _wgCockpitMouse = mouse.Position;
    }

    private void WgUpdateCockpitPan(ScreenCoordinates mouse, bool focused)
    {
        if (!WgCockpitControls)
            return;
        if (!VisibleInTree || !focused || !_wgCockpitPanDown)
        {
            WgEndCockpitPan();
            return;
        }

        if (!_wgCockpitPanning)
            return;
        if (!mouse.IsValid || mouse.Window != Window?.Id || MinimapScale <= 0f)
        {
            _wgCockpitMouse = null;
            return;
        }

        if (_wgCockpitMouse is { } last)
        {
            var delta = mouse.Position - last;
            if (delta != Vector2.Zero)
            {
                Recentering = false;
                Offset -= new Vector2(delta.X, -delta.Y) / MinimapScale;
                WgCockpitPanMoved();
            }
        }
        _wgCockpitMouse = mouse.Position;
    }

    /// <summary>Updates map-specific tracking after a right-mouse pan.</summary>
    protected virtual void WgCockpitPanMoved()
    {
    }

    private void WgEndCockpitPan()
    {
        _wgCockpitPanDown = false;
        _wgCockpitPanning = false;
        _wgCockpitMouse = null;
    }
}
