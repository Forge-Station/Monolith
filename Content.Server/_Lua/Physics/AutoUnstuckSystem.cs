// LuaWorld - This file is licensed under AGPLv3
// Copyright (c) 2025 LuaWorld
// See AGPLv3.txt for details.

using System.Linq;
using System.Numerics;
using Content.Shared._Forge.CCVars;
using Content.Shared.Humanoid;
using Content.Shared.Maps;
using Content.Shared.Physics;
using JetBrains.Annotations;
using Robust.Shared.Configuration;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Systems;

namespace Content.Server._Lua.Physics;

/// <summary>
/// Frees people who ended up inside a wall: whoever's centre stays in a static body for a while is put on the nearest
/// free floor tile of the same grid.
/// </summary>
/// <remarks>
/// Forge-Change: it used to move anyone who merely touched a wall for 15 seconds, two tiles in a random direction.
/// That threw people who stood or lay beside a wall into other walls, or through the hull overboard.
/// </remarks>
[UsedImplicitly]
public sealed partial class AutoUnstuckSystem : EntitySystem
{
    // The stuck threshold is several seconds, so polling at ~2 Hz is plenty.
    private const float CheckInterval = 0.5f;

    [Dependency] private FixtureSystem _fixtures = default!;
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private SharedTransformSystem _xform = default!;
    [Dependency] private TurfSystem _turf = default!;

    private readonly Dictionary<EntityUid, float> _stuckTime = new();
    private readonly HashSet<EntityUid> _stuck = new();
    private readonly List<EntityUid> _due = new();
    private float _checkAccum;
    private bool _enabled;
    private float _threshold;
    private float _range;

    public override void Initialize()
    {
        base.Initialize();
        Subs.CVar(_cfg, ForgeCCVars.AutoUnstuckEnabled, value => _enabled = value, true);
        Subs.CVar(_cfg, ForgeCCVars.AutoUnstuckAfterSeconds, value => _threshold = value, true);
        Subs.CVar(_cfg, ForgeCCVars.AutoUnstuckNudge, value => _range = value, true);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (!_enabled)
            return;

        _checkAccum += frameTime;
        if (_checkAccum < CheckInterval)
            return;

        var elapsed = _checkAccum;
        _checkAccum = 0f;
        _stuck.Clear();
        _due.Clear();

        var query = EntityQueryEnumerator<HumanoidAppearanceComponent, PhysicsComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out var body, out var xform))
        {
            if (body.BodyType == BodyType.Static || !body.CanCollide || !IsInsideStatic(uid, xform))
                continue;

            _stuck.Add(uid);
            var time = _stuckTime.GetValueOrDefault(uid) + elapsed;
            _stuckTime[uid] = time;
            if (time >= _threshold)
                _due.Add(uid);
        }

        // Whoever got out, was deleted or stopped colliding starts over.
        foreach (var uid in _stuckTime.Keys.Where(uid => !_stuck.Contains(uid)).ToArray())
        {
            _stuckTime.Remove(uid);
        }

        foreach (var uid in _due)
        {
            _stuckTime.Remove(uid);
            TryFree(uid);
        }
    }

    /// <summary>Whether an entity's centre is inside a hard static body it touches, rather than just against one.</summary>
    private bool IsInsideStatic(EntityUid uid, TransformComponent xform)
    {
        var contacts = _physics.GetContacts(uid);
        while (contacts.MoveNext(out var contact))
        {
            if (!contact.IsTouching || !contact.Hard || contact.OtherBody(uid).BodyType != BodyType.Static)
                continue;

            var fixture = contact.EntityA == uid ? contact.FixtureB : contact.FixtureA;
            if (fixture != null && _fixtures.TestPoint(fixture.Shape, _physics.GetPhysicsTransform(contact.OtherEnt(uid)), _xform.GetWorldPosition(xform)))
                return true;
        }

        return false;
    }

    /// <summary>Moves an entity to the nearest free floor tile of its grid; false when there is none in range.</summary>
    public bool TryFree(EntityUid uid)
    {
        var xform = Transform(uid);
        if (xform.GridUid is not { } gridUid || xform.ParentUid != gridUid || !TryComp<MapGridComponent>(gridUid, out var grid))
            return false;

        var origin = xform.LocalPosition;
        var centre = _map.LocalToTile(gridUid, grid, xform.Coordinates);
        var reach = Math.Max(1, (int) MathF.Ceiling(_range));
        var tiles = new List<(float Distance, Vector2i Tile)>();
        for (var x = -reach; x <= reach; x++)
        for (var y = -reach; y <= reach; y++)
        {
            if (x == 0 && y == 0)
                continue;

            var tile = centre + new Vector2i(x, y);
            tiles.Add(((_map.TileCenterToVector(gridUid, grid, tile) - origin).LengthSquared(), tile));
        }

        foreach (var (_, tile) in tiles.OrderBy(entry => entry.Distance))
        {
            if (!_map.TryGetTileRef(gridUid, grid, tile, out var tileRef)
                || _turf.IsSpace(tileRef)
                || _turf.IsTileBlocked(tileRef, CollisionGroup.MobMask))
                continue;

            _xform.SetCoordinates(uid, xform, new EntityCoordinates(gridUid, _map.TileCenterToVector(gridUid, grid, tile)));
            _physics.SetLinearVelocity(uid, Vector2.Zero);
            _physics.WakeBody(uid);
            return true;
        }

        return false;
    }
}
