using Content.Shared._WG.GroundCover;
using Robust.Shared.Player;

namespace Content.Server._WG.GroundCover;

/// <summary>Snow slowdown and footsteps from the depths clients were sent, as each player's client has them.</summary>
public sealed class WGSnowSlowSystem : SharedWGSnowSlowSystem
{
    [Dependency] private WGGroundCoverSystem _cover = default!;

    private EntityQuery<ActorComponent> _actorQuery;

    public override void Initialize()
    {
        base.Initialize();
        _actorQuery = GetEntityQuery<ActorComponent>();
    }

    protected override int SnowVersion => _cover.SentStamp;

    protected override bool HasSnow(EntityUid grid)
    {
        return HasComp<WGSnowCoverComponent>(grid);
    }

    protected override bool Tracks(EntityUid mob)
    {
        return true;
    }

    protected override int TileDepth(EntityUid mob, EntityUid grid, Vector2i tile)
    {
        return _cover.GetSentDepth(grid, tile, _actorQuery.TryComp(mob, out var actor) ? actor.PlayerSession : null);
    }
}
