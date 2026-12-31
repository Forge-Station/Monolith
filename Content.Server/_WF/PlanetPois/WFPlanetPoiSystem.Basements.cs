using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Content.Server._WF.Caverns;
using Content.Server._WF.Planets;
using Content.Shared._WF.Caverns;
using Content.Shared._WF.PlanetPois;
using Content.Shared.Light.Components;
using Content.Shared.Parallax.Biomes;
using Content.Shared.Salvage;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;
using Robust.Shared.Prototypes;

namespace Content.Server._WF.PlanetPois;

public sealed partial class WFPlanetPoiSystem
{
    private const string BasementLoot = "SalvageSpawnerTreasureValuable";

    [Dependency] private WFCavernSystem _caverns = default!;
    [Dependency] private WFCavernMouthSystem _mouths = default!;

    /// <summary>Hazardous and harder expedition dungeons continue one floor into the cavern.</summary>
    private static bool HardExpedition(WFPlanetPoiEntry entry, WFPlanetPoiTablePrototype table)
    {
        if (!entry.Expeditions || entry.Dungeon == null)
            return false;

        var rating = entry.Difficulty ?? table.Difficulty;
        return rating >= DifficultyRating.Hazardous;
    }

    /// <summary>
    /// Lays a second copy of the dungeon on the cavern, in the site's frame, and opens two stairs down into it.
    /// No cavern, or no tile both floors can share, leaves the site as one floor.
    /// </summary>
    private async Task<HashSet<Vector2i>> LayExpeditionBasementAsync(EntityUid ground, MapGridComponent grid, WFPlanetNetworkComponent network, WFPlanetPoiEntry entry, Vector2i origin, HashSet<Vector2i> siteTiles)
    {
        var shafts = new HashSet<Vector2i>();
        if (network.LowerLayers.Count == 0 || !TryComp<MapGridComponent>(network.LowerLayers[0], out var lowerGrid))
            return shafts;
        if (!TryComp<WFCavernGroundComponent>(ground, out var cavernGround) || !_caverns.TryGetCavern(network.Surface, out var cavern))
            return shafts;

        StagedDungeon generated;
        try
        {
            generated = await GenerateAccessibleDungeonAsync(entry, null, default, _random.Next());
        }
        catch (InvalidOperationException error)
        {
            Log.Warning($"No basement for {entry.Name}: {error.Message}");
            return shafts;
        }

        try
        {
            var lower = network.LowerLayers[0];
            var candidates = new List<(Vector2i Hole, Vector2i Exit)>();
            foreach (var local in generated.Tiles)
            {
                var hole = local + origin;
                if (!siteTiles.Contains(hole) || !Walkable(ground, grid, hole) || !Walkable(generated.Grid.Owner, generated.Grid.Comp, local))
                    continue;

                foreach (var step in new[] { new Vector2i(0, 1), new Vector2i(0, -1), new Vector2i(1, 0), new Vector2i(-1, 0) })
                {
                    var exit = hole + step;
                    if (!siteTiles.Contains(exit) || !Walkable(ground, grid, exit))
                        continue;

                    candidates.Add((hole, exit));
                    break;
                }
            }

            if (candidates.Count == 0)
                return shafts;

            _random.Shuffle(candidates);
            var chosen = new List<(Vector2i Hole, Vector2i Exit)>();
            foreach (var candidate in candidates)
            {
                if (chosen.Count == 2)
                    break;

                var apart = true;
                foreach (var other in chosen)
                {
                    var delta = other.Hole - candidate.Hole;
                    if (delta.X * delta.X + delta.Y * delta.Y < 36)
                        apart = false;
                }

                if (apart)
                    chosen.Add(candidate);
            }

            if (chosen.Count == 0)
                chosen.Add(candidates[0]);

            var lowerTiles = generated.Tiles.Select(tile => tile + origin).ToHashSet();
            if (TryComp<BiomeComponent>(lower, out var lowerBiome))
            {
                ClearForCity(lower, lowerGrid, lowerTiles);
                _biome.WfPinTiles((lower, lowerBiome), lowerTiles);
            }

            await MergeSiteAsync(lower, lowerGrid, generated.Grid, origin, generated.Footprint, new HashSet<EntityUid>(), new List<uint>());
            EnsureComp<RoofComponent>(lower);
            foreach (var tile in lowerTiles)
                _roof.SetRoof((lower, lowerGrid, null), tile, true);

            foreach (var (hole, exit) in chosen)
            {
                if (!TryCutShaft(ground, grid, cavernGround, lower, lowerGrid, cavern.Mouths.Stairs, hole, exit))
                    continue;

                shafts.Add(hole);
                _roof.SetRoof((lower, lowerGrid, null), hole, false);
            }

            if (shafts.Count == 0)
            {
                Log.Warning($"Basement of {entry.Name} on {ToPrettyString(ground)} had no stairs the ground would open.");
                return shafts;
            }

            var spots = lowerTiles.Where(tile => !shafts.Contains(tile) && Walkable(lower, lowerGrid, tile)).ToList();
            _random.Shuffle(spots);
            foreach (var spot in spots.Take(4))
                Spawn(BasementLoot, _maps.GridTileToLocal(lower, lowerGrid, spot));

            return shafts;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception error) when (!TerminatingOrDeleted(ground))
        {
            Log.Warning($"Basement of {entry.Name} on {ToPrettyString(ground)} was left out: {error.Message}");
            return new HashSet<Vector2i>();
        }
        finally
        {
            if (!TerminatingOrDeleted(generated.Map))
                QueueDel(generated.Map);
        }
    }

