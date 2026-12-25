using System.Diagnostics.CodeAnalysis;
using Content.Server._Forge.Shipyard.Hangar;
using Content.Shared._NF.Shipyard.Prototypes;
using Robust.Shared.Map.Components;
using Robust.Shared.Network;
using Robust.Shared.Player;

namespace Content.Server._WF.RoundSetup;

/// <summary>
/// Forge: a crew launched from the player's account hangar flies the stored grid instead of a fresh copy of the
/// design. The round setup registers the lobby here; <see cref="TryPrepare"/> asks for the hull through
/// <see cref="TryLoadForgeHangarHull"/>.
/// </summary>
public sealed partial class WFShipScenarioSystem
{
    [Dependency] private ShuttleHangarStorageSystem _forgeHangarStorage = default!;
    [Dependency] private Content.Server._WF.Shipyard.UsedShipReinitSystem _forgeHangarReinit = default!;
    [Dependency] private Content.Server._Forge.Persistence.RoundPersistenceSystem _forgeRoundPersistence = default!;

    private readonly Dictionary<int, (NetUserId Owner, Guid Vessel)> _forgeHangarLaunches = new();

    /// <summary>Marks the lobby as launching the owner's stored vessel.</summary>
    public void RegisterForgeHangarLaunch(int lobbyId, NetUserId owner, Guid vessel) =>
        _forgeHangarLaunches[lobbyId] = (owner, vessel);

    public void UnregisterForgeHangarLaunch(int lobbyId) => _forgeHangarLaunches.Remove(lobbyId);

    public void ClearForgeHangarLaunches() => _forgeHangarLaunches.Clear();

    public bool TryGetForgeHangarLaunch(int lobbyId, out NetUserId owner, out Guid vessel)
    {
        if (_forgeHangarLaunches.TryGetValue(lobbyId, out var launch))
        {
            (owner, vessel) = launch;
            return true;
        }

        owner = default;
        vessel = default;
        return false;
    }

    /// <summary>True when any registered lobby other than <paramref name="exceptLobby"/> launches this vessel.</summary>
    public bool IsForgeHangarVesselClaimed(Guid vessel, int exceptLobby = 0)
    {
        foreach (var (lobby, launch) in _forgeHangarLaunches)
        {
            if (lobby != exceptLobby && launch.Vessel == vessel)
                return true;
        }

        return false;
    }

    private bool IsForgeHangarLaunch(int lobbyId) => _forgeHangarLaunches.ContainsKey(lobbyId);

    /// <summary>
    /// Loads the stored grid the same way the shipyard console deploys it: strip the old owner bindings and redo
    /// the map-init work. The caller positions the hull afterwards.
    /// </summary>
    private bool TryLoadForgeHangarHull(int lobbyId, [NotNullWhen(true)] out Entity<MapGridComponent>? loaded)
    {
        loaded = null;
        if (!_forgeHangarLaunches.TryGetValue(lobbyId, out var launch) ||
            !_forgeHangarStorage.TryGetVessel(launch.Owner, launch.Vessel, out var entry) ||
            !_forgeHangarStorage.TryReadGrid(launch.Owner, entry, out var yaml) ||
            !_shipyard.TryAddSavedShip(yaml, out var hull))
        {
            return false;
        }

        if (!TryComp<MapGridComponent>(hull, out var grid))
        {
            Del(hull.Value);
            return false;
        }

        _shipyard.StripForResale(hull.Value, sameOwner: true);
        _forgeHangarReinit.ReinitLoadedShip(hull.Value);
        _forgeRoundPersistence.CleanShip(hull.Value);
        loaded = (hull.Value, grid);
        return true;
    }

    /// <summary>
    /// The account hangar has no price to collect, but <see cref="CompletePurchase"/> only issues a deed to a
    /// paid scenario. No receipts are recorded, so a rollback refunds nothing.
    /// </summary>
    public bool MarkForgeHangarPaid(int lobbyId, ICommonSession host)
    {
        if (!_scenarios.TryGetValue(lobbyId, out var scenario))
            return false;

        if (scenario.Paid > 0)
            return scenario.Buyer?.UserId == host.UserId;

        var price = _prototypes.TryIndex<VesselPrototype>(scenario.Vessel, out var vessel) ? vessel.Price : 0;
        scenario.Paid = Math.Max(1, price);
        scenario.Buyer = host;
        return true;
    }

    /// <summary>The hull prepared for a lobby, before or after launch.</summary>
    public bool TryGetScenarioHull(int lobbyId, out EntityUid hull)
    {
        hull = _scenarios.TryGetValue(lobbyId, out var scenario) ? scenario.Hull : EntityUid.Invalid;
        return hull.Valid && !TerminatingOrDeleted(hull);
    }
}
