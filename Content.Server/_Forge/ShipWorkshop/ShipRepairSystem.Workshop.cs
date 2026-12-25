using System.Linq;
using System.Numerics;
using Content.Shared._Mono.ShipRepair.Components;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.Server._Mono.ShipRepair;

/// <summary>An entity of a ship layout, in grid coordinates.</summary>
public readonly record struct ShipLayoutEntity(EntProtoId Proto, Vector2 Position, Angle Rotation);

/// <summary>Forge: the repair snapshot as a building plan, for the ship workshop.</summary>
public sealed partial class ShipRepairSystem
{
    /// <summary>Writes a layout as the grid's repair snapshot, so the repair tool builds it.</summary>
    public void SetLayout(EntityUid grid, Dictionary<Vector2i, int> tiles, List<ShipLayoutEntity> entities)
    {
        var data = EnsureComp<ShipRepairDataComponent>(grid);
        data.Chunks.Clear();
        data.EntityPalette.Clear();

        foreach (var (indices, tile) in tiles)
        {
            var chunk = GetCreateChunk(data, indices);
            var relative = GetRelativeIndices(indices, data.ChunkSize);
            chunk.Tiles[relative.X + relative.Y * data.ChunkSize] = tile;
        }

        foreach (var entity in entities)
        {
            var palette = data.EntityPalette.IndexOf(entity.Proto);
            if (palette < 0)
            {
                palette = data.EntityPalette.Count;
                data.EntityPalette.Add(entity.Proto);
            }

            var indices = new Vector2i((int) MathF.Floor(entity.Position.X), (int) MathF.Floor(entity.Position.Y));
            var chunk = GetCreateChunk(data, indices);
            chunk.Entities[chunk.NextUid++] = new ShipRepairEntitySpecifier
            {
                ProtoIndex = palette,
                LocalPosition = entity.Position,
                Rotation = entity.Rotation,
            };
        }

        Dirty(grid, data);
    }

    /// <summary>The layout in the grid's repair snapshot.</summary>
    public void GetLayout(EntityUid grid, Dictionary<Vector2i, int> tiles, List<ShipLayoutEntity> entities)
    {
        if (!TryComp<ShipRepairDataComponent>(grid, out var data))
            return;

        foreach (var (chunkPosition, chunk) in data.Chunks)
        {
            for (var x = 0; x < data.ChunkSize; x++)
            {
                for (var y = 0; y < data.ChunkSize; y++)
                {
                    var tile = chunk.Tiles[x + y * data.ChunkSize];
                    if (tile != Tile.Empty.TypeId)
                        tiles[chunkPosition * data.ChunkSize + new Vector2i(x, y)] = tile;
                }
            }

            entities.AddRange(chunk.Entities.Values.Select(spec =>
                new ShipLayoutEntity(data.EntityPalette[spec.ProtoIndex], spec.LocalPosition, spec.Rotation)));
        }
    }
}
