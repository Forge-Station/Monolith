using Content.Server.GameTicking.Rules;
using Content.Shared._FarHorizons.StarSystem;
using Content.Shared.GameTicking.Components;
using Robust.Server.GameObjects;

namespace Content.Server._FarHorizons.StarSystem;

public sealed class StarSystemRuleSystem : GameRuleSystem<StarSystemRuleComponent>
{
    [Dependency] private StarSystemMapSystem _starSystem = default!;
    [Dependency] private MapSystem _map = default!;

    protected override void Started(EntityUid uid, StarSystemRuleComponent component, GameRuleComponent gameRule, GameRuleStartedEvent args)
    {
        // Prefer the round's DefaultMap so additional GameMaps loaded at round start don't each spawn their own star system.
        if (_map.TryGetMap(ServerGameTicker.DefaultMap, out var defaultMapUid)
            && TryComp<StarSystemMapComponent>(defaultMapUid.Value, out var defaultMap)
            && defaultMap.System == null
            && defaultMap.StarSystem == null)
        {
            _starSystem.SetSystem((defaultMapUid.Value, defaultMap), component.System);
            return;
        }

        var query = AllEntityQuery<StarSystemMapComponent>();
        while (query.MoveNext(out var mapUid, out var map))
        {
            if (map.System != null || map.StarSystem != null)
                continue;

            _starSystem.SetSystem((mapUid, map), component.System);
            return;
        }
    }
}
