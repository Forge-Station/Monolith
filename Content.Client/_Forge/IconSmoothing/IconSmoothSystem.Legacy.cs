using System.Linq;
using Content.Client.IconSmoothing.Smoothings;
using Robust.Client.GameObjects;

// Partial of the upstream system, so the namespace has to match it rather than the folder.
namespace Content.Client.IconSmoothing;

public sealed partial class IconSmoothSystem
{
    /// <summary>
    /// Ported walls still use the old <c>key</c> + <c>base</c> format without <c>states</c>. Nothing else gives them
    /// sprite layers, so they would be invisible: build the corner smoothing the old format meant.
    /// </summary>
    /// <remarks>
    /// Sprites that already draw from their own RSI are left alone: secret doors rely on having a key without states.
    /// Layers from other RSIs don't count, as damage overlays can be added first.
    /// </remarks>
    private static void EnsureLegacyStates(Entity<IconSmoothComponent> entity, SpriteComponent sprite)
    {
        if (entity.Comp.States.Length != 0
            || entity.Comp.Mode != IconSmoothingMode.Corners
            || string.IsNullOrEmpty(entity.Comp.StateBase)
            || sprite.BaseRSI == null
            || sprite.AllLayers.Any(layer => layer.ActualRsi == sprite.BaseRSI))
        {
            return;
        }

        entity.Comp.States = new ISpriteSmoothState[]
        {
            new CornerSpriteSmoothing
            {
                Base = entity.Comp.StateBase,
                Mask = new HashSet<string> { entity.Comp.Key },
            },
        };
    }
}
