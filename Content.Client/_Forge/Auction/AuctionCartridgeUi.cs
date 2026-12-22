using Content.Client.UserInterface.Fragments;
using Content.Shared._Forge.Auction;
using Content.Shared.CartridgeLoader;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._Forge.Auction;

/// <summary>
/// The auction PDA program. The PDA page only shows a launcher; the auction itself opens in its own window,
/// which is too big for the PDA screen.
/// </summary>
public sealed partial class AuctionCartridgeUi : UIFragment
{
    private AuctionWindow? _window;
    private AuctionPdaNotice? _notice;
    private BoundUserInterface? _bui;
    private EntityUid? _cartridge;
    private AuctionConsoleState? _lastState;
    private bool _userClosed;

    public override Control GetUIFragmentRoot()
    {
        if (_notice == null || _notice.Disposed)
        {
            _notice = new AuctionPdaNotice(ShowWindow);
            _notice.OnDisposed += OnNoticeDisposed;
        }

        return _notice;
    }

    public override void Setup(BoundUserInterface userInterface, EntityUid? fragmentOwner)
    {
        _bui = userInterface;
        _cartridge = fragmentOwner;

        if (_userClosed)
            return;

        ShowWindow();
    }

    public override void UpdateState(BoundUserInterfaceState state)
    {
        if (state is not AuctionConsoleState auction)
            return;

        _lastState = auction;
        _window?.Panel.UpdateState(auction);
    }

    private void ShowWindow()
    {
        _userClosed = false;

        if (_window is not { Disposed: false })
        {
            _window = new AuctionWindow();
            _window.Panel.OnAction += action => _bui?.SendMessage(new CartridgeUiMessage(new AuctionCartridgeMessageEvent(action)));
            _window.OnClose += OnWindowClosed;

            if (_lastState != null)
                _window.Panel.UpdateState(_lastState);
        }

        if (!_window.IsOpen)
            _window.OpenCentered();

        _bui?.SendMessage(new CartridgeUiMessage(new AuctionCartridgeMessageEvent(new AuctionRefreshAction())));
    }

    private void OnWindowClosed()
    {
        if (_userClosed || _bui == null || _cartridge is not { } cartridge)
            return;

        _userClosed = true;
        _bui.SendMessage(new CartridgeLoaderUiMessage(
            IoCManager.Resolve<IEntityManager>().GetNetEntity(cartridge),
            CartridgeUiMessageAction.Deactivate));
    }

    private void OnNoticeDisposed()
    {
        _userClosed = false;
        var window = _window;
        _window = null;
        if (window is { IsOpen: true })
            window.Close();
    }
}

/// <summary>
/// What the PDA program page shows while the auction is open in its own window.
/// </summary>
public sealed class AuctionPdaNotice : BoxContainer
{
    public Action? OnDisposed;

    public AuctionPdaNotice(Action show)
    {
        Orientation = LayoutOrientation.Vertical;
        HorizontalExpand = true;
        VerticalExpand = true;

        AddChild(new Label
        {
            Text = Loc.GetString("forge-auction-pda-window"),
            HorizontalAlignment = HAlignment.Center,
            Align = Label.AlignMode.Center,
            Margin = new Thickness(16, 28, 16, 8),
        });

        var showButton = new Button
        {
            Text = Loc.GetString("forge-auction-pda-open"),
            HorizontalAlignment = HAlignment.Center,
            MinWidth = 180,
        };
        showButton.OnPressed += _ => show();
        AddChild(showButton);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            OnDisposed?.Invoke();
    }
}
