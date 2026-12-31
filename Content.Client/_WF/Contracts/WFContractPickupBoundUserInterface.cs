using Content.Client.UserInterface.Controls;
using Content.Shared._WF.Contracts;
using Robust.Client.UserInterface;

namespace Content.Client._WF.Contracts;

/// <summary>The contract pickup console's window. Its state comes as a message to this viewer alone.</summary>
public sealed class WFContractPickupBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    [ViewVariables]
    private WFContractPickupWindow? _window;

    protected override void Open()
    {
        base.Open();
        _window = this.CreateWindow<WFContractPickupWindow>();
        _window.SetInfoFromEntity(EntMan, Owner);
        _window.OnClaim += id => SendMessage(new WFContractPickupClaimMessage(id));
        SendMessage(new WFContractPickupRefreshMessage());
    }

    protected override void ReceiveMessage(BoundUserInterfaceMessage message)
    {
        base.ReceiveMessage(message);
        if (message is WFContractPickupStateMessage state)
            _window?.UpdateState(state.State);
    }
}
