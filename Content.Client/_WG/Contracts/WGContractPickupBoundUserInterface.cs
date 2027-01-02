using Content.Client.UserInterface.Controls;
using Content.Shared._WG.Contracts;
using Robust.Client.UserInterface;

namespace Content.Client._WG.Contracts;

/// <summary>The contract pickup console's window. Its state comes as a message to this viewer alone.</summary>
public sealed class WGContractPickupBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    [ViewVariables]
    private WGContractPickupWindow? _window;

    protected override void Open()
    {
        base.Open();
        _window = this.CreateWindow<WGContractPickupWindow>();
        _window.SetInfoFromEntity(EntMan, Owner);
        _window.OnClaim += id => SendMessage(new WGContractPickupClaimMessage(id));
        SendMessage(new WGContractPickupRefreshMessage());
    }

    protected override void ReceiveMessage(BoundUserInterfaceMessage message)
    {
        base.ReceiveMessage(message);
        if (message is WGContractPickupStateMessage state)
            _window?.UpdateState(state.State);
    }
}
