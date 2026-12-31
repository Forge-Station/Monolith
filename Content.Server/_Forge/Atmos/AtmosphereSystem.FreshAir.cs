using System.Linq;
using Content.Server.Atmos.Components;
using Content.Shared.Atmos;
using Content.Shared.Atmos.Components;
using Robust.Shared.Map.Components;

namespace Content.Server.Atmos.EntitySystems;

public sealed partial class AtmosphereSystem
{
    /// <summary>The <see cref="AtmosFixMarkerComponent"/> mode for a tile meant to have no air.</summary>
    private const int FreshAirVacuumMarker = 1;

    /// <summary>
    /// Throws away all gas on a grid's tiles and gives every tile ordinary air, like the fixgridatmos command does.
    /// Only the vacuum marker counts: gas chambers get air too.
    /// </summary>
    public void FillWithFreshAir(EntityUid gridUid)
    {
        if (!TryComp(gridUid, out MapGridComponent? mapGrid) ||
            !TryComp(gridUid, out GridAtmosphereComponent? atmos))
        {
            return;
        }

        var grid = new Entity<GridAtmosphereComponent, GasTileOverlayComponent, MapGridComponent, TransformComponent>(
            gridUid, atmos, EnsureComp<GasTileOverlayComponent>(gridUid), mapGrid, Transform(gridUid));
        RebuildGridTiles(grid);

        var markers = GetEntityQuery<AtmosFixMarkerComponent>();
        foreach (var (indices, tile) in atmos.Tiles.ToArray())
        {
            if (tile.Air is not { Immutable: false } air)
                continue;

            air.Clear();
            air.Temperature = Atmospherics.T20C;

            var vacuum = false;
            var anchored = _mapSystem.GetAnchoredEntities(gridUid, mapGrid, indices);
            while (anchored.MoveNext(out var uid))
            {
                vacuum |= markers.TryComp(uid, out var marker) && marker.Mode == FreshAirVacuumMarker;
            }

            if (vacuum)
                continue;

            air.AdjustMoles(Gas.Oxygen, Atmospherics.OxygenMolesStandard);
            air.AdjustMoles(Gas.Nitrogen, Atmospherics.NitrogenMolesStandard);
        }
    }
}
