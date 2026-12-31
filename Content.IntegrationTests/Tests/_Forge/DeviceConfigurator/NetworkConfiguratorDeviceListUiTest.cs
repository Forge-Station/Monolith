using System.Linq;
using Content.IntegrationTests.Tests.Interaction;
using Content.Shared.DeviceConfigurator;
using Content.Shared.DeviceConfigurator.Components;
using Content.Shared.DeviceConfigurator.Systems;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Forge.DeviceConfigurator;

/// <summary>
/// The configuration window must show the devices linked to the target, not the ones buffered in the configurator.
/// </summary>
public sealed class NetworkConfiguratorDeviceListUiTest : InteractionTest
{
    [Test]
    public async Task ConfigureUiShowsLinkedDevices()
    {
        await SpawnTarget("AirAlarm");
        var configurator = await PlaceInHands("NetworkConfigurator");

        await Server.WaitPost(() =>
        {
            // The test mob has no ID card.
            SEntMan.RemoveComponent<Content.Shared.Access.Components.AccessReaderComponent>(STarget!.Value);
            var vent = SEntMan.SpawnEntity("GasVentPump", SEntMan.GetCoordinates(TargetCoords));
            SEntMan.EnsureComponent<LinkedDeviceNetworkComponent>(vent);
            SEntMan.System<DeviceListSystem>().UpdateDeviceList(STarget!.Value, new[] { vent });
#pragma warning disable RA0002
            var comp = SEntMan.GetComponent<NetworkConfiguratorComponent>(ToServer(configurator));
            comp.LinkModeActive = false;
#pragma warning restore RA0002
            SEntMan.Dirty(ToServer(configurator), comp);
        });
        await RunTicks(5);

        await Interact();
        await RunTicks(5);

        Assert.That(TryGetBui(NetworkConfiguratorUiKey.Configure, out _, configurator));
        var client = CEntMan.GetComponent<NetworkConfiguratorComponent>(ToClient(configurator));
        Assert.Multiple(() =>
        {
            Assert.That(client.NamedDevices, Is.Empty);
            Assert.That(client.ActiveListDevices, Has.Count.EqualTo(1));
        });
        AssertRows(1);

        // Clearing the target must clear the window as well.
        await ClickControl<Content.Client.NetworkConfigurator.NetworkConfiguratorConfigurationMenu>("Clear");
        await RunTicks(10);

        Assert.That(SEntMan.GetComponent<DeviceListComponent>(STarget!.Value).Devices, Is.Empty);
        AssertRows(0);
    }

    private void AssertRows(int expected)
    {
        var window = GetWindow<Content.Client.NetworkConfigurator.NetworkConfiguratorConfigurationMenu>();
        var list = GetControlFromChildren<Content.Client.NetworkConfigurator.NetworkConfiguratorDeviceList>(window, true);
        var rows = GetControlFromField<Robust.Client.UserInterface.Controls.BoxContainer>("DeviceList", list);
        Assert.That(rows.Children.Count(), Is.EqualTo(expected));
    }
}
