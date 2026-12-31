using Content.Server._Forge.PlanetExpeditions;
using Content.Server._WF.PlanetExpeditions;
using Content.Server._WF.Planets;
using Content.Server._WF.Planets.Hop;
using Content.Shared._CE.ZLevels.Core.Components;
using Content.Shared.Ghost;
using Content.Shared.Mind.Components;
using Content.Shared.Mobs.Components;

namespace Content.Server.Salvage;

/// <summary>
/// A world spawned for a claim is not torn down under the crew as soon as the objectives are done: it stays for up
/// to an hour, while the station is already free to claim the next one. Such a world takes no new arrivals, is
/// deleted once it has stood empty for a couple of minutes, and never while a player is on it or in its orbit.
/// </summary>
public sealed partial class SalvageSystem
{
    private static readonly TimeSpan ForgeWorldWarning = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan ForgeWorldRecheck = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan ForgeWorldLifetime = TimeSpan.FromHours(1);
    private static readonly TimeSpan ForgeWorldEmptyDelay = TimeSpan.FromMinutes(2);

    private readonly List<(EntityUid Station, WFPlanetExpeditionActive Active)> _forgeLingering = new();
    private readonly HashSet<EntityUid> _forgeWarnedWorlds = new();

    /// <summary>Worlds past their time that are only waiting for the players to leave.</summary>
    private readonly HashSet<EntityUid> _forgeHeldWorlds = new();

    /// <summary>Since when each waiting world has had nobody on it.</summary>
    private readonly Dictionary<EntityUid, TimeSpan> _forgeEmptySince = new();

    private TimeSpan _forgeNextWorldRecheck;

    private void ForgeClearLingeringWorlds()
    {
        _forgeLingering.Clear();
        _forgeWarnedWorlds.Clear();
        _forgeHeldWorlds.Clear();
        _forgeEmptySince.Clear();
        _forgeNextWorldRecheck = TimeSpan.Zero;
    }

    private void ForgeKeepWorld(EntityUid station, WFPlanetExpeditionActive active)
    {
        var latest = _timing.CurTime + ForgeWorldLifetime;
        if (active.EndTime > latest)
            active.EndTime = latest;

        _forgeLingering.Add((station, active));
        ForgeCloseWorld(active);

        var minutes = (int) Math.Ceiling(Math.Max(0, (active.EndTime - _timing.CurTime).TotalMinutes));
        WfAnnounce(station, active, Loc.GetString("forge-expedition-world-stays", ("minutes", minutes)));
    }

    private void ForgeUpdateLingeringWorlds()
    {
        ForgeUpdateExpeditionTimers();

        var recheck = _timing.CurTime >= _forgeNextWorldRecheck;
        if (recheck)
            _forgeNextWorldRecheck = _timing.CurTime + ForgeWorldRecheck;

        for (var i = _forgeLingering.Count - 1; i >= 0; i--)
        {
            var (station, active) = _forgeLingering[i];
            var remaining = active.EndTime - _timing.CurTime;

            if (remaining > TimeSpan.Zero
                && remaining < ForgeWorldWarning
                && _forgeWarnedWorlds.Add(active.Network))
            {
                ForgeAnnounceWorld(station, active, Loc.GetString("forge-expedition-world-closing",
                    ("minutes", (int) ForgeWorldWarning.TotalMinutes)));
            }

            if (!recheck)
                continue;

            if (ForgeWorldInUse(active))
            {
                _forgeEmptySince.Remove(active.Network);
                if (remaining <= TimeSpan.Zero)
                    ForgeAnnounceHeld(station, active);

                continue;
            }

            if (!_forgeEmptySince.TryGetValue(active.Network, out var emptySince))
                _forgeEmptySince[active.Network] = emptySince = _timing.CurTime;

            // Empty: gone after a short wait, or at once when its hour is already over.
            if (remaining > TimeSpan.Zero && _timing.CurTime - emptySince < ForgeWorldEmptyDelay)
                continue;

            _forgeLingering.RemoveAt(i);
            _forgeEmptySince.Remove(active.Network);
            _forgeWarnedWorlds.Remove(active.Network);
            _forgeHeldWorlds.Remove(active.Network);
            ForgeDeleteWorld(active);
        }
    }

