using Content.Client._Forge.NewYear;
using Content.Client._WF.Stylesheets;
using Content.Shared._WF.CCVar;
using Robust.Shared.Configuration;

namespace Content.Client._Forge.UserInterface;

/// <summary>
/// Colours of the character editor's flat panels: the Jobs tab and every tab styled after it. Each UI skin has its
/// own set, so switching between Futurist and Retro still changes the look.
/// </summary>
public sealed record ForgePanelPalette(
    Color Panel,
    Color Cell,
    Color CellHover,
    Color Bar,
    Color Border,
    Color Accent,
    Color AccentFill,
    Color Danger,
    Color Caution,
    Color Muted)
{
    /// <summary>Dark panels with a teal accent.</summary>
    public static readonly ForgePanelPalette Futurist = new(
        Panel: Color.FromHex("#0b1417"),
        Cell: Color.FromHex("#10191c"),
        CellHover: Color.FromHex("#16262a"),
        Bar: Color.FromHex("#1b2a2f"),
        Border: Color.FromHex("#1f3237"),
        Accent: Color.FromHex("#4fd1c5"),
        AccentFill: Color.FromHex("#17403f"),
        Danger: Color.FromHex("#d1495b"),
        Caution: Color.FromHex("#e0b04a"),
        Muted: Color.FromHex("#7d9298"));

    /// <summary>Charcoal panels with an amber accent, after <see cref="WolfgateSkins.Retro"/>.</summary>
    public static readonly ForgePanelPalette Retro = new(
        Panel: Color.FromHex("#171613"),
        Cell: Color.FromHex("#1f1e1a"),
        CellHover: Color.FromHex("#2e2c27"),
        Bar: Color.FromHex("#2a2822"),
        Border: Color.FromHex("#39362d"),
        Accent: Color.FromHex("#f2a54a"),
        AccentFill: Color.FromHex("#4a3618"),
        Danger: Color.FromHex("#e0645a"),
        Caution: Color.FromHex("#f2c14e"),
        Muted: Color.FromHex("#a39e8c"));

    /// <summary>Night-blue panels with a gold accent, after <see cref="ForgeNewYearSkin.Skin"/>.</summary>
    public static readonly ForgePanelPalette NewYear = new(
        Panel: Color.FromHex("#0c1420"),
        Cell: Color.FromHex("#121c2c"),
        CellHover: Color.FromHex("#1b2a40"),
        Bar: Color.FromHex("#1d2d45"),
        Border: Color.FromHex("#283a55"),
        Accent: Color.FromHex("#ffd27a"),
        AccentFill: Color.FromHex("#1f4a3c"),
        Danger: Color.FromHex("#e5484d"),
        Caution: Color.FromHex("#ffb547"),
        Muted: Color.FromHex("#a3b4c6"));

    public static ForgePanelPalette For(WolfgateSkin skin)
    {
        if (skin.Id == ForgeNewYearSkin.Id)
            return NewYear;

        return skin.Id == WolfgateSkins.Retro.Id ? Retro : Futurist;
    }

    /// <summary>The palette of the skin the player has picked, for colours set from code.</summary>
    public static ForgePanelPalette Current =>
        For(WolfgateSkins.Get(IoCManager.Resolve<IConfigurationManager>().GetCVar(WolfgateCVars.UiStyle)));
}
