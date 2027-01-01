using System.Linq;
using Content.Client.Resources;
using Content.Shared._Forge.ShipWorkshop;
using Content.Shared.Maps;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Shared.Graphics.RSI;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.Client._Forge.ShipWorkshop;

/// <summary>Names and pictures of workshop parts, taken from the tile or entity each one places.</summary>
public sealed class ShipPartVisuals(
    IPrototypeManager prototype,
    ITileDefinitionManager tiles,
    IResourceCache resources,
    IEntityManager entities,
    SpriteSystem sprites)
{
    private readonly Dictionary<(string Part, byte Rotation), Texture?> _textures = new();

    public string Name(ShipPartPrototype part)
    {
        if (part.Tile != null && tiles.TryGetDefinition(part.Tile, out var tile))
            return Loc.GetString(tile.Name);

        if (part.Entity is { } entity && prototype.TryIndex(entity, out var proto))
            return proto.Name;

        return part.ID;
    }

    /// <summary>The picture of a part turned by quarter turns counter-clockwise from facing south.</summary>
    public Texture? Texture(ShipPartPrototype part, byte rotation = 0)
    {
        if (_textures.TryGetValue((part.ID, rotation), out var cached))
            return cached;

        var texture = Load(part, rotation);
        _textures[(part.ID, rotation)] = texture;
        return texture;
    }

    private Texture? Load(ShipPartPrototype part, byte rotation)
    {
        if (part.Tile != null)
        {
            if (!tiles.TryGetDefinition(part.Tile, out var definition) ||
                definition is not ContentTileDefinition { Sprite: { } path })
            {
                return null;
            }

            // A tile sheet holds its variants side by side; the first one stands for the tile.
            var sheet = resources.GetTexture(path);
            var side = Math.Min(sheet.Width, sheet.Height);
            return new AtlasTexture(sheet, new UIBox2(0, 0, side, side));
        }

        if (part.Entity is not { } entity)
            return null;

        var icon = Icon(entity);
        var direction = icon.RsiDirections == RsiDirectionType.Dir1
            ? RsiDirection.South
            : rotation switch
            {
                1 => RsiDirection.East,
                2 => RsiDirection.North,
                3 => RsiDirection.West,
                _ => RsiDirection.South,
            };
        return icon.GetFrame(direction, 0);
    }

    /// <summary>
    /// The lowest layer drawn over the part's own cell. The engine's icon is simply the first layer, which for a docking
    /// airlock is the clamp on the neighbouring cell and not the door.
    /// </summary>
    private IRsiStateLike Icon(EntProtoId id)
    {
        var dummy = entities.SpawnEntity(id, MapCoordinates.Nullspace);
        try
        {
            if (entities.TryGetComponent(dummy, out SpriteComponent? sprite))
            {
                var layer = sprite.AllLayers
                    .OfType<SpriteComponent.Layer>()
                    .FirstOrDefault(l => l.Visible && l.ActualState != null && l.Offset.Length() < 0.5f);
                if (layer?.ActualState is { } state)
                    return state;
            }
        }
        finally
        {
            entities.DeleteEntity(dummy);
        }

        return sprites.GetPrototypeIcon(id.Id);
    }
}
