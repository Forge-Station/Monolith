using Content.Client._WG.Stylesheets;

namespace Content.Client._Forge.NewYear;

/// <summary>
/// The New Year UI skin: night-blue glass, candle gold, fir green and Santa red. Choosing it in the options also
/// turns on the garland, the snow and the greeting of the lobby. The lobby art stays as it is.
/// </summary>
public static class ForgeNewYearSkin
{
    public const string Id = "ForgeNewYear";
    public const string TextureRoot = "/Textures/_Forge/Interface/NewYear/";

    // Spelled out rather than taken from WolfgateSkins: that class lists this skin, so reading it here would make the
    // two static initialisers depend on each other.
    private static readonly string[] Display =
    {
        "/Fonts/Iceberg/Iceberg-Regular.ttf",
        "/Fonts/Tektur/Tektur-Regular.ttf",
        "/Fonts/NotoSans/NotoSans-Bold.ttf",
        "/Fonts/NotoSans/NotoSansSymbols-Bold.ttf",
        "/Fonts/NotoSans/NotoSansSymbols2-Regular.ttf",
        "/Fonts/NotoSans/NotoSansSC-Regular.ttf",
    };

    private static readonly string[] Mono =
    {
        "/Fonts/RobotoMono/RobotoMono-Bold.ttf",
        "/Fonts/NotoSans/NotoSansSymbols-Regular.ttf",
        "/Fonts/NotoSans/NotoSansSC-Regular.ttf",
    };

    public static readonly WolfgateSkin Skin = new()
    {
        Id = Id,
        Name = "forge-ui-style-new-year",
        TexturePath = TextureRoot + "Style/",
        HudTheme = "WGTheme",
        DisplayFonts = Display,
        MenuFonts = Display,
        MonoFonts = Mono,

        Accent = Color.FromHex("#FFD27A"),
        AccentDim = Color.FromHex("#B8893C"),
        Text = Color.FromHex("#F4F1E8"),
        TextMuted = Color.FromHex("#A3B4C6"),
        TextDisabled = Color.FromHex("#A3B4C680"),
        Ink = Color.FromHex("#0A0F1A"),
        Glass = Color.FromHex("#0E1624"),
        GlassRaised = Color.FromHex("#142033"),
        GlassLight = Color.FromHex("#1D2D45"),
        Edge = Color.FromHex("#34496A"),
        EdgeSoft = Color.FromHex("#283A55"),
        EdgeLight = Color.FromHex("#6484AC"),
        Good = Color.FromHex("#4FC98A"),
        Caution = Color.FromHex("#FFB547"),
        Danger = Color.FromHex("#E5484D"),

        ButtonDefault = Color.FromHex("#1A3A34"),
        ButtonHovered = Color.FromHex("#27594C"),
        ButtonPressed = Color.FromHex("#7A5A20"),
        ButtonDisabled = Color.FromHex("#111A24"),
        ButtonCautionDefault = Color.FromHex("#8A1F2B"),
        ButtonCautionHovered = Color.FromHex("#B52C3A"),
        ButtonCautionPressed = Color.FromHex("#54131B"),
        ButtonCautionDisabled = Color.FromHex("#3A1418"),
        ButtonGoodDefault = Color.FromHex("#1C7A4E"),
        ButtonGoodHovered = Color.FromHex("#269A64"),
        ButtonGoodDisabled = Color.FromHex("#10462D"),
        ButtonDangerDefault = Color.FromHex("#C8343F"),
        ButtonDangerHovered = Color.FromHex("#E4525C"),
        TopButtonDefault = Color.FromHex("#142033"),
        ContextDefault = Color.FromHex("#0E162440"),
        ContextHovered = Color.FromHex("#27594C"),
        ContextPressed = Color.FromHex("#3A7564"),
        ChatBackground = Color.FromHex("#0B1220E0"),
        Selection = Color.FromHex("#6A4E1E"),
    };
}