    /// <summary>Deletes a claim's own world now, or keeps it until the last player has left it.</summary>
    private void ForgeDisposeWorld(EntityUid station, WFPlanetExpeditionActive active)
    {
        // A borrowed sector world always stays.
        if (!active.OwnsWorld)
            return;

        if (!ForgeWorldInUse(active))
        {
            ForgeDeleteWorld(active);
            return;
        }

        active.EndTime = _timing.CurTime;
        _forgeLingering.Add((station, active));
        ForgeCloseWorld(active);
        ForgeAnnounceHeld(station, active);
    }

    private void ForgeCloseWorld(WFPlanetExpeditionActive active)
    {
        if (TryComp<WFPlanetNetworkComponent>(active.Network, out var network) && !TerminatingOrDeleted(network.OrbitMap))
            EnsureComp<ForgeClosedWorldComponent>(network.OrbitMap);
    }

    private void ForgeAnnounceHeld(EntityUid station, WFPlanetExpeditionActive active)
    {
        if (_forgeHeldWorlds.Add(active.Network))
            ForgeAnnounceWorld(station, active, Loc.GetString("forge-expedition-world-held"));
    }

    /// <summary>The claiming station may be gone by now: a sold ship leaves its world behind.</summary>
    private void ForgeAnnounceWorld(EntityUid station, WFPlanetExpeditionActive active, string text)
    {
        if (!TerminatingOrDeleted(station))
            WfAnnounce(station, active, text);
    }

    /// <summary>True when this claim spawned the body and still has to delete it.</summary>
    private bool ForgeWorldDoomed(EntityUid body)
    {
        foreach (var (_, active) in _forgeLingering)
        {
            if (active.OwnsWorld && active.Body == body)
                return true;
        }

        return false;
    }

    /// <summary>
    /// Whether deleting the world would hurt anyone: another claim flies to it, or a player is on one of its layers,
    /// falling or climbing between them, or aboard a hull hopping into them.
    /// </summary>
    private bool ForgeWorldInUse(WFPlanetExpeditionActive active)
    {
        var claims = EntityQueryEnumerator<WFPlanetExpeditionComponent>();
        while (claims.MoveNext(out var claim))
        {
            if (claim.Active is { } other && other != active && other.Network == active.Network)
                return true;
        }

        if (!TryComp<WFPlanetNetworkComponent>(active.Network, out var network))
            return false;

        var maps = new HashSet<EntityUid>(network.Layers);
        maps.UnionWith(network.LowerLayers);
        maps.Add(network.GroundMap);
        maps.Add(network.OrbitMap);

        var transits = AllEntityQuery<CEZTransitMapComponent>();
        while (transits.MoveNext(out var uid, out var transit))
        {
            if (transit.LowerMap is { } lower && maps.Contains(lower)
                || transit.UpperMap is { } upper && maps.Contains(upper))
                maps.Add(uid);
        }

        bool OnWorld(TransformComponent xform)
        {
            if (xform.MapUid is { } map && maps.Contains(map))
                return true;

            return TryComp<WFPlanetHopComponent>(xform.GridUid, out var hop) && maps.Contains(hop.TargetMap);
        }

        // Connected players, alive or not; a ghost loses nothing with the world.
        foreach (var session in _wfPlayers.Sessions)
        {
            if (session.AttachedEntity is { } player && !HasComp<GhostComponent>(player) && OnWorld(Transform(player)))
                return true;
        }

        // Living characters whose player has dropped out.
        var minds = AllEntityQuery<MindContainerComponent, MobStateComponent, TransformComponent>();
        while (minds.MoveNext(out var uid, out var mind, out var mobState, out var xform))
        {
            if (mind.HasMind && !_mobState.IsDead(uid, mobState) && OnWorld(xform))
                return true;
        }

        return false;
    }

    private void ForgeDeleteWorld(WFPlanetExpeditionActive active)
    {
        // A borrowed sector world always stays.
        if (!active.OwnsWorld)
            return;

        if (active.Network != default && !TerminatingOrDeleted(active.Network))
            _wfNetworks.DeleteNetwork(active.Network);

        if (active.Body != default && !TerminatingOrDeleted(active.Body))
            QueueDel(active.Body);
    }
}
