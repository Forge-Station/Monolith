using Content.Shared._Forge.ShipWorkshop;
using Robust.Client.GameObjects;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.Client._Forge.ShipWorkshop;

public sealed class ShipWorkshopBoundUserInterface : BoundUserInterface
{
    [Dependency] private IPrototypeManager _prototype = default!;
    [Dependency] private IResourceCache _resources = default!;
    [Dependency] private ITileDefinitionManager _tiles = default!;

    private ShipWorkshopWindow? _window;

    public ShipWorkshopBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
        IoCManager.InjectDependencies(this);
    }

    protected override void Open()
    {
        base.Open();

        var visuals = new ShipPartVisuals(_prototype, _tiles, _resources, EntMan, EntMan.System<SpriteSystem>());
        _window = new ShipWorkshopWindow(_prototype, _tiles, _resources, visuals);
        _window.OnClose += Close;
        _window.Save += design => SendMessage(new ShipWorkshopSaveMessage(design));
        _window.Delete += name => SendMessage(new ShipWorkshopDeleteMessage(name));
        _window.BuildDesign += design => SendMessage(new ShipWorkshopBuildDesignMessage(design));
        _window.BuildBlueprint += vessel => SendMessage(new ShipWorkshopBuildBlueprintMessage(vessel));
        _window.Commission += name => SendMessage(new ShipWorkshopCommissionMessage(name));
        _window.Cancel += () => SendMessage(new ShipWorkshopCancelMessage());
        _window.Store += () => SendMessage(new ShipWorkshopStoreMessage());
        _window.Retrieve += () => SendMessage(new ShipWorkshopRetrieveMessage());
        _window.Help += target => SendMessage(new ShipWorkshopHelpMessage(target));
        _window.Withdraw += () => SendMessage(new ShipWorkshopWithdrawMessage());
        _window.Refresh += () => SendMessage(new ShipWorkshopRefreshMessage());
        _window.OpenCentered();

        SendMessage(new ShipWorkshopRefreshMessage());
    }

    protected override void ReceiveMessage(BoundUserInterfaceMessage message)
    {
        base.ReceiveMessage(message);

        if (message is ShipWorkshopStateMessage state)
            _window?.SetState(state);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _window?.Dispose();
    }
}
