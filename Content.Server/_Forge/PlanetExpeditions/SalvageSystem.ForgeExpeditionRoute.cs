using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using Content.Server._Forge.PlanetExpeditions;
using Content.Server._WF.PlanetExpeditions;
using Content.Server._WF.PlanetPois;
using Content.Server._WF.Planets.Hop;
using Content.Server.NPC.HTN;
using Content.Server.Shuttles.Components;
using Content.Shared.CCVar;
using Content.Shared._Forge.PlanetExpeditions;
using Content.Shared._WF.Planets;
using Content.Shared.Shuttles.Components;
using Robust.Shared.Map;

namespace Content.Server.Salvage;

/// <summary>
/// Forge: flies a claimed planet expedition's hull to its world. Once the site is armed the helm's autopilot flies the
/// hull across the sector into the world's orbit zone (an FTL jump only when the hull has no autopilot), then the hull
/// hops into orbit right above the site, where the crew starts the descent themselves. Anything that blocks the route
/// is radioed and retried; after a few failures, or when the pilot takes the stick, the crew flies.
/// </summary>
public sealed partial class SalvageSystem
{
    [Dependency] private WFPlanetHopSystem _forgeHop = default!;

    private static readonly TimeSpan ForgeRouteCheckInterval = TimeSpan.FromSeconds(0.25);
    private static readonly TimeSpan ForgeRouteRetryDelay = TimeSpan.FromSeconds(5);

    /// <summary>Failed jumps or orbit hops before the route is left to the pilot.</summary>
    private const int ForgeRouteMaxFailures = 4;

    /// <summary>How deep into the world's orbit range the jump drops the hull, as a fraction of the range.</summary>
    private const float ForgeRouteArrivalDepth = 0.6f;

    /// <summary>Hyperspace seconds per kilometre of the jump, clamped to <see cref="ForgeRouteMinTravel"/>..<see cref="ForgeRouteMaxTravel"/>.</summary>
    private const float ForgeRouteSecondsPerKm = 1.25f;

    private const float ForgeRouteMinTravel = 10f;
    private const float ForgeRouteMaxTravel = 30f;

    private TimeSpan _forgeRouteNextCheck;

    /// <summary>Starts flying the console's hull to the station's claimed world once its site is armed.</summary>
    private void ForgePlotExpeditionRoute(EntityUid station, EntityUid console, WFPlanetExpeditionActive active)
    {
        if (Transform(console).GridUid is not { } hull || !HasComp<ShuttleComponent>(hull))
            return;

        ForgeMarkExpeditionTarget(station, hull, active);

        var route = EnsureComp<ForgeExpeditionRouteComponent>(station);
        route.Hull = hull;
        route.Stage = ForgeExpeditionRouteStage.Plotting;
        route.NextAttempt = _timing.CurTime;
        route.Failures = 0;
        route.LastRefusal = null;
    }

    private void ForgeUpdateExpeditionRoutes()
    {
        if (_timing.CurTime < _forgeRouteNextCheck)
            return;

        _forgeRouteNextCheck = _timing.CurTime + ForgeRouteCheckInterval;

        var query = EntityQueryEnumerator<ForgeExpeditionRouteComponent, WFPlanetExpeditionComponent>();
        while (query.MoveNext(out var station, out var route, out var expedition))
        {
            if (expedition.Active is not { } active
                || active.Arrived
                || TerminatingOrDeleted(route.Hull)
                || !TryComp<ShuttleComponent>(route.Hull, out var shuttle))
            {
                ForgeSetAutopilotMark(route.Hull, null);
                RemCompDeferred<ForgeExpeditionRouteComponent>(station);
                continue;
            }

            // The world is still forming or the site is not armed yet.
            if (active.PendingArm || active.SiteIndex < 0)
                continue;

            if (!ForgeTryGetRouteTarget(active, out var orbitMap, out var orbitRange, out var siteMiddle, out var siteName))
            {
                ForgeSetAutopilotMark(route.Hull, null);
                RemCompDeferred<ForgeExpeditionRouteComponent>(station);
                continue;
            }

            Entity<ShuttleComponent> hull = (route.Hull, shuttle);
            ForgeUpdateExpeditionTarget(route.Hull, siteName, siteMiddle);
            switch (route.Stage)
            {
                case ForgeExpeditionRouteStage.Plotting:
                    ForgeRoutePlot(station, route, active, hull, orbitMap, orbitRange);
                    break;
                case ForgeExpeditionRouteStage.Cruising:
                    ForgeRouteCruise(station, route, active, hull, orbitRange);
                    break;
                case ForgeExpeditionRouteStage.Jumping:
                    ForgeRouteInsert(station, route, active, hull, orbitMap, orbitRange, siteMiddle);
                    break;
                case ForgeExpeditionRouteStage.Inserting:
                    ForgeRouteCheckOrbit(station, route, active, orbitMap, siteName);
                    break;
            }
        }
    }

