using Content.Server._WF.SectorControl.Systems;
using Content.Server.StationEvents.Events;
using Content.Shared.GameTicking.Components;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.Server._Forge.Leviathans;

/// <summary>
/// Spawns an AI leviathan in deep space far from the sector centre (default 40–120 km), not beside stations.
/// </summary>
[RegisterComponent]
public sealed partial class ForgeSpaceMobSpawnRuleComponent : Component
{
    [DataField(required: true)]
    public EntProtoId Prototype;

    /// <summary>Minimum distance from map origin, in metres.</summary>
    [DataField]
    public float MinDistance = 40000f;

    /// <summary>Maximum distance from map origin, in metres.</summary>
    [DataField]
    public float MaxDistance = 120000f;
}

public sealed partial class ForgeSpaceMobSpawnRule : StationEventSystem<ForgeSpaceMobSpawnRuleComponent>
{
    [Dependency] private readonly WFSectorTerritorySystem _territory = default!;

    protected override void Started(
        Entity<ForgeSpaceMobSpawnRuleComponent, GameRuleComponent> rule,
        ref GameRuleStartedEvent args)
    {
        base.Started(rule, ref args);

        var map = _territory.SectorMap;
        if (map == MapId.Nullspace || !MapSystem.MapExists(map))
            return;

        var min = MathF.Max(0f, rule.Comp1.MinDistance);
        var max = MathF.Max(min, rule.Comp1.MaxDistance);
        var distance = RobustRandom.NextFloat(min, max);
        var angle = RobustRandom.NextAngle();
        var position = angle.ToVec() * distance;
        Spawn(rule.Comp1.Prototype, new MapCoordinates(position, map));
    }
}
