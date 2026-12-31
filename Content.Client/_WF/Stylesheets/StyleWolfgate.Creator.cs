using Content.Client._Forge.UserInterface; // Forge-Change: creator drawn like its Jobs tab
using Content.Client._WF.Humanoid;
using Content.Client._WF.UserInterface.Controls;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using static Robust.Client.UserInterface.StylesheetHelpers;

namespace Content.Client._WF.Stylesheets;

public sealed partial class StyleWolfgate
{
    public const string StyleClassCreatorCard = "CreatorCard";
    public const string StyleClassCreatorPreview = "CreatorPreview";
    public const string StyleClassCreatorHeading = "CreatorHeading";
    public const string StyleClassCreatorFieldLabel = "CreatorFieldLabel";
    public const string StyleClassCreatorWarning = "CreatorWarning";
    public const string StyleClassCreatorTabs = "CreatorTabs";
    public const string StyleClassCreatorPrimary = "CreatorPrimary";
    public const string StyleClassCreatorToggle = "CreatorToggle";
    public const string StyleClassCreatorSlot = "CreatorSlot";
    public const string StyleClassLinkButton = "LinkButton";
    public const string StyleClassCreatorBackdrop = "CreatorBackdrop";

    /// <summary>Bordered inset for a text field, so an editor reads as a box rather than loose text.</summary>
    public const string StyleClassCreatorInset = "CreatorInset";

    /// <summary>Translucent panel grouping a set of species cards.</summary>
    public const string StyleClassCreatorGroup = "CreatorGroup";

    /// <summary>Card title: the heading font at card scale, keeping the accent colour.</summary>
    public const string StyleClassCreatorCardTitle = "CreatorCardTitle";

    public const string StyleClassCreatorIconButton = "CreatorIconButton";
    public const string StyleClassCreatorIcon = "CreatorIcon";
    public const string StyleClassCreatorIconDisabled = "CreatorIconDisabled";

    /// <summary>Sex selector glyphs. The texture comes from the skin, the tint from the on/off class.</summary>
    public const string StyleClassSexIconMale = "SexIconMale";
    public const string StyleClassSexIconFemale = "SexIconFemale";
    public const string StyleClassSexIconNone = "SexIconNone";
    public const string StyleClassSexIconOn = "SexIconOn";
    public const string StyleClassSexIconOff = "SexIconOff";

