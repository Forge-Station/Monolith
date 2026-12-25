using System.Numerics;
using Content.Server._FarHorizons.StarSystem;
using Content.Server._WF.TradeGoods.Components;
using Robust.Shared.Map;

namespace Content.Server._Forge.SectorSpacing;

/// <summary>
/// Tells whether a spot in the sector is far enough from stations and planets to place something there.
/// </summary>
public sealed partial class SectorSpacingSystem : EntitySystem
{
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private StarSystemMapSystem _starSystem = default!;

    /// <summary>
    /// Metres kept from a planet's centre: its orbit range is 2 km.
    /// </summary>
    public const float PlanetClearance = 3000f;

    public bool ClearOfPlanets(Vector2 position)
    {
        // Read from the round's rules, as points of interest are placed before the map gets its star system.
        var query = AllEntityQuery<StarSystemRuleComponent>();
        while (query.MoveNext(out var rule))
        {
            if (_starSystem.BuildPlanetarySystem(rule.System) is not { } system)
                continue;

            foreach (var planet in system.Planets)
            {
                if (Vector2.Distance(planet.Position, position) < PlanetClearance)
                    return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Whether no station or point of interest is within a distance.
    /// </summary>
    public bool ClearOfStations(MapId map, Vector2 position, float distance)
    {
        var query = AllEntityQuery<WFTradeStationComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out var xform))
        {
            if (xform.MapID == map && Vector2.Distance(_transform.GetWorldPosition(uid), position) < distance)
                return false;
        }

        return true;
    }
}