    /// <summary>Opens one ground tile onto stairs in the cavern. The floor tile comes back if the ground refuses the hole.</summary>
    private bool TryCutShaft(EntityUid ground, MapGridComponent grid, WFCavernGroundComponent cavernGround, EntityUid lower, MapGridComponent lowerGrid, EntProtoId stairsProto, Vector2i hole, Vector2i exit)
    {
        var previous = _maps.GetTileRef(ground, grid, hole).Tile;
        var doomed = new List<EntityUid>();
        var anchored = _maps.GetAnchoredEntities(ground, grid, hole);
        while (anchored.MoveNext(out var uid))
            doomed.Add(uid.Value);
        foreach (var uid in doomed)
            Del(uid);

        _maps.SetTile(ground, grid, hole, Tile.Empty);
        _roof.SetRoof((ground, grid, null), hole, false);

        var stairs = EntityManager.CreateEntityUninitialized(stairsProto, _maps.GridTileToLocal(lower, lowerGrid, hole));
        var xform = Transform(stairs);
        _transform.SetLocalRotation(stairs, StairsFacing(hole, exit).ToAngle());
        if (!_transform.AnchorEntity((stairs, xform), (lower, lowerGrid), hole)
            || _mouths.TryOpenStairs((ground, cavernGround), hole, exit) != WFCavernStairsRefusal.None)
        {
            Del(stairs);
            _maps.SetTile(ground, grid, hole, previous);
            _roof.SetRoof((ground, grid, null), hole, true);
            return false;
        }

        EntityManager.InitializeAndStartEntity(stairs);
        return true;
    }

    private bool Walkable(EntityUid map, MapGridComponent grid, Vector2i tile)
    {
        return !_maps.GetTileRef(map, grid, tile).Tile.IsEmpty && Unblocked(map, grid, tile);
    }

    /// <summary>Stairs face away from the ground tile they come up onto.</summary>
    private static Robust.Shared.Maths.Direction StairsFacing(Vector2i hole, Vector2i exit)
    {
        var facing = hole - exit;
        if (facing == new Vector2i(0, -1))
            return Robust.Shared.Maths.Direction.South;
        if (facing == new Vector2i(0, 1))
            return Robust.Shared.Maths.Direction.North;
        if (facing == new Vector2i(-1, 0))
            return Robust.Shared.Maths.Direction.West;

        return Robust.Shared.Maths.Direction.East;
    }
}
