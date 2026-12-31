using Content.Server.Salvage.Expeditions;
using Content.Server.Shuttles.Components;
using Content.Shared.Salvage.Expeditions;
using Content.Shared.Shuttles.Components;
using Content.Shared.Station.Components;

namespace Content.Server.Salvage;

/// <summary>
/// A console sends its claim buttons out disabled while the station's grid is in FTL or cooling down. Nothing else
/// tells it when that ends, so those boards are sent again here.
/// </summary>
public sealed partial class SalvageSystem
{
    private readonly HashSet<EntityUid> _forgeFtlLocked = new();
    private readonly List<EntityUid> _forgeFtlReleased = new();

    private void ForgeUpdateFtlLockedBoards()
    {
        if (_forgeFtlLocked.Count == 0)
            return;

        _forgeFtlReleased.Clear();
        foreach (var station in _forgeFtlLocked)
        {
            if (TryComp<StationDataComponent>(station, out var stationData)
                && _station.GetLargestGrid((station, stationData)) is { } grid
                && HasComp<FTLComponent>(grid))
            {
                continue;
            }

            _forgeFtlReleased.Add(station);
        }

        foreach (var station in _forgeFtlReleased)
        {
            _forgeFtlLocked.Remove(station);

            if (TryComp<SalvageExpeditionDataComponent>(station, out var data))
                UpdateConsoles(station, data);
        }
    }
}
