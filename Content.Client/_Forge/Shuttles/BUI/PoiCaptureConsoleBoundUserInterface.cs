using Content.Client._Forge.Shuttles.UI;
using Content.Shared._WF.ShipAccess;
using Content.Shared.Shuttles.BUIStates;
using Content.Shared.Shuttles.Events;
using JetBrains.Annotations;
using Robust.Client.GameObjects;
using Robust.Client.UserInterface;

namespace Content.Client._Forge.Shuttles.BUI;

[UsedImplicitly]
public sealed class PoiCaptureConsoleBoundUserInterface : BoundUserInterface
{
    [ViewVariables]
    private PoiCaptureConsoleWindow? _window;

    public PoiCaptureConsoleBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindowCenteredLeft<PoiCaptureConsoleWindow>();
        _window.CaptureStart += () => SendMessage(new PoiCaptureStartMessage());
        _window.CaptureInterrupt += () => SendMessage(new PoiCaptureInterruptMessage());
        _window.TransferOwnership += companyId =>
        {
            SendMessage(new PoiCaptureTransferOwnershipMessage
            {
                CompanyId = companyId,
            });
        };

        // Forge: the Access tab speaks the shuttle console's ship access messages on this console's key.
        var access = _window.Access;
        access.ModeChanged += mode => SendMessage(new WFShipAccessSetModeMessage(mode));
        access.LockedChanged += locked => SendMessage(new WFShipAccessSetLockedMessage(locked));
        access.AddRequested += target => SendMessage(new WFShipAccessAddPlayerMessage(target));
        access.RemoveRequested += key => SendMessage(new WFShipAccessRemoveMessage(key));
        access.BuilderChanged += (key, builder) => SendMessage(new WFShipAccessSetBuilderMessage(key, builder));
        access.DoorRuleChanged += (door, rule) => SendMessage(new WFShipAccessSetDoorRuleMessage(door, rule));
        access.AllDoorRulesChanged += rule => SendMessage(new WFShipAccessSetAllDoorRulesMessage(rule));
        access.DoorPlayerChanged += (door, key, listed) => SendMessage(new WFShipAccessSetDoorPlayerMessage(door, key, listed));
        access.CodesRequested += () => SendMessage(new WFShipAccessRequestCodesMessage());
        access.ShipCodeChanged += code => SendMessage(new WFShipAccessSetShipCodeMessage(code));
        access.DoorCodeChanged += (door, code) => SendMessage(new WFShipAccessSetDoorCodeMessage(door, code));

        _window.SetConsole(Owner, EntMan.GetComponentOrNull<TransformComponent>(Owner)?.GridUid);
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is not PoiCaptureConsoleBoundUserInterfaceState bState)
            return;

        _window?.UpdateState(bState);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _window?.Close();
            _window = null;
        }
    }
}