    /// <summary>Jumps the hull to the edge of the world's orbit, or goes straight to the orbit hop when already there.</summary>
    private void ForgeRoutePlot(
        EntityUid station,
        ForgeExpeditionRouteComponent route,
        WFPlanetExpeditionActive active,
        Entity<ShuttleComponent> hull,
        EntityUid orbitMap,
        float orbitRange)
    {
        if (_timing.CurTime < route.NextAttempt)
            return;

        var hullXform = Transform(hull);

        // Already in this world's orbit or below it: nothing to fly.
        if (hullXform.MapUid is { } hullMap && ForgeOnWorld(hullMap, orbitMap))
        {
            if (hullMap == orbitMap)
                route.Stage = ForgeExpeditionRouteStage.Inserting;
            else
                RemCompDeferred<ForgeExpeditionRouteComponent>(station);

            return;
        }

        var bodyXform = Transform(active.Body);
        if (hullXform.MapUid == null || hullXform.MapUid != bodyXform.MapUid)
        {
            ForgeRouteRefused(station, route, active, Loc.GetString("forge-expedition-route-not-in-sector"));
            return;
        }

        if (_forgeHop.IsBusy(hull))
        {
            route.NextAttempt = _timing.CurTime + TimeSpan.FromSeconds(1);
            return;
        }

        var bodyPos = _transform.GetWorldPosition(bodyXform);
        var hullPos = _transform.GetWorldPosition(hullXform);
        var offset = hullPos - bodyPos;
        var distance = offset.Length();

        // Close enough to hop in without a jump.
        if (distance <= orbitRange * 0.9f)
        {
            route.Stage = ForgeExpeditionRouteStage.Jumping;
            return;
        }

        var direction = distance > 0.01f ? offset / distance : Vector2.UnitY;
        var target = bodyPos + direction * orbitRange * ForgeRouteArrivalDepth;
        var jump = (target - hullPos).Length();

        // Sublight first: the helm's own autopilot flies the hull across the sector. FTL only when the hull has none.
        if (ForgeTryGetAutopilot(hull, out var helm))
        {
            var helmComp = Comp<ShuttleConsoleComponent>(helm.Owner);
            helm.Comp.Blackboard.SetValue(helmComp.AutopilotTargetKey, new EntityCoordinates(bodyXform.MapUid.Value, target));
            helm.Comp.Blackboard.Remove<Angle>(helmComp.AutopilotRotationKey);

            route.Helm = helm.Owner;
            route.Stage = ForgeExpeditionRouteStage.Cruising;
            route.LastRefusal = null;
            ForgeSetAutopilotMark(hull, target);
            WfAnnounce(station, active, Loc.GetString("forge-expedition-route-cruise",
                ("world", Name(active.Body)),
                ("km", MathF.Round(jump / 1000f, 1))));
            return;
        }

        if (!_shuttle.CanFTL(hull, out var reason))
        {
            ForgeRouteRefused(station, route, active, reason);
            return;
        }

        // Arrive bow-on to the world, as if diving for it.
        var facing = new Angle(bodyPos - target) - Math.PI / 2;
        var travel = Math.Clamp(jump / 1000f * ForgeRouteSecondsPerKm, ForgeRouteMinTravel, ForgeRouteMaxTravel);

        _shuttle.FTLToCoordinates(hull, hull.Comp, new EntityCoordinates(bodyXform.MapUid.Value, target), facing,
            hyperspaceTime: travel);

        if (!HasComp<FTLComponent>(hull))
        {
            ForgeRouteRefused(station, route, active, Loc.GetString("forge-expedition-route-jump-refused"));
            return;
        }

        route.Stage = ForgeExpeditionRouteStage.Jumping;
        route.LastRefusal = null;
        WfAnnounce(station, active, Loc.GetString("forge-expedition-route-jump",
            ("world", Name(active.Body)),
            ("km", MathF.Round(jump / 1000f, 1)),
            ("seconds", (int) MathF.Ceiling(_shuttle.DefaultStartupTime + travel))));
    }

