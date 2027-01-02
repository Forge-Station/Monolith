using Content.Shared._WG.Drydock;
using Robust.Client.UserInterface;

namespace Content.Client._WG.Drydock;

/// <summary>
/// Client UI for the drydock berth console.
/// </summary>
public sealed class WGDrydockConsoleBoundUserInterface : BoundUserInterface
{
    [ViewVariables]
    private WGDrydockConsoleWindow? _window;

    public WGDrydockConsoleBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<WGDrydockConsoleWindow>();
        _window.OnRepairPressed += OnRepairPressed;
        _window.OnBreakPressed += () => SendMessage(new WGDrydockBreakMessage());
        _window.OnCleanDriftPressed += () => SendMessage(new WGDrydockCleanDriftMessage());
        _window.OnUpgradePressed += OnUpgradePressed;
        _window.OnCancelBookingPressed += OnCancelBookingPressed;
        _window.OnBerthLightsPressed += OnBerthLightsPressed;
    }

    private void OnBerthLightsPressed()
    {
        SendMessage(new WGDrydockToggleBerthLightsMessage());
    }

    private void OnRepairPressed()
    {
        SendMessage(new WGDrydockRepairMessage());
    }

    private void OnUpgradePressed(string upgrade)
    {
        SendMessage(new WGDrydockUpgradeMessage(upgrade));
    }

    private void OnCancelBookingPressed()
    {
        SendMessage(new WGDrydockCancelBookingMessage());
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is not WGDrydockConsoleState castState)
            return;

        _window?.UpdateState(castState);
    }
}
