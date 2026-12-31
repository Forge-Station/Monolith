using Content.Client._Forge.UserInterface; // Forge-Change: ForgeBox keeps squeezed controls from crashing
using System.Numerics;
using Content.Shared._WF.Augments;
using Content.Shared.Humanoid;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.ContentPack;
using Robust.Shared.Input;

namespace Content.Client._WF.Augments.UI;

/// <summary>A part of the body the creator's doll picks: a limb, a hand or foot, the head or the torso.</summary>
public enum WFAugmentRegion : byte
{
    Head,
    Torso,
    LeftArm,
    LeftHand,
    RightArm,
    RightHand,
    LeftLeg,
    LeftFoot,
    RightLeg,
    RightFoot,
}

/// <summary>What each region of the doll holds and where it is drawn.</summary>
public static class WFAugmentRegions
{
    /// <summary>Regions in hit-test order: small parts before the torso they overlap.</summary>
    public static readonly WFAugmentRegion[] HitOrder =
    [
        WFAugmentRegion.LeftHand, WFAugmentRegion.RightHand, WFAugmentRegion.LeftFoot, WFAugmentRegion.RightFoot,
        WFAugmentRegion.LeftArm, WFAugmentRegion.RightArm, WFAugmentRegion.LeftLeg, WFAugmentRegion.RightLeg,
        WFAugmentRegion.Head, WFAugmentRegion.Torso,
    ];

    /// <summary>The slot whose part holds the region's implants.</summary>
    public static WFAugmentSlot Host(WFAugmentRegion region) => region switch
    {
        WFAugmentRegion.Head => WFAugmentSlot.Head,
        WFAugmentRegion.Torso => WFAugmentSlot.Chest,
        WFAugmentRegion.LeftArm => WFAugmentSlot.LeftArm,
        WFAugmentRegion.LeftHand => WFAugmentSlot.LeftHand,
        WFAugmentRegion.RightArm => WFAugmentSlot.RightArm,
        WFAugmentRegion.RightHand => WFAugmentSlot.RightHand,
        WFAugmentRegion.LeftLeg => WFAugmentSlot.LeftLeg,
        WFAugmentRegion.LeftFoot => WFAugmentSlot.LeftFoot,
        WFAugmentRegion.RightLeg => WFAugmentSlot.RightLeg,
        _ => WFAugmentSlot.RightFoot,
    };

    /// <summary>The slots picked in the region: its part, and the organs in the head or torso.</summary>
    public static WFAugmentSlot[] Slots(WFAugmentRegion region) => region switch
    {
        WFAugmentRegion.Head => [WFAugmentSlot.Head, WFAugmentSlot.Eyes],
        WFAugmentRegion.Torso =>
            [WFAugmentSlot.Chest, WFAugmentSlot.Heart, WFAugmentSlot.Lungs, WFAugmentSlot.Liver, WFAugmentSlot.Stomach],
        _ => [Host(region)],
    };

    /// <summary>The region holding a slot.</summary>
    public static WFAugmentRegion Of(WFAugmentSlot slot) => slot switch
    {
        WFAugmentSlot.Head or WFAugmentSlot.Eyes => WFAugmentRegion.Head,
        WFAugmentSlot.LeftArm => WFAugmentRegion.LeftArm,
        WFAugmentSlot.LeftHand => WFAugmentRegion.LeftHand,
        WFAugmentSlot.RightArm => WFAugmentRegion.RightArm,
        WFAugmentSlot.RightHand => WFAugmentRegion.RightHand,
        WFAugmentSlot.LeftLeg => WFAugmentRegion.LeftLeg,
        WFAugmentSlot.LeftFoot => WFAugmentRegion.LeftFoot,
        WFAugmentSlot.RightLeg => WFAugmentRegion.RightLeg,
        WFAugmentSlot.RightFoot => WFAugmentRegion.RightFoot,
        _ => WFAugmentRegion.Torso,
    };

