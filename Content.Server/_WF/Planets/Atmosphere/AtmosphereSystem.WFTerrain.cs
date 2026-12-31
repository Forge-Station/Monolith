using System.Linq;
using Content.Server._WF.Planets.Atmosphere;
using Content.Server.Atmos.Components;
using Content.Shared.Atmos;
using Content.Shared.Atmos.EntitySystems;
using Content.Shared.Atmos.Components;
using Content.Shared._WF.Planets;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;

namespace Content.Server.Atmos.EntitySystems;

public sealed partial class AtmosphereSystem
{
    /// <summary>Gives a planet layer's ground grid an atmosphere that simulates only what is built on it.</summary>
    public void WfAddTerrainAtmosphere(Entity<MapGridComponent> ground, HashSet<int> openTiles)
    {
        var terrain = EnsureComp<WFTerrainAtmosphereComponent>(ground);
        terrain.OpenTiles.UnionWith(openTiles);

        var atmos = EnsureComp<GridAtmosphereComponent>(ground);

        // Startup queued every loaded tile; only what is already built needs a look.
        atmos.InvalidatedCoords.Clear();
        var tiles = _map.GetAllTiles(ground, ground.Comp);

        while (tiles.MoveNext(out var tile))
        {
            if (!terrain.OpenTiles.Contains(tile.Value.Tile.TypeId))
                atmos.InvalidatedCoords.Add(tile.Value.GridIndices);
        }
    }

    /// <summary>
    /// Whether any tile in a tile box of a planet layer, corners included, is built on: one the layer's atmosphere
    /// simulates rather than leaves to the planet's air.
    /// </summary>
    public bool WfHasBuiltTile(EntityUid grid, Vector2i from, Vector2i to)
    {
        if (!WfIsTerrain(grid) || !_atmosQuery.TryComp(grid, out var atmos))
            return false;

        var tiles = atmos.Tiles;

        for (var x = from.X; x <= to.X; x++)
        for (var y = from.Y; y <= to.Y; y++)
        {
            if (tiles.TryGetValue(new Vector2i(x, y), out var tile) && !tile.NoGridTile)
                return true;
        }

        return false;
    }

    /// <summary>
    /// Takes the smoke, the missing oxygen and the heat a fire left out of a tracked tile on a planet layer, back to the
    /// map's air. Bare ground shares that air already.
    /// </summary>
    public void WfRestoreBurntAir(EntityUid grid, Vector2i index)
    {
        if (!WfIsTerrain(grid) || !_atmosQuery.TryComp(grid, out var atmos)
            || !atmos.Tiles.TryGetValue(index, out var tile) || tile.Air is not { Immutable: false } air
            || !TryComp<MapAtmosphereComponent>(Transform(grid).MapUid, out var map) || map.Space
            || map.Mixture.Volume <= 0f)
        {
            return;
        }

        var scale = air.Volume / map.Mixture.Volume;
        var oxygen = map.Mixture.GetMoles(Gas.Oxygen) * scale;

        if (air.GetMoles(Gas.Oxygen) < oxygen)
            air.SetMoles(Gas.Oxygen, oxygen);

        air.SetMoles(Gas.Smoke, MathF.Min(air.GetMoles(Gas.Smoke), map.Mixture.GetMoles(Gas.Smoke) * scale));

        if (air.Temperature > map.Mixture.Temperature)
            air.Temperature = map.Mixture.Temperature;

        tile.Hotspot = new Hotspot();
    }

    /// <summary>Whether the grid is a planet layer's ground.</summary>
    private bool WfIsTerrain(EntityUid grid)
    {
        return HasComp<WFTerrainAtmosphereComponent>(grid);
    }

    /// <summary>Whether a tile is a planet layer's bare ground, which shares the map's air instead of holding its own.</summary>
    private bool WfIsBareGround(EntityUid grid, Tile tile)
    {
        return TryComp<WFTerrainAtmosphereComponent>(grid, out var terrain) && terrain.OpenTiles.Contains(tile.TypeId);
    }

    /// <summary>Whether a tile is bare or missing ground of a planet layer that atmos isn't tracking, so nothing needs revalidating.</summary>
    private bool WfIsUntrackedGround(EntityUid grid, Vector2i index)
    {
        if (!TryComp<WFTerrainAtmosphereComponent>(grid, out var terrain)
            || !_atmosQuery.TryComp(grid, out var atmos)
            || atmos.Tiles.ContainsKey(index)
            || !TryComp<MapGridComponent>(grid, out var mapGrid))
        {
            return false;
        }

        return !_map.TryGetTile(mapGrid, index, out var tile) || tile.IsEmpty || terrain.OpenTiles.Contains(tile.TypeId);
    }

    /// <summary>
    /// Fills a tile newly built on a planet layer with the map's air instead of a vacuum. A tile that only had a wall
    /// taken off it draws from its neighbours, and gets the map's air when it has none.
    /// </summary>
    private void WfFillTerrainTile(
        Entity<GridAtmosphereComponent, GasTileOverlayComponent, MapGridComponent, TransformComponent> ent,
        TileAtmosphere tile,
        AirtightData airtight)
    {
        // FixVacuum has already drawn from the neighbours.
        if (airtight.FixVacuum || tile.Air is not { Immutable: false } air)
            return;

        /// Forge-Change-Start: this used to copy the neighbours' gas, duplicating it each time a wall came down.
        if (tile.AirShunted && tile.AdjacentTiles.Any(adjacent => adjacent?.Air != null))
        {
            GridFixTileVacuum(tile);
            return;
        }
        /// Forge-Change-End

        if (!WfIsTerrain(ent))
        {
            // A grid off the ground, such as a city's upper level, gets its atmosphere only once it is big enough, every
            // tile at once; without this its sealed rooms start as a vacuum. Orbit's air is space, so it stays empty.
            if (ent.Comp4.MapUid is { } layer && HasComp<WFPlanetLayerComponent>(layer))
                WfFillFromMap(ent, air);

            return;
        }

        WfFillFromMap(ent, air);
    }

    /// <summary>Gives a tile's air the grid's map air, scaled to the tile's volume, unless the map is space.</summary>
    private void WfFillFromMap(Entity<GridAtmosphereComponent, GasTileOverlayComponent, MapGridComponent, TransformComponent> ent, GasMixture air)
    {
        if (!TryComp<MapAtmosphereComponent>(ent.Comp4.MapUid, out var map) || map.Space)
            return;

        var volume = air.Volume;
        air.CopyFrom(map.Mixture);

        if (map.Mixture.Volume > 0f && !MathHelper.CloseTo(volume, map.Mixture.Volume))
            air.Multiply(volume / map.Mixture.Volume);

        air.Volume = volume;
    }
}
