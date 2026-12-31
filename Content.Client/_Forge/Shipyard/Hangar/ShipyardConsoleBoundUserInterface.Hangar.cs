using System.IO;
using System.IO.Compression;
using Content.Shared._Forge.Shipyard.Hangar;
using Content.Shared._NF.Shipyard.BUI;
using Robust.Client.UserInterface;

namespace Content.Client._NF.Shipyard.BUI;

/// <summary>
/// Forge: account hangar wiring of the shipyard console window.
/// </summary>
public sealed partial class ShipyardConsoleBoundUserInterface
{
    private bool _hangarExporting;
    private string? _hangarDeedTitle;

    /// <summary>
    /// Hooks the hangar panel up and asks the server for the player's hangar.
    /// </summary>
    private void OpenHangar()
    {
        if (_menu == null)
            return;

        _menu.HangarPanel.OnStore += () => SendMessage(new ShipyardHangarStoreMessage());
        _menu.HangarPanel.OnRetrieve += id => SendMessage(new ShipyardHangarRetrieveMessage(id));
        _menu.HangarPanel.OnExport += id => SendMessage(new ShipyardHangarExportMessage(id));
        _menu.HangarPanel.OnCompanyStore += (hull, name) => SendMessage(new ShipyardCompanyHangarStoreMessage(hull, name));
        _menu.HangarPanel.OnCompanyRetrieve += id => SendMessage(new ShipyardCompanyHangarRetrieveMessage(id));
        _menu.HangarPanel.OnRefresh += () => SendMessage(new ShipyardHangarRefreshMessage());
        SendMessage(new ShipyardHangarRefreshMessage());
    }

    private void UpdateHangarState(ShipyardConsoleInterfaceState state)
    {
        _menu?.HangarPanel.SetDeedPresent(state.ShipDeedTitle != null);

        // The storing fee is for the inserted deed's vessel, so a different card needs a fresh quote.
        if (state.ShipDeedTitle != _hangarDeedTitle)
        {
            _hangarDeedTitle = state.ShipDeedTitle;
            SendMessage(new ShipyardHangarRefreshMessage());
        }
    }

    protected override void ReceiveMessage(BoundUserInterfaceMessage message)
    {
        base.ReceiveMessage(message);

        switch (message)
        {
            case ShipyardHangarStateMessage state:
                _menu?.HangarPanel.UpdateHangar(state);
                break;
            case ShipyardHangarExportDataMessage data:
                SaveHangarExport(data);
                break;
        }
    }

    private async void SaveHangarExport(ShipyardHangarExportDataMessage data)
    {
        if (_hangarExporting)
            return;

        _hangarExporting = true;
        _menu?.HangarPanel.SetExporting(true);
        try
        {
            var dialogs = IoCManager.Resolve<IFileDialogManager>();
            var file = await dialogs.SaveFile(new FileDialogFilters(new FileDialogFilters.Group("yml")));
            if (file == null)
                return;

            await using var output = file.Value.fileStream;
            using var input = new MemoryStream(data.CompressedYaml);
            await using var deflate = new DeflateStream(input, CompressionMode.Decompress);
            await deflate.CopyToAsync(output);
        }
        catch (Exception e)
        {
            IoCManager.Resolve<ILogManager>().GetSawmill("shipyard.hangar").Error($"Failed to save hangar vessel {data.VesselName}: {e}");
        }
        finally
        {
            _hangarExporting = false;
            _menu?.HangarPanel.SetExporting(false);
        }
    }
}
