using System.Numerics;
using Content.Shared._Forge.Genetics.Components;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Shared.Enums;
using Robust.Shared.Utility;
using DrawDepth = Content.Shared.DrawDepth.DrawDepth;

namespace Content.Client._Forge.Genetics;

/// <summary>
/// Draws the back wall of DNA modifiers. The glass is part of the machine sprite, in front of the body,
/// so the wall behind the body has to be drawn on its own.
/// </summary>
public sealed class DnaModifierBackOverlay : Robust.Client.Graphics.Overlay
{
    private static readonly SpriteSpecifier Back =
        new SpriteSpecifier.Rsi(new ResPath("/Textures/_Forge/Genetics/dna_modifier.rsi"), "back");

    /// <summary>
    /// The 32x64 sprite relative to the machine, same as its 0, 0.5 offset in the prototype.
    /// </summary>
    private static readonly Box2 Bounds = new(-0.5f, -0.5f, 0.5f, 1.5f);

    public override OverlaySpace Space => OverlaySpace.WorldSpaceEntities;

    private readonly IEntityManager _entities;
    private readonly SpriteSystem _sprite;
    private readonly SharedTransformSystem _transform;

    public DnaModifierBackOverlay(IEntityManager entities, SpriteSystem sprite, SharedTransformSystem transform)
    {
        _entities = entities;
        _sprite = sprite;
        _transform = transform;

        // Above walls and furniture, below every mob.
        ZIndex = (int) DrawDepth.Mobs;
    }

    protected override void Draw(in OverlayDrawArgs args)
    {
        var rotation = -(args.Viewport.Eye?.Rotation ?? Angle.Zero);
        var view = args.WorldAABB.Enlarged(2f);
        Texture? texture = null;

        var query = _entities.EntityQueryEnumerator<DnaModifierBackComponent, SpriteComponent, TransformComponent>();
        while (query.MoveNext(out _, out _, out var sprite, out var xform))
        {
            if (!sprite.Visible || xform.MapID != args.MapId)
                continue;

            var position = _transform.GetWorldPosition(xform);
            if (!view.Contains(position))
                continue;

            texture ??= _sprite.Frame0(Back);
            var quad = new Box2Rotated(Bounds.Translated(position), rotation, position);
            args.WorldHandle.DrawTextureRect(texture, quad);
        }
    }
}
