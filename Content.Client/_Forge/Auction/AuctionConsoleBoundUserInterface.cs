using Content.Shared._Forge.Auction;
using JetBrains.Annotations;

namespace Content.Client._Forge.Auction;

[UsedImplicitly]
public sealed class AuctionConsoleBoundUserInterface : BoundUserInterface
{
    [ViewVariables]
    private AuctionWindow? _window;

    public AuctionConsoleBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();

        _window = new AuctionWindow();
        _window.OnClose += Close;
        _window.Panel.OnAction += action => SendMessage(new AuctionActionMessage(action));
        _window.OpenCentered();
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is AuctionConsoleState auction)
            _window?.Panel.UpdateState(auction);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
            _window?.Dispose();
    }
}
