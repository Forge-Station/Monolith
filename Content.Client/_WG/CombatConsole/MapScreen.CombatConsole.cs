using Content.Client._WG.CombatConsole;
using Content.Shared.Shuttles.Systems;
using static Content.Client._WG.CombatConsole.WGInstrumentTheme;

namespace Content.Client.Shuttles.UI;

public sealed partial class MapScreen
{
    /// <summary>Separates the strategic plot, jump controls and destination register.</summary>
    public void WgRefitInstruments()
    {
        var plot = Scope("wg-console-strategic-scope", MapRadar);
        FTLBar.Visible = false;
        var progress = new WGGlassGauge("wg-gauge-ftl", () => WGGaugeReading.Number(
            _shuttleEntity == null || _state == FTLState.Invalid ? null : FTLBar.Value * 100, 0, 100, "wg-gauge-unit-percent"), true);
        var jump = Panel("wg-console-drive", Column(_wgDriveNotice, new WGGlassReadout(MapFTLState), progress, FTLBar,
            MapFTLButton, MapAutopilotButton, MapRebuildButton, MapBeaconsButton,
            // Forge-Change-Start: BioScan and cloaking controls, which were disposed with the old tree
            MapBioScanState, BioScanBar, MapBioScanButton,
            MapCloakingState, CloakingBar, MapCloakButton, MapToggleModButton));
            // Forge-Change-End
        // Forge-Change-Start: map search sits above the grid list. Scroll reports a desired height of zero, so this
        // column has to expand or the list is arranged at 0px while the search fields stay visible.
        var destinationColumn = Column(MapIffSearchBox, DestinationSearch, Scroll(HyperspaceDestinations));
        destinationColumn.VerticalExpand = true;
        destinationColumn.HorizontalExpand = true;
        var destinations = Panel("wg-console-destinations", destinationColumn, true);
        // Forge-Change-End
        // Forge-Change-Start: the Forge marker register (centre the map on a marker, autopilot to it, remove it) stays on
        // the deck. It was left in the old tree, which is disposed below, and nothing filled it any more.
        MapMarkerCountLabel.Align = Robust.Client.UserInterface.Controls.Label.AlignMode.Right;
        var markerControls = Column(MapMarkerCountLabel, MapMarkerList);
        markerControls.SeparationOverride = 4;
        var markerBank = Panel("shuttle-console-markers-label", markerControls);
        markerBank.Name = "ForgeMapMarkers";
        var side = Column(jump, markerBank, destinations);
        // Forge-Change-End
        side.MinWidth = side.MaxWidth = 260;
        side.VerticalExpand = true;
        DisposeAllChildren();
        SeparationOverride = 8;
        AddChild(plot);
        AddChild(side);
    }
}