    /// <summary>
    /// The autopilot is flying: once it has brought the hull into the world's orbit zone and stopped, the hop takes
    /// over. A pilot taking the stick ends the autopilot; then the crew flies the rest and enters orbit themselves.
    /// </summary>
    private void ForgeRouteCruise(
        EntityUid station,
        ForgeExpeditionRouteComponent route,
        WFPlanetExpeditionActive active,
        Entity<ShuttleComponent> hull,
        float orbitRange)
    {
        if (!TryComp<HTNComponent>(route.Helm, out var htn)
            || !TryComp<ShuttleConsoleComponent>(route.Helm, out var helm)
            || Transform(route.Helm).GridUid != hull.Owner)
        {
            // The helm is gone: plot again, which falls back to FTL if nothing else can fly.
            ForgeSetAutopilotMark(hull, null);
            route.Stage = ForgeExpeditionRouteStage.Plotting;
            return;
        }

        if (htn.Blackboard.ContainsKey(helm.AutopilotTargetKey))
            return;

        // The autopilot has let go, whether it arrived or not.
        ForgeSetAutopilotMark(hull, null);

        var hullPos = _transform.GetWorldPosition(hull);
        var bodyPos = _transform.GetWorldPosition(active.Body);
        if (Transform(hull).MapUid == Transform(active.Body).MapUid
            && (hullPos - bodyPos).Length() <= orbitRange * 0.95f)
        {
            route.Stage = ForgeExpeditionRouteStage.Jumping;
            return;
        }

        // The autopilot let go short of the world: someone took the stick.
        RemCompDeferred<ForgeExpeditionRouteComponent>(station);
        WfAnnounce(station, active, Loc.GetString("forge-expedition-route-pilot-took-over", ("world", Name(active.Body))));
    }

