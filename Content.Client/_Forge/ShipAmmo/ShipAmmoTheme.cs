using Content.Client._WF.Stylesheets;
using Content.Shared._WF.CCVar;
using Robust.Shared.Configuration;
using Robust.Shared.IoC;
using Robust.Shared.Maths;

namespace Content.Client._Forge.ShipAmmo;

/// <summary>
/// Colours of the ammo windows, taken from the interface style the player picked (Futurist or Retro),
/// so the panels sit in the same palette as the rest of the UI. Read when a window is built.
/// </summary>
internal static class ShipAmmoTheme
{
    public static WolfgateSkin Skin => WolfgateSkins.Get(IoCManager.Resolve<IConfigurationManager>().GetCVar(WolfgateCVars.UiStyle));

    public static bool IsRetro => Skin.Id == WolfgateSkins.Retro.Id;

    public static Color Panel => Skin.Glass;
    public static Color Border => Skin.Edge;
    public static Color Accent => Skin.Accent;
    public static Color Dim => Skin.TextMuted;
    public static Color Text => Skin.Text;
    public static Color MapBackground => Skin.Ink;
    public static Color MapTile => Skin.GlassLight;
    public static Color MapDeck => Skin.GlassRaised;
    public static Color SelectedRow => Skin.Selection;
    public static Color HoverRow => Skin.GlassRaised;
    public static Color Warn => IsRetro ? Skin.Caution : Color.FromHex("#e8964f");
}