    /// <summary>The humanoid layer whose sprite is the region's shape.</summary>
    public static HumanoidVisualLayers Layer(WFAugmentRegion region) => region switch
    {
        WFAugmentRegion.Head => HumanoidVisualLayers.Head,
        WFAugmentRegion.Torso => HumanoidVisualLayers.Chest,
        WFAugmentRegion.LeftArm => HumanoidVisualLayers.LArm,
        WFAugmentRegion.LeftHand => HumanoidVisualLayers.LHand,
        WFAugmentRegion.RightArm => HumanoidVisualLayers.RArm,
        WFAugmentRegion.RightHand => HumanoidVisualLayers.RHand,
        WFAugmentRegion.LeftLeg => HumanoidVisualLayers.LLeg,
        WFAugmentRegion.LeftFoot => HumanoidVisualLayers.LFoot,
        WFAugmentRegion.RightLeg => HumanoidVisualLayers.RLeg,
        _ => HumanoidVisualLayers.RFoot,
    };

    /// <summary>
    /// The region on a 32-pixel humanoid sprite facing south, measured from the human parts, for a part with no sprite
    /// to trace (a missing limb). The character's left is the viewer's right.
    /// </summary>
    public static UIBox2 Bounds(WFAugmentRegion region) => region switch
    {
        WFAugmentRegion.Head => ForgeBox.New(10, 2, 21, 10),
        WFAugmentRegion.Torso => ForgeBox.New(11, 10, 20, 23),
        WFAugmentRegion.LeftArm => ForgeBox.New(20, 11, 24, 18),
        WFAugmentRegion.LeftHand => ForgeBox.New(20, 18, 24, 22),
        WFAugmentRegion.RightArm => ForgeBox.New(7, 11, 11, 18),
        WFAugmentRegion.RightHand => ForgeBox.New(7, 18, 11, 22),
        WFAugmentRegion.LeftLeg => ForgeBox.New(16, 23, 21, 29),
        WFAugmentRegion.LeftFoot => ForgeBox.New(16, 29, 22, 32),
        WFAugmentRegion.RightLeg => ForgeBox.New(11, 23, 16, 29),
        _ => ForgeBox.New(10, 29, 16, 32),
    };
}

/// <summary>
/// The character drawn large, facing south. Hovering a part outlines its sprite's contour; clicking it selects it, and
/// the selection stays outlined. A part with no sprite (a missing limb) falls back to a box where it would be.
/// </summary>
public sealed class WFAugmentDoll : Control
{
    [Dependency] private IEntityManager _entities = default!;
    [Dependency] private IResourceManager _resources = default!;

    /// <summary>Screen pixels per sprite pixel.</summary>
    public const float SpriteScale = 10f;

    private const float SpriteSize = 32f;
    private const float BorderWidth = 2f;

    /// <summary>The outline of the part under the mouse, and of the picked one.</summary>
    public Color HoverColor = Color.FromHex("#EDE6D2");
    public Color SelectedColor = Color.FromHex("#F2A54A");

    private readonly SpriteView _view;
    private EntityUid? _entity;

    public WFAugmentRegion? Hovered { get; private set; }
    public WFAugmentRegion? Selected { get; set; }

    /// <summary>Raised when a region is clicked.</summary>
    public event Action<WFAugmentRegion>? OnRegionPressed;

    /// <summary>Raised when the hovered region changes, with null when the mouse leaves the body.</summary>
    public event Action<WFAugmentRegion?>? OnRegionHovered;

    public WFAugmentDoll()
    {
        IoCManager.InjectDependencies(this);
        var size = new Vector2(SpriteSize * SpriteScale);
        SetSize = size;
        MouseFilter = MouseFilterMode.Stop;

        _view = new SpriteView
        {
            SetSize = size,
            Stretch = SpriteView.StretchMode.None,
            Scale = new Vector2(SpriteScale),
            OverrideDirection = Direction.South,
            MouseFilter = MouseFilterMode.Ignore,
        };
        AddChild(_view);
        AddChild(new Outlines(this) { SetSize = size, MouseFilter = MouseFilterMode.Ignore });
    }

    /// <summary>Shows an entity on the doll.</summary>
    public void SetEntity(EntityUid? uid)
    {
        _entity = uid;
        _view.SetEntity(uid);
    }

    /// <summary>Where a region's sprite sits: its mask, its top-left corner in doll pixels, and its scale.</summary>
    private readonly record struct Placed(WFAugmentMask Mask, Vector2 Origin, Vector2 Scale);

