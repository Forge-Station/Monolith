using System.Numerics;
using Content.Shared._Forge.CCVars;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Configuration;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Client._Forge.NewYear;

/// <summary>
/// The New Year easter egg: a clown in a Santa hat climbs from under the bottom edge of the screen, greets the player
/// and sinks back. It ignores the mouse, so it never gets in the way of the game.
/// </summary>
public sealed partial class ForgeNewYearClown : Control
{
    private const float RiseTime = 0.7f;
    private const float StayTime = 9f;
    private const float SinkTime = 0.6f;
    private const float Lifetime = RiseTime + StayTime + SinkTime;

    /// <summary>Clown size in UI pixels: seven screen pixels per sprite pixel.</summary>
    private const float ClownSize = 224;
    /// <summary>Where the clown stands across the screen: left of the hands and hotbar, away from the chat.</summary>
    private const float Across = 0.27f;
    private const int ConfettiCount = 70;

    private static readonly Color Skin = Color.FromHex("#F0C8A8");

    // Bottom to top.
    private static readonly (string Rsi, string State)[] Outfit =
    {
        ("/Textures/Mobs/Species/Human/parts.rsi", "full"),
        ("/Textures/Clothing/Uniforms/Jumpsuit/clown.rsi", "equipped-INNERCLOTHING"),
        ("/Textures/Clothing/Shoes/Specific/clown.rsi", "equipped-FEET"),
        ("/Textures/Clothing/Mask/clown.rsi", "equipped-MASK"),
        ("/Textures/Clothing/Head/Hats/santahat.rsi", "equipped-HELMET"),
    };

    private static readonly Color[] ConfettiColors =
    {
        Color.FromHex("#FF5252"),
        Color.FromHex("#FFCD5C"),
        Color.FromHex("#5CE084"),
        Color.FromHex("#60B8FF"),
        Color.FromHex("#F082FF"),
    };

    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IEntityManager _entities = default!;

    private readonly Texture[] _layers;
    private readonly (float X, float Y, float Phase)[] _confetti;
    private readonly PanelContainer _bubble;
    private float _age;

    /// <summary>
    /// The clown is gone and the control can be removed. Its owner does that: a control that orphans itself during its
    /// own frame update changes the child list the interface is walking, which crashes the client.
    /// </summary>
    public bool Finished => _age >= Lifetime;

    public ForgeNewYearClown(int year, string line)
    {
        IoCManager.InjectDependencies(this);
        MouseFilter = MouseFilterMode.Ignore;
        LayoutContainer.SetAnchorPreset(this, LayoutContainer.LayoutPreset.Wide);

        var sprites = _entities.System<SpriteSystem>();
        _layers = new Texture[Outfit.Length];
        for (var i = 0; i < Outfit.Length; i++)
        {
            _layers[i] = sprites.Frame0(new SpriteSpecifier.Rsi(new ResPath(Outfit[i].Rsi), Outfit[i].State));
        }

        // The simplified interface gets the clown without the confetti.
        var random = new Random(year);
        _confetti = new (float, float, float)[_cfg.GetCVar(ForgeCCVars.UiSimplified) ? 0 : ConfettiCount];
        for (var i = 0; i < _confetti.Length; i++)
        {
            _confetti[i] = (random.NextSingle(), random.NextSingle(), random.NextSingle() * MathF.Tau);
        }

        var text = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            MouseFilter = MouseFilterMode.Ignore,
        };
        var title = new Label
        {
            Text = Loc.GetString("forge-new-year-clown-title", ("year", year.ToString())),
            FontColorOverride = ForgeNewYearSkin.Skin.Accent,
        };
        title.AddStyleClass("LabelHeadingBigger");
        text.AddChild(title);
        text.AddChild(new Label
        {
            Text = line,
            FontColorOverride = ForgeNewYearSkin.Skin.Text,
        });

        _bubble = new PanelContainer
        {
            MouseFilter = MouseFilterMode.Ignore,
            Visible = false,
            PanelOverride = new StyleBoxFlat
            {
                BackgroundColor = ForgeNewYearSkin.Skin.Glass.WithAlpha(0.94f),
                BorderColor = ForgeNewYearSkin.Skin.Accent,
                BorderThickness = new Thickness(2),
                ContentMarginLeftOverride = 14,
                ContentMarginRightOverride = 14,
                ContentMarginTopOverride = 8,
                ContentMarginBottomOverride = 10,
            },
        };
        _bubble.AddChild(text);
        AddChild(_bubble);
    }

    protected override Vector2 ArrangeOverride(Vector2 finalSize)
    {
        // Beside the clown's head, kept on screen in a narrow window.
        var size = _bubble.DesiredSize;
        var x = Math.Min(finalSize.X * Across + ClownSize * 0.42f, finalSize.X - size.X);
        var y = finalSize.Y - ClownSize - size.Y * 0.4f;
        _bubble.Arrange(UIBox2.FromDimensions(new Vector2(Math.Max(0, x), Math.Max(0, y)), size));
        return finalSize;
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);
        _age += args.DeltaSeconds;
        _bubble.Visible = _age is > RiseTime and < RiseTime + StayTime;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        DrawConfetti(handle);

        var size = ClownSize * UIScale;
        // Hops while it talks.
        var hop = _age is > RiseTime and < RiseTime + StayTime
            ? MathF.Abs(MathF.Sin((_age - RiseTime) * 5)) * 12 * UIScale
            : 0;
        var top = PixelSize.Y - size * GetRise(_age) - hop;
        var box = UIBox2.FromDimensions(new Vector2(PixelSize.X * Across - size / 2, top), new Vector2(size, size));
        for (var i = 0; i < _layers.Length; i++)
        {
            // Only the body is a greyscale sprite that takes a skin colour.
            handle.DrawTextureRect(_layers[i], box, i == 0 ? Skin : Color.White);
        }
    }

    /// <summary>How much of the clown is above the edge: springs a little too high on the way up.</summary>
    private static float GetRise(float age)
    {
        if (age < RiseTime)
        {
            var t = age / RiseTime - 1;
            return 1 + 2.7f * t * t * t + 1.7f * t * t;
        }

        var sink = Math.Clamp((age - RiseTime - StayTime) / SinkTime, 0, 1);
        return 1 - sink * sink;
    }

    private void DrawConfetti(DrawingHandleScreen handle)
    {
        for (var i = 0; i < _confetti.Length; i++)
        {
            var (x, delay, phase) = _confetti[i];
            // Every piece falls once, starting within the first five seconds.
            var fall = (_age - RiseTime - delay * 5) / 4.5f;
            if (fall is <= 0 or >= 1)
                continue;

            var at = new Vector2(x * PixelSize.X + MathF.Sin(_age * 2 + phase) * 24 * UIScale, fall * PixelSize.Y);
            // Turning over is drawn as a changing height.
            var size = new Vector2(8, 2 + 8 * MathF.Abs(MathF.Sin(_age * 5 + phase))) * UIScale;
            handle.DrawRect(UIBox2.FromDimensions(at, size), ConfettiColors[i % ConfettiColors.Length].WithAlpha(0.9f * (1 - fall * fall)));
        }
    }
}