    /// <summary>Rules for the character creator: cards, headings, tabs, primary/toggle/link buttons, slot cards and swatches.</summary>
    private StyleRule[] CreatorRules()
    {
        // Forge-Change-Start: cards and tabs look like the Jobs tab, in the palette of the skin
        var palette = ForgePanelPalette.For(_skin);

        var card = FramedBox(palette.Panel, palette.Border);
        card.SetContentMarginOverride(StyleBox.Margin.All, 12);

        var preview = FramedBox(palette.Panel, palette.Border);

        var tabActive = FramedBox(palette.AccentFill, palette.Accent);
        tabActive.SetContentMarginOverride(StyleBox.Margin.Horizontal, 14);
        tabActive.SetContentMarginOverride(StyleBox.Margin.Vertical, 4);
        var tabInactive = FramedBox(palette.Cell, palette.Border);
        tabInactive.SetContentMarginOverride(StyleBox.Margin.Horizontal, 14);
        tabInactive.SetContentMarginOverride(StyleBox.Margin.Vertical, 4);
        // Forge-Change-End

        var linkBox = new StyleBoxFlat { BackgroundColor = Color.White.WithAlpha(0.16f) };
        linkBox.SetContentMarginOverride(StyleBox.Margin.Horizontal, 6);
        linkBox.SetContentMarginOverride(StyleBox.Margin.Vertical, 2);

        // Forge-Change-Start: slot cards and tiles are the cut cells of the Jobs tab
        var cell = CutBox(palette.Cell, palette.Border);
        var cellHover = CutBox(palette.CellHover, palette.Border);
        var cellPicked = CutBox(palette.AccentFill, palette.Accent);
        var cellOff = CutBox(palette.Panel, palette.Border);
        // Forge-Change-End

        var swatchBox = new StyleBoxFlat { BackgroundColor = Color.White };

        // Forge-Change-Start: inset fields and species groups use the same flat panels
        var insetBox = FramedBox(palette.Cell, palette.Border);
        insetBox.SetContentMarginOverride(StyleBox.Margin.All, 4);

        var groupBox = FramedBox(palette.Panel, palette.Border);
        groupBox.SetContentMarginOverride(StyleBox.Margin.All, 10);
        // Forge-Change-End

        return new StyleRule[]
        {
            Element<PanelContainer>().Class(StyleClassCreatorBackdrop)
                .Prop(PanelContainer.StylePropertyPanel, Flat(Ink.WithAlpha(0.94f))),
            Element<PanelContainer>().Class(StyleClassCreatorCard)
                .Prop(PanelContainer.StylePropertyPanel, card),
            Element<PanelContainer>().Class(StyleClassCreatorPreview)
                .Prop(PanelContainer.StylePropertyPanel, preview),
            Element<Label>().Class(StyleClassCreatorHeading)
                .Prop(Label.StylePropertyFont, Display(16))
                .Prop(Label.StylePropertyFontColor, palette.Accent), // Forge-Change
            Element<Label>().Class(StyleClassCreatorFieldLabel)
                .Prop(Label.StylePropertyFontColor, palette.Muted), // Forge-Change
            Element<RichTextLabel>().Class(StyleClassCreatorWarning)
                .Prop(Label.StylePropertyFont, _resCache.NotoStack(size: 10)),
            Element<TabContainer>().Class(StyleClassCreatorTabs)
                .Prop("font", Display(15))
                .Prop("tab-font-color", Text)
                .Prop(TabContainer.StylePropertyTabFontColorInactive, TextMuted)
                .Prop(TabContainer.StylePropertyTabStyleBox, tabActive)
                .Prop(TabContainer.StylePropertyTabStyleBoxInactive, tabInactive),

            // Primary action (save): good-green with a display label
            Element<Button>().Class(StyleClassCreatorPrimary).Pseudo(ContainerButton.StylePseudoClassNormal)
                .Prop(Control.StylePropertyModulateSelf, ButtonGoodDefault),
            Element<Button>().Class(StyleClassCreatorPrimary).Pseudo(ContainerButton.StylePseudoClassHover)
                .Prop(Control.StylePropertyModulateSelf, ButtonGoodHovered),
            Element<Button>().Class(StyleClassCreatorPrimary).Pseudo(ContainerButton.StylePseudoClassDisabled)
                .Prop(Control.StylePropertyModulateSelf, ButtonGoodDisabled),
            Child().Parent(Element<Button>().Class(StyleClassCreatorPrimary)).Child(Element<Label>())
                .Prop(Label.StylePropertyFont, Display(16)),

            // Toggle: lit accent when on
            Element<Button>().Class(StyleClassCreatorToggle).Pseudo(ContainerButton.StylePseudoClassPressed)
                .Prop(Control.StylePropertyModulateSelf, palette.AccentFill), // Forge-Change
            Child().Parent(Element<Button>().Class(StyleClassCreatorToggle).Pseudo(ContainerButton.StylePseudoClassPressed)).Child(Element<Label>())
                .Prop(Label.StylePropertyFontColor, Text),

            // Link-style buttons
            Element<Button>().Class(StyleClassLinkButton)
                .Prop(ContainerButton.StylePropertyStyleBox, linkBox),
            Element<Button>().Class(StyleClassLinkButton).Pseudo(ContainerButton.StylePseudoClassNormal)
                .Prop(Control.StylePropertyModulateSelf, Color.Transparent),
            Element<Button>().Class(StyleClassLinkButton).Pseudo(ContainerButton.StylePseudoClassHover)
                .Prop(Control.StylePropertyModulateSelf, Accent),
            Element<Button>().Class(StyleClassLinkButton).Pseudo(ContainerButton.StylePseudoClassPressed)
                .Prop(Control.StylePropertyModulateSelf, AccentDim),
            Element<Button>().Class(StyleClassLinkButton).Pseudo(ContainerButton.StylePseudoClassDisabled)
                .Prop(Control.StylePropertyModulateSelf, Color.Transparent),
            Child().Parent(Element<Button>().Class(StyleClassLinkButton)).Child(Element<Label>())
                .Prop(Label.StylePropertyFontColor, TextMuted),
            Child().Parent(Element<Button>().Class(StyleClassLinkButton).Pseudo(ContainerButton.StylePseudoClassHover)).Child(Element<Label>())
                .Prop(Label.StylePropertyFontColor, Accent),

            // Character slot cards and marking tiles
            // Forge-Change: a style box per state instead of one tinted texture, so the border can light up too
            Element<ContainerButton>().Class(StyleClassCreatorSlot).Pseudo(ContainerButton.StylePseudoClassNormal)
                .Prop(ContainerButton.StylePropertyStyleBox, cell)
                .Prop(Control.StylePropertyModulateSelf, Color.White),
            Element<ContainerButton>().Class(StyleClassCreatorSlot).Pseudo(ContainerButton.StylePseudoClassHover)
                .Prop(ContainerButton.StylePropertyStyleBox, cellHover)
                .Prop(Control.StylePropertyModulateSelf, Color.White),
            Element<ContainerButton>().Class(StyleClassCreatorSlot).Pseudo(ContainerButton.StylePseudoClassPressed)
                .Prop(ContainerButton.StylePropertyStyleBox, cellPicked)
                .Prop(Control.StylePropertyModulateSelf, Color.White),
            Element<ContainerButton>().Class(StyleClassCreatorSlot).Pseudo(ContainerButton.StylePseudoClassDisabled)
                .Prop(ContainerButton.StylePropertyStyleBox, cellOff)
                .Prop(Control.StylePropertyModulateSelf, Color.White),
            Element<ContainerButton>().Class(WolfgateMarkingTile.StyleClassTile).Pseudo(ContainerButton.StylePseudoClassNormal)
                .Prop(ContainerButton.StylePropertyStyleBox, cell)
                .Prop(Control.StylePropertyModulateSelf, Color.White),
            Element<ContainerButton>().Class(WolfgateMarkingTile.StyleClassTile).Pseudo(ContainerButton.StylePseudoClassHover)
                .Prop(ContainerButton.StylePropertyStyleBox, cellHover)
                .Prop(Control.StylePropertyModulateSelf, Color.White),
            Element<ContainerButton>().Class(WolfgateMarkingTile.StyleClassTile).Pseudo(ContainerButton.StylePseudoClassPressed)
                .Prop(ContainerButton.StylePropertyStyleBox, cellPicked)
                .Prop(Control.StylePropertyModulateSelf, Color.White),
            Element<ContainerButton>().Class(WolfgateMarkingTile.StyleClassTile).Pseudo(ContainerButton.StylePseudoClassDisabled)
                .Prop(ContainerButton.StylePropertyStyleBox, cellOff)
                .Prop(Control.StylePropertyModulateSelf, Color.White),
            new StyleRule(new SelectorChild(
                    new SelectorChild(
                        new SelectorElement(typeof(ContainerButton), new[] { WolfgateMarkingTile.StyleClassTile }, null, new[] { ContainerButton.StylePseudoClassPressed }),
                        new SelectorElement(typeof(BoxContainer), null, null, null)),
                    new SelectorElement(typeof(Label), null, null, null)),
                new[] { new StyleProperty(Label.StylePropertyFontColor, Text) }),

            Element<PanelContainer>().Class(StyleClassCreatorInset)
                .Prop(PanelContainer.StylePropertyPanel, insetBox),
            Element<PanelContainer>().Class(StyleClassCreatorGroup)
                .Prop(PanelContainer.StylePropertyPanel, groupBox),
            Element<Label>().Class(StyleClassCreatorCardTitle)
                .Prop(Label.StylePropertyFont, Display(13))
                .Prop(Label.StylePropertyFontColor, palette.Accent), // Forge-Change

            // Sex selector glyphs: texture per sex, tint per selection state. A child TextureRect does not
            // inherit the button's pressed modulate, so the selector swaps the on/off class in code.
            Element<TextureRect>().Class(StyleClassSexIconMale)
                .Prop(TextureRect.StylePropertyTexture, Tex("sex_male.png")),
            Element<TextureRect>().Class(StyleClassSexIconFemale)
                .Prop(TextureRect.StylePropertyTexture, Tex("sex_female.png")),
            Element<TextureRect>().Class(StyleClassSexIconNone)
                .Prop(TextureRect.StylePropertyTexture, Tex("sex_none.png")),
            Element<TextureRect>().Class(StyleClassSexIconOn)
                .Prop(Control.StylePropertyModulateSelf, Text),
            Element<TextureRect>().Class(StyleClassSexIconOff)
                .Prop(Control.StylePropertyModulateSelf, TextMuted),

            // Colour swatches: a ring appears around the swatch on hover
            Element<ContainerButton>().Class(WolfgateColorPicker.StyleClassSwatch)
                .Prop(ContainerButton.StylePropertyStyleBox, swatchBox),
            Element<ContainerButton>().Class(WolfgateColorPicker.StyleClassSwatch).Pseudo(ContainerButton.StylePseudoClassNormal)
                .Prop(Control.StylePropertyModulateSelf, Color.Transparent),
            Element<ContainerButton>().Class(WolfgateColorPicker.StyleClassSwatch).Pseudo(ContainerButton.StylePseudoClassHover)
                .Prop(Control.StylePropertyModulateSelf, Accent),
            Element<ContainerButton>().Class(WolfgateColorPicker.StyleClassSwatch).Pseudo(ContainerButton.StylePseudoClassPressed)
                .Prop(Control.StylePropertyModulateSelf, Text),
        };
    }

    // Forge-Change-Start: the flat panel and the cut cell of the Jobs tab
    private static StyleBoxFlat FramedBox(Color fill, Color border)
    {
        return new StyleBoxFlat
        {
            BackgroundColor = fill,
            BorderColor = border,
            BorderThickness = new Thickness(1),
        };
    }

    private static ForgeCutStyleBox CutBox(Color fill, Color border)
    {
        var box = new ForgeCutStyleBox { Fill = fill, Line = border };
        box.SetContentMarginOverride(StyleBox.Margin.All, 4);
        return box;
    }
    // Forge-Change-End
}