    /// <summary>The region's sprite as the doll draws it now, or null if the part has none showing.</summary>
    private Placed? Shape(WFAugmentRegion region)
    {
        if (_entity is not { } uid
            || !_entities.TryGetComponent(uid, out SpriteComponent? sprite)
            || !_entities.System<SpriteSystem>().LayerMapTryGet((uid, sprite), WFAugmentRegions.Layer(region), out var index, false)
            || sprite[index] is not SpriteComponent.Layer { Visible: true, ActualRsi: { } rsi } layer
            || WFAugmentMask.Of(_resources, rsi.Path, layer.State.Name, rsi.Size) is not { } mask)
            return null;

        // The sprite is drawn centered on the doll, the layer shifted by its offset (in meters, y up).
        var offset = new Vector2(layer.Offset.X, -layer.Offset.Y) * EyeManager.PixelsPerMeter;
        var scale = sprite.Scale;
        var origin = new Vector2(SpriteSize / 2) + (offset - new Vector2(mask.Width, mask.Height) / 2) * scale;
        return new Placed(mask, origin, scale);
    }

    private WFAugmentRegion? RegionAt(Vector2 position)
    {
        var pixel = position / SpriteScale;
        foreach (var region in WFAugmentRegions.HitOrder)
        {
            if (Shape(region) is { } shape)
            {
                var local = (pixel - shape.Origin) / shape.Scale;
                if (shape.Mask.Contains((int) MathF.Floor(local.X), (int) MathF.Floor(local.Y)))
                    return region;
            }
            else if (WFAugmentRegions.Bounds(region).Contains(pixel))
            {
                return region;
            }
        }

        return null;
    }

    protected override void MouseMove(GUIMouseMoveEventArgs args)
    {
        base.MouseMove(args);
        SetHovered(RegionAt(args.RelativePosition));
    }

    protected override void MouseExited()
    {
        base.MouseExited();
        SetHovered(null);
    }

    protected override void KeyBindDown(GUIBoundKeyEventArgs args)
    {
        base.KeyBindDown(args);
        if (args.Function != EngineKeyFunctions.UIClick || RegionAt(args.RelativePosition) is not { } region)
            return;

        Selected = region;
        OnRegionPressed?.Invoke(region);
        args.Handle();
    }

    private void SetHovered(WFAugmentRegion? region)
    {
        if (Hovered == region)
            return;

        Hovered = region;
        OnRegionHovered?.Invoke(region);
    }

    /// <summary>Draws the outlines over the sprite: a solid border along the part's contour and a see-through fill.</summary>
    private sealed class Outlines(WFAugmentDoll doll) : Control
    {
        protected override void Draw(DrawingHandleScreen handle)
        {
            base.Draw(handle);
            if (doll.Selected is { } selected)
                Outline(handle, selected, doll.SelectedColor);
            if (doll.Hovered is { } hovered && hovered != doll.Selected)
                Outline(handle, hovered, doll.HoverColor);
        }

        private void Outline(DrawingHandleScreen handle, WFAugmentRegion region, Color color)
        {
            var toScreen = SpriteScale * UIScale;
            var fill = color.WithAlpha(0.25f);
            var border = BorderWidth * UIScale;

            if (doll.Shape(region) is not { } shape)
            {
                var bounds = WFAugmentRegions.Bounds(region);
                var box = ForgeBox.New(bounds.TopLeft * toScreen, bounds.BottomRight * toScreen);
                handle.DrawRect(box, fill);
                handle.DrawRect(box, color, filled: false);
                handle.DrawRect(ForgeBox.New(box.TopLeft + Vector2.One, box.BottomRight - Vector2.One), color, filled: false);
                return;
            }

            Vector2 Screen(float x, float y) => (shape.Origin + new Vector2(x, y) * shape.Scale) * toScreen;

            foreach (var (x, y) in shape.Mask.Pixels)
                handle.DrawRect(ForgeBox.New(Screen(x, y), Screen(x + 1, y + 1)), fill);

            // Each edge is a line along a pixel side; widen it inward-and-outward into a bar.
            foreach (var edge in shape.Mask.Edges)
            {
                var from = Screen(edge.Left, edge.Top);
                var to = Screen(edge.Right, edge.Bottom);
                var half = new Vector2(border / 2);
                handle.DrawRect(ForgeBox.New(Vector2.Min(from, to) - half, Vector2.Max(from, to) + half), color);
            }
        }
    }
}
