using System.Numerics;
using Content.Client._WG.CombatConsole;

namespace Content.Client.UserInterface.Controls;

public partial class MapGridControl
{
    /// <summary>Fits the radar and its input transform to a resizable console instrument viewport.</summary>
    public bool WgFitInstrument { get; set; }

    /// <summary>Forge-Change: a fitted scope uses the console glass, so opening the helm is not a black flash.</summary>
    protected Color RadarBackingColor => WgFitInstrument ? WGInstrumentTheme.Skin.Glass : BackingColor;

    /// <summary>Visible world extents at the current plotting scale, independent of sensor and IFF range.</summary>
    private Vector2 WgViewportHalfExtents => MinimapScale > 0f
        ? new Vector2(PixelWidth, PixelHeight) / (2f * MinimapScale)
        : Vector2.Zero;
}
