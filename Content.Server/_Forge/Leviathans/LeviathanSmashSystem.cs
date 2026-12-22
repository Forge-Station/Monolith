using System.Numerics;
using Content.Shared._Forge.Leviathans.Components;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Ghost;
using Content.Shared.Mobs.Components;
using Content.Shared.Tag;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;
using Robust.Shared.Prototypes;

namespace Content.Server._Forge.Leviathans;

/// <summary>
/// Chews or crushes shuttle tiles around a leviathan body.
/// </summary>
public sealed partial class LeviathanSmashSystem : EntitySystem
{
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private TagSystem _tag = default!;

    private static readonly ProtoId<TagPrototype> WallTag = "Wall";
    private static readonly ProtoId<TagPrototype> WindowTag = "Window";

    private List<Entity<MapGridComponent>> _grids = new();
    private readonly List<EntityUid> _anchored = new();

    /// <summary>
    /// Tiles removed per tick, over all grids. Removing a whole hull in one tick stalls the server and
    /// floods clients with chunk, grid-split and deletion states; the rest waits for the next ticks.
    /// </summary>
    public const int MaxTilesPerTick = 128;

    private readonly Queue<(EntityUid Grid, Vector2i Tile)> _pendingTiles = new();
    private readonly HashSet<(EntityUid Grid, Vector2i Tile)> _pendingSet = new();

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_pendingTiles.Count == 0)
            return;

        // Take the batch out first: removing tiles raises events that may queue more.
        var batch = new Dictionary<EntityUid, List<Vector2i>>();
        for (var i = 0; i < MaxTilesPerTick && _pendingTiles.TryDequeue(out var pending); i++)
        {
            _pendingSet.Remove(pending);
            if (!batch.TryGetValue(pending.Grid, out var tiles))
                batch[pending.Grid] = tiles = new List<Vector2i>();

            tiles.Add(pending.Tile);
        }

        foreach (var (grid, tiles) in batch)
            DestroyTiles(grid, tiles);
    }

    /// <summary>
    /// Removes tiles with everything anchored to them in one <see cref="SharedMapSystem.SetTiles"/> call,
    /// so collision and grid splits are worked out once instead of once per tile.
    /// </summary>
    private void DestroyTiles(EntityUid gridUid, List<Vector2i> tiles)
    {
        // The grid may have been deleted or become protected while its tiles were waiting.
        if (TerminatingOrDeleted(gridUid) ||
            !TryComp<MapGridComponent>(gridUid, out var grid) ||
            LeviathanSafety.IsForbiddenGrid(EntityManager, gridUid))
            return;

        var changes = new List<(Vector2i GridIndices, Tile Tile)>(tiles.Count);
        foreach (var indices in tiles)
        {
            // Already gone, or moved to a new grid by a split.
            if (!_map.TryGetTileRef(gridUid, grid, indices, out var tile) || tile.Tile.IsEmpty)
                continue;

            _anchored.Clear();
            _anchored.AddRange(_map.GetAnchoredEntities(gridUid, grid, indices));
            foreach (var ent in _anchored)
            {
                if (CanSmash(EntityUid.Invalid, ent))
                    QueueDel(ent);
            }

            changes.Add((indices, Tile.Empty));
        }

        if (changes.Count > 0)
            _map.SetTiles(gridUid, grid, changes);
    }

    public void Chew(EntityUid user, MapCoordinates coords, float radius)
    {
        Smash(user, coords, radius, null, destroyTiles: true, wallsOnly: false);
    }

    /// <summary>
    /// Singularity-style deletion: loose entities at once, tiles and what stands on them over the next ticks.
    /// </summary>
    public void Swallow(EntityUid user, MapCoordinates coords, float radius)
    {
        Smash(user, coords, radius, null, destroyTiles: true, wallsOnly: false);

        foreach (var ent in _lookup.GetEntitiesInRange(coords, radius, LookupFlags.Static | LookupFlags.Sundries | LookupFlags.Uncontained))
        {
            if (!CanSmash(user, ent))
                continue;

            // Smash() skips forbidden grids; the sweep for loose entities must too.
            if (LeviathanSafety.IsOnForbiddenGrid(EntityManager, ent))
                continue;

            QueueDel(ent);
        }
    }

    public void Crush(EntityUid user, MapCoordinates coords, float radius, DamageSpecifier damage)
    {
        Smash(user, coords, radius, damage, destroyTiles: false, wallsOnly: true);
    }

    public void Smash(
        EntityUid user,
        MapCoordinates coords,
        float radius,
        DamageSpecifier? damage,
        bool destroyTiles,
        bool wallsOnly)
    {
        if (radius <= 0f)
            return;

        _grids.Clear();
        var half = new Vector2(radius, radius);
        var box = new Box2(coords.Position - half, coords.Position + half);
        _map.FindGridsIntersecting(coords.MapId, box, ref _grids, includeMap: false);

        var circle = new Circle(coords.Position, radius);

        foreach (var grid in _grids)
        {
            if (grid.Owner == user)
                continue;

            // Never chew POIs / protected stations.
            if (LeviathanSafety.IsForbiddenGrid(EntityManager, grid.Owner))
                continue;

            foreach (var tile in _map.GetTilesIntersecting(grid.Owner, grid.Comp, circle))
            {
                if (destroyTiles)
                {
                    var pending = (grid.Owner, tile.GridIndices);
                    if (_pendingSet.Add(pending))
                        _pendingTiles.Enqueue(pending);

                    continue;
                }

                _anchored.Clear();
                foreach (var ent in _map.GetAnchoredEntities(grid.Owner, grid.Comp, tile.GridIndices))
                    _anchored.Add(ent);

                foreach (var ent in _anchored)
                {
                    if (!CanSmash(user, ent))
                        continue;

                    if (wallsOnly &&
                        !_tag.HasTag(ent, WallTag) &&
                        !_tag.HasTag(ent, WindowTag))
                        continue;

                    if (damage != null)
                        _damageable.TryChangeDamage(ent, damage, ignoreResistances: true, origin: user);
                }
            }
        }
    }

    public bool TryGetGridAabb(EntityUid gridUid, MapGridComponent grid, out Box2 worldAabb)
    {
        worldAabb = _lookup.GetWorldAABB(gridUid);
        return worldAabb.Width > 0.01f && worldAabb.Height > 0.01f;
    }

    public MapCoordinates GetMapCoordinates(EntityUid uid)
    {
        return _transform.GetMapCoordinates(uid);
    }

    private bool CanSmash(EntityUid user, EntityUid target)
    {
        if (target == user || TerminatingOrDeleted(target))
            return false;

        if (HasComp<GhostComponent>(target) ||
            HasComp<GodmodeComponent>(target) ||
            HasComp<MapGridComponent>(target) ||
            HasComp<MapComponent>(target) ||
            HasComp<MobStateComponent>(target) ||
            HasComp<VoidWormSegmentComponent>(target) ||
            HasComp<VoidDrakeComponent>(target) ||
            HasComp<VoidWormComponent>(target) ||
            HasComp<VoidMedusaComponent>(target) ||
            LeviathanSafety.IsLeviathanKin(EntityManager, target))
            return false;

        return true;
    }
}
