using Content.Shared._Forge.Auction;
using Content.Shared.CartridgeLoader;
using Content.Shared.PDA;

namespace Content.Server._Forge.Auction;

public sealed partial class AuctionSystem
{
    private void InitializeCartridge()
    {
        SubscribeLocalEvent<AuctionCartridgeComponent, CartridgeUiReadyEvent>(OnCartridgeUiReady);
        SubscribeLocalEvent<AuctionCartridgeComponent, CartridgeMessageEvent>(OnCartridgeMessage);
    }

    private void OnCartridgeUiReady(EntityUid uid, AuctionCartridgeComponent comp, CartridgeUiReadyEvent args)
    {
        if (TryGetLoaderUser(args.Loader, out var user))
            _cartridgeLoader.UpdateCartridgeUiState(args.Loader, BuildState(user, null));
    }

    private void OnCartridgeMessage(EntityUid uid, AuctionCartridgeComponent comp, CartridgeMessageEvent args)
    {
        if (args is not AuctionCartridgeMessageEvent message)
            return;

        if (!_player.TryGetSessionByEntity(args.Actor, out var session))
            return;

        HandleAction(new AuctionContext(args.Actor, session, null), message.Action);
    }

    /// <summary>
    /// Sends fresh state to every PDA that has the auction program open.
    /// </summary>
    private void UpdateAllCartridgeUis()
    {
        var query = EntityQueryEnumerator<AuctionCartridgeComponent, CartridgeComponent>();
        while (query.MoveNext(out var uid, out _, out var cartridge))
        {
            if (cartridge.LoaderUid is not { } loader
                || !TryComp<CartridgeLoaderComponent>(loader, out var loaderComp)
                || loaderComp.ActiveProgram != uid
                || !_ui.IsUiOpen(loader, loaderComp.UiKey))
            {
                continue;
            }

            if (TryGetLoaderUser(loader, out var user))
                _cartridgeLoader.UpdateCartridgeUiState(loader, BuildState(user, null), loader: loaderComp);
        }
    }

    private bool TryGetLoaderUser(EntityUid loader, out EntityUid user)
    {
        user = default;
        if (TryComp<CartridgeLoaderComponent>(loader, out var loaderComp))
        {
            foreach (var actor in _ui.GetActors(loader, loaderComp.UiKey))
            {
                user = actor;
                return true;
            }
        }

        if (TryComp<PdaComponent>(loader, out var pda) && pda.PdaOwner is { } owner && Exists(owner))
        {
            user = owner;
            return true;
        }

        return false;
    }
}
