using System.Linq;
using Content.Client._WF.Stylesheets;
using Content.Shared._Forge.Protogen;
using Content.Shared.Humanoid;
using Content.Shared.Humanoid.Prototypes;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Utility;

// A partial of the marking picker, so it has to share the picker's namespace.
namespace Content.Client._WF.Humanoid;

/// <summary>
/// Body frame picker for Protogen. A frame is one of the former subspecies: picking it switches the character to
/// that species, so the whole doll, its default parts, mob and traits are the frame's own.
/// </summary>
public sealed partial class WolfgateMarkingPicker
{
    private const int ForgeFrameColumns = 5;

    /// <summary>Raised with the species id of the frame the player picked.</summary>
    public Action<string>? OnForgeSpeciesRequested;

    private PanelContainer _forgeFrameCard = default!;
    private GridContainer _forgeFrameGrid = default!;

    private void ForgeInitFrames()
    {
        _forgeFrameGrid = new GridContainer
        {
            Columns = ForgeFrameColumns,
            HSeparationOverride = 4,
            VSeparationOverride = 4,
        };

        var hint = new RichTextLabel { HorizontalExpand = true };
        hint.SetMessage(FormattedMessage.FromUnformatted(Loc.GetString("forge-protogen-frame-hint")));

        _forgeFrameCard = new PanelContainer
        {
            StyleClasses = { StyleWolfgate.StyleClassCreatorCard },
            HorizontalExpand = true,
            Visible = false,
            Children =
            {
                new BoxContainer
                {
                    Orientation = LayoutOrientation.Vertical,
                    SeparationOverride = 6,
                    Children =
                    {
                        new Label
                        {
                            Text = Loc.GetString("forge-protogen-frame-heading"),
                            StyleClasses = { StyleWolfgate.StyleClassCreatorHeading },
                        },
                        hint,
                        _forgeFrameGrid,
                    },
                },
            },
        };
    }

    /// <summary>Rebuilds the frame cards; the card is hidden for species outside the Protogen family.</summary>
    private void ForgeRefreshFrames()
    {
        _forgeFrameGrid.RemoveAllChildren();

        var inFamily = ProtogenFrames.InFamily(_prototypeManager, _species);
        _forgeFrameCard.Visible = inFamily;
        if (!inFamily)
            return;

        var frames = _prototypeManager.EnumeratePrototypes<SpeciesPrototype>()
            .Where(s => s.RoundStart && (s.ID == ProtogenFrames.Root || ProtogenFrames.IsFrame(s)))
            .OrderBy(s => s.ID == ProtogenFrames.Root ? 0 : 1)
            .ThenBy(s => Loc.GetString(s.Name))
            .ToList();

        foreach (var frame in frames)
        {
            var name = Loc.GetString(frame.Name);
            var summaryKey = $"species-summary-{frame.ID.ToLowerInvariant()}";
            var card = new ContainerButton
            {
                ToggleMode = true,
                Pressed = frame.ID == _species,
                MinSize = new System.Numerics.Vector2(WolfgateMarkingTile.TileWidth - 4, 96),
                ToolTip = Loc.TryGetString(summaryKey, out var summary) ? $"{name}\n{summary}" : name,
            };
            card.AddStyleClass(WolfgateMarkingTile.StyleClassTile);

            var icon = new WolfgateMarkingIcon(ForgeFrameSprites(frame), Direction.South);
            icon.Tint = CurrentSkinColor;

            card.AddChild(new BoxContainer
            {
                Orientation = LayoutOrientation.Vertical,
                SeparationOverride = 2,
                Margin = new Thickness(4, 4, 4, 2),
                Children =
                {
                    icon,
                    new Label
                    {
                        Text = name,
                        ClipText = true,
                        Align = Label.AlignMode.Center,
                        HorizontalExpand = true,
                        StyleClasses = { StyleWolfgate.StyleClassCreatorFieldLabel },
                    },
                },
            });

            var picked = frame.ID;
            card.OnPressed += _ =>
            {
                if (picked == _species)
                    ForgeRefreshFrames(); // one frame is always chosen
                else
                    OnForgeSpeciesRequested?.Invoke(picked);
            };
            _forgeFrameGrid.AddChild(card);
        }
    }

    /// <summary>The head of the frame's body, drawn as the card's picture.</summary>
    private IReadOnlyList<SpriteSpecifier>? ForgeFrameSprites(SpeciesPrototype species)
    {
        if (!_prototypeManager.TryIndex<HumanoidSpeciesBaseSpritesPrototype>(species.SpriteSet, out var sprites)
            || !sprites.Sprites.TryGetValue(HumanoidVisualLayers.Head, out var headId)
            || !_prototypeManager.TryIndex<HumanoidSpeciesSpriteLayer>(headId, out var head)
            || head.BaseSprite == null)
        {
            return null;
        }

        return new[] { head.BaseSprite };
    }
}