    /// <summary>A helm on the hull with the Mono autopilot.</summary>
    private bool ForgeTryGetAutopilot(EntityUid hull, out Entity<HTNComponent> helm)
    {
        // The autopilot is an NPC: with NPCs off it would never move, so fall back to FTL.
        if (!_cfgManager.GetCVar(CCVars.NPCEnabled))
        {
            helm = default;
            return false;
        }

        var query = EntityQueryEnumerator<ShuttleConsoleComponent, HTNComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out var htn, out var xform))
        {
            if (xform.GridUid != hull || !xform.Anchored)
                continue;

            helm = (uid, htn);
            return true;
        }

        helm = default;
        return false;
    }

    /// <summary>Marks the claiming hull with its world, so the helm shows the zone and the crew gets hints.</summary>
    private void ForgeMarkExpeditionTarget(EntityUid station, EntityUid hull, WFPlanetExpeditionActive active)
    {
        var target = EnsureComp<ForgeExpeditionTargetComponent>(hull);
        target.Station = station;
        target.Body = GetNetEntity(active.Body);
        target.World = Name(active.Body);
        target.Site = null;
        target.Autopilot = null;
        Dirty(hull, target);
    }

    /// <summary>Shows the helm where its autopilot is heading.</summary>
    private void ForgeSetAutopilotMark(EntityUid hull, Vector2? destination)
    {
        if (!TryComp<ForgeExpeditionTargetComponent>(hull, out var target) || target.Autopilot == destination)
            return;

        target.Autopilot = destination;
        Dirty(hull, target);
    }

    /// <summary>Fills in the site once it is armed.</summary>
    private void ForgeUpdateExpeditionTarget(EntityUid hull, string siteName, Vector2 siteMiddle)
    {
        if (!TryComp<ForgeExpeditionTargetComponent>(hull, out var target) || target.Site == siteName)
            return;

        target.Site = siteName;
        target.SitePosition = siteMiddle;
        Dirty(hull, target);
    }

    /// <summary>The mission is over: no hull keeps its marks.</summary>
    private void ForgeClearExpeditionTarget(EntityUid station)
    {
        var query = EntityQueryEnumerator<ForgeExpeditionTargetComponent>();
        while (query.MoveNext(out var uid, out var target))
        {
            if (target.Station == station)
                RemCompDeferred<ForgeExpeditionTargetComponent>(uid);
        }

        // An autopilot still flying for this mission is called off.
        if (TryComp<ForgeExpeditionRouteComponent>(station, out var route)
            && route.Stage == ForgeExpeditionRouteStage.Cruising
            && TryComp<HTNComponent>(route.Helm, out var htn)
            && TryComp<ShuttleConsoleComponent>(route.Helm, out var helm))
        {
            htn.Blackboard.Remove<EntityCoordinates>(helm.AutopilotTargetKey);
        }
    }

    /// <summary>After the jump: hops the hull from the sector into orbit right above the site.</summary>
    private void ForgeRouteInsert(
        EntityUid station,
        ForgeExpeditionRouteComponent route,
        WFPlanetExpeditionActive active,
        Entity<ShuttleComponent> hull,
        EntityUid orbitMap,
        float orbitRange,
        Vector2 siteMiddle)
    {
        if (_timing.CurTime < route.NextAttempt || _forgeHop.IsBusy(hull))
            return;

        var hullXform = Transform(hull);
        var bodyXform = Transform(active.Body);

        if (hullXform.MapUid == orbitMap)
        {
            route.Stage = ForgeExpeditionRouteStage.Inserting;
            return;
        }

        // The jump went somewhere else, or the pilot flew off: plot again.
        if (hullXform.MapUid != bodyXform.MapUid
            || (_transform.GetWorldPosition(hullXform) - _transform.GetWorldPosition(bodyXform)).Length() > orbitRange)
        {
            route.Stage = ForgeExpeditionRouteStage.Plotting;
            ForgeRouteRefused(station, route, active, Loc.GetString("forge-expedition-route-off-course"));
            return;
        }

        if (!_forgeHop.TryStart(hull, orbitMap, siteMiddle, active.Body, true, out var reason))
        {
            ForgeRouteRefused(station, route, active, reason);
            return;
        }

        route.Stage = ForgeExpeditionRouteStage.Inserting;
        route.LastRefusal = null;
        WfAnnounce(station, active, Loc.GetString("forge-expedition-route-orbit", ("world", Name(active.Body))));
    }

    /// <summary>The hop is over: the hull is parked in orbit over the site and the descent is the crew's.</summary>
    private void ForgeRouteCheckOrbit(
        EntityUid station,
        ForgeExpeditionRouteComponent route,
        WFPlanetExpeditionActive active,
        EntityUid orbitMap,
        string siteName)
    {
        if (_forgeHop.IsHopping(route.Hull))
            return;

        if (Transform(route.Hull).MapUid != orbitMap)
        {
            // The hop was cut short; try it again from wherever the hull is.
            route.Stage = ForgeExpeditionRouteStage.Jumping;
            route.NextAttempt = _timing.CurTime + ForgeRouteRetryDelay;
            return;
        }

        RemCompDeferred<ForgeExpeditionRouteComponent>(station);
        WfAnnounce(station, active, Loc.GetString("forge-expedition-route-in-orbit",
            ("world", Name(active.Body)),
            ("site", Loc.GetString(siteName))));
    }

    /// <summary>Radios why the route is held up (once per reason) and retries later, or gives it to the pilot.</summary>
    private void ForgeRouteRefused(EntityUid station, ForgeExpeditionRouteComponent route, WFPlanetExpeditionActive active, string reason)
    {
        route.Failures++;
        route.NextAttempt = _timing.CurTime + ForgeRouteRetryDelay;

        if (route.Failures >= ForgeRouteMaxFailures)
        {
            RemCompDeferred<ForgeExpeditionRouteComponent>(station);
            WfAnnounce(station, active, Loc.GetString("forge-expedition-route-manual",
                ("world", Name(active.Body)),
                ("reason", reason)));
            return;
        }

        if (route.LastRefusal == reason)
            return;

        route.LastRefusal = reason;
        WfAnnounce(station, active, Loc.GetString("forge-expedition-route-held", ("reason", reason)));
    }

    /// <summary>The world's orbit layer and range, and the site's middle and name.</summary>
    private bool ForgeTryGetRouteTarget(
        WFPlanetExpeditionActive active,
        out EntityUid orbitMap,
        out float orbitRange,
        out Vector2 siteMiddle,
        [NotNullWhen(true)] out string? siteName)
    {
        orbitMap = default;
        orbitRange = 0f;
        siteMiddle = default;
        siteName = null;

        if (TerminatingOrDeleted(active.Body)
            || !TryComp<WFSectorPlanetComponent>(active.Body, out var sector)
            || !TryGetEntity(sector.OrbitMap, out var orbit)
            || !TryComp<WFOrbitLayerComponent>(orbit, out var orbitComp)
            || !TryComp<WFPlanetPoiComponent>(active.Ground, out var record)
            || (uint) active.SiteIndex >= (uint) record.Sites.Count)
        {
            return false;
        }

        var site = record.Sites[active.SiteIndex];
        orbitMap = orbit.Value;
        orbitRange = orbitComp.Range;
        siteMiddle = new Vector2((site.Bounds.Left + site.Bounds.Right) / 2f, (site.Bounds.Bottom + site.Bounds.Top) / 2f);
        siteName = site.Name;
        return true;
    }

    /// <summary>True when a map is this world's orbit layer or one of the layers below it.</summary>
    private bool ForgeOnWorld(EntityUid map, EntityUid orbitMap)
    {
        if (map == orbitMap)
            return true;

        var network = CompOrNull<WFPlanetLayerComponent>(orbitMap)?.Network;
        return network != null && CompOrNull<WFPlanetLayerComponent>(map)?.Network == network;
    }
}
