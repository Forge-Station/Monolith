using System.Numerics;
using Content.Shared._Forge.Leviathans.Components;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Shared.Enums;
using Robust.Shared.Map;
using Robust.Shared.Utility;

namespace Content.Client._Forge.Leviathans;

/// <summary>
/// Draws continuous void-worm body links from the client-predicted path.
/// </summary>
public sealed class VoidWormOverlay : Robust.Client.Graphics.Overlay
{
    private static readonly ResPath WormRsi = new("_Forge/Mobs/Leviathans/space_worm.rsi");

    private readonly VoidWormVisualsSystem _visuals;
    private readonly IEntityManager _entities;
    private readonly SpriteSystem _sprite;

    public override OverlaySpace Space => OverlaySpace.WorldSpaceBelowEntities;

    public VoidWormOverlay(VoidWormVisualsSystem visuals, IEntityManager entities)
    {
        _visuals = visuals;
        _entities = entities;
        _sprite = _entities.System<SpriteSystem>();
    }

    protected override void Draw(in OverlayDrawArgs args)
    {
        var handle = args.WorldHandle;
        var mapId = args.MapId;
        if (mapId == MapId.Nullspace)
            return;

        var bodyTexture = _sprite.Frame0(new SpriteSpecifier.Rsi(WormRsi, "body"));
        if (args.Viewport.Eye == null)
            return;

        var query = _entities.EntityQueryEnumerator<VoidWormComponent, TransformComponent, MobStateComponent>();
        while (query.MoveNext(out var uid, out var worm, out var xform, out var mob))
        {
            if (xform.MapID != mapId || mob.CurrentState == MobState.Dead)
                continue;

            var path = _visuals.GetPredictedPath(uid) ?? worm.Path;
            if (path.Count == 0)
                continue;

            var scale = MathF.Max(0.1f, worm.SpriteScale);
            var size = (Vector2) bodyTexture.Size / EyeManager.PixelsPerMeter * scale;

            for (var i = path.Count - 1; i >= 0; i--)
            {
                var point = path[i];
                if (!point.Alive)
                    continue;

                var box = Box2.CenteredAround(point.Position, size);
                var rotated = new Box2Rotated(box, point.Angle, point.Position);
                handle.DrawTextureRect(bodyTexture, rotated);
            }
        }

        handle.SetTransform(Matrix3x2.Identity);
    }
}
