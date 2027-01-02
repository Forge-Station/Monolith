using Content.Server._WG.PlanetExpeditions;
using Content.Server._WG.Planets;
using Content.Shared._Forge.PlanetExpeditions;
using Content.Shared._WG.Planets;

namespace Content.Server.Salvage;

/// <summary>
/// Puts the expedition clock on the maps of the planet it runs on.
/// </summary>
public sealed partial class SalvageSystem
{
    private static readonly TimeSpan ForgeTimerInterval = TimeSpan.FromSeconds(1);

    private TimeSpan _forgeNextTimerUpdate;
    private readonly Dictionary<EntityUid, (TimeSpan EndTime, bool Closing)> _forgeTimers = new();
    private readonly List<EntityUid> _forgeStaleTimers = new();

    private void ForgeUpdateExpeditionTimers()
    {
        if (_timing.CurTime < _forgeNextTimerUpdate)
            return;

        _forgeNextTimerUpdate = _timing.CurTime + ForgeTimerInterval;
        _forgeTimers.Clear();

        var missions = EntityQueryEnumerator<WGPlanetExpeditionComponent>();
        while (missions.MoveNext(out _, out var comp))
        {
            // The clock only starts once the crew has arrived.
            if (comp.Active is { Arrived: true } active)
                ForgeCollectTimer(active);
        }

        // Completed missions whose world is still waiting for its clock to run out.
        foreach (var (_, active) in _forgeLingering)
        {
            ForgeCollectTimer(active);
        }

        _forgeStaleTimers.Clear();
        var timers = EntityQueryEnumerator<ForgeExpeditionTimerComponent>();
        while (timers.MoveNext(out var map, out _))
        {
            if (!_forgeTimers.ContainsKey(map))
                _forgeStaleTimers.Add(map);
        }

        foreach (var map in _forgeStaleTimers)
        {
            RemComp<ForgeExpeditionTimerComponent>(map);
        }

        foreach (var (map, (endTime, closing)) in _forgeTimers)
        {
            var timer = EnsureComp<ForgeExpeditionTimerComponent>(map);
            if (timer.EndTime == endTime && timer.Closing == closing)
                continue;

            timer.EndTime = endTime;
            timer.Closing = closing;
            Dirty(map, timer);
        }
    }

    private void ForgeCollectTimer(WGPlanetExpeditionActive active)
    {
        if (CompOrNull<WGPlanetLayerComponent>(active.Ground)?.Network is not { } net ||
            !TryGetEntity(net, out var network) ||
            !TryComp<WGPlanetNetworkComponent>(network, out var comp))
            return;

        ForgeSetTimer(comp.GroundMap, active);
        ForgeSetTimer(comp.OrbitMap, active);

        foreach (var map in comp.Layers)
        {
            ForgeSetTimer(map, active);
        }

        foreach (var map in comp.LowerLayers)
        {
            ForgeSetTimer(map, active);
        }
    }

    private void ForgeSetTimer(EntityUid map, WGPlanetExpeditionActive active)
    {
        if (TerminatingOrDeleted(map))
            return;

        // The planet going away matters more than another crew's mission ending; otherwise the earliest wins.
        if (_forgeTimers.TryGetValue(map, out var current) &&
            (current.Closing && !active.OwnsWorld ||
             current.Closing == active.OwnsWorld && current.EndTime <= active.EndTime))
            return;

        _forgeTimers[map] = (active.EndTime, active.OwnsWorld);
    }
}
