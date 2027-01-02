using System.Numerics;
using Content.Server._Forge.SectorSpacing;
using Content.Server._Mono.Cleanup;
using Content.Server.NPC.HTN;
using Content.Server.NPC.Systems;
using Content.Server._WG.SectorControl.Systems;
using Content.Shared._WG.Lattice;
using Content.Shared._Forge.DroneVaults;
using Content.Shared.Damage;
using Content.Shared.Dataset;
using Content.Shared.GameTicking;
using Content.Shared.Ghost;
using Content.Shared.Random.Helpers;
using Content.Shared.Shuttles.Components;
using Content.Shared.Shuttles.Systems;
using Content.Shared.Tag;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Server._Forge.DroneVaults;

/// <summary>
/// Loads drone vaults with their guards and loot, and keeps the guards at their vault.
/// </summary>
public sealed partial class DroneVaultSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private MapLoaderSystem _loader = default!;
    [Dependency] private MetaDataSystem _metadata = default!;
    [Dependency] private NPCSystem _npc = default!;
    [Dependency] private SectorSpacingSystem _spacing = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private SharedShuttleSystem _shuttle = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private TagSystem _tag = default!;
    [Dependency] private WGSectorTerritorySystem _territory = default!;

    /// <summary>
    /// Blackboard key of the vault a guard returns to.
    /// </summary>
    private const string HomeKey = "DroneVaultHome";

    private static readonly ProtoId<TagPrototype> AiIgnoreTag = "ShuttleAIIgnore";

    /// <summary>
    /// The ship AI each drone core is mapped with, and its version that goes back to the vault when idle.
    /// </summary>
    private static readonly Dictionary<string, string> GuardTasks = new()
    {
        { "AttackerShuttleSmartCompound", "ForgeDroneVaultAttackerCompound" },
        { "RammerShuttleSmartCompound", "ForgeDroneVaultRammerCompound" },
    };

    private static readonly ProtoId<LocalizedDatasetPrototype> NameDataset = "DroneTitle";

    private static readonly Color DroneColor = Color.FromHex("#9a2020");

    /// <summary>
    /// Guards load one at a time, as each is a whole grid.
    /// </summary>
    private static readonly TimeSpan GuardInterval = TimeSpan.FromSeconds(1);

    /// <summary>
    /// World generation forgets a vault once its chunk unloads. No new one appears this close to it for this long.
    /// </summary>
    private const float SiteSpacing = 5000f;
    private static readonly TimeSpan SiteCooldown = TimeSpan.FromMinutes(45);

    /// <summary>
    /// Vaults keep out of the circles in which stations drive drones off, plus the guards' own reach.
    /// </summary>
    private const float StationClearance = 7000f;

    /// <summary>
    /// How long a ship stays hunted after its last hit on a vault or guard.
    /// </summary>
    private static readonly TimeSpan AttackMemory = TimeSpan.FromMinutes(2);

    /// <summary>
    /// No vault appears closer to a player than this. It is past the guards' reach, and leaves every guard, wherever it
    /// is placed around the vault, over 1.5 km away. Must stay under the cleanup distance set in TryLoad.
    /// </summary>
    public const float PlayerClearance = 2300f;

    private const float Clearance = 45f;
    private const float GuardDistance = 180f;
    private const int PlacementAttempts = 16;

    private readonly List<(MapId Map, Vector2 Position, TimeSpan Until)> _sites = new();
    private List<Entity<MapGridComponent>> _nearby = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<DroneVaultSpawnerComponent, MapInitEvent>(OnSpawnerInit);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ => _sites.Clear());
    }

    private void OnSpawnerInit(Entity<DroneVaultSpawnerComponent> ent, ref MapInitEvent args)
    {
        var comp = ent.Comp;
        if (comp.Drones.Count == 0)
            return;

        QueueDel(ent);
        var at = _transform.GetMapCoordinates(ent.Owner);

        if (comp.Vaults.Count > 0)
        {
            SpawnVault(comp, at);
            return;
        }

        SpawnDrones(comp, at, true);
    }

    /// <summary>
    /// Surrounds a point with the drones of a spawner prototype. Unlike other drones, they may fight close to the
    /// sector's centre and stations. Returns their AI cores.
    /// </summary>
    public List<EntityUid> SpawnAmbush(EntProtoId spawner, MapCoordinates at)
    {
        var cores = new List<EntityUid>();
        if (!_proto.Index(spawner).TryComp<DroneVaultSpawnerComponent>(out var comp, EntityManager.ComponentFactory))
            return cores;

        foreach (var grid in SpawnDrones(comp, at, false))
        {
            foreach (var core in GetCores(grid))
            {
                cores.Add(core);
            }
        }

        return cores;
    }

    private List<EntityUid> SpawnDrones(DroneVaultSpawnerComponent comp, MapCoordinates at, bool keepOut)
    {
        var grids = new List<EntityUid>();
        var bearing = _random.NextAngle();
        for (var i = 0; i < comp.DroneCount; i++)
        {
            if (TryFindClear(at, comp.Distance, bearing, out var point) &&
                TrySpawnDrone(_random.Pick(comp.Drones), point, out var grid, keepOut))
                grids.Add(grid);

            bearing += new Angle(Math.Tau / comp.DroneCount);
        }

        return grids;
    }

    private void SpawnVault(DroneVaultSpawnerComponent spawner, MapCoordinates at)
    {
        var now = _timing.CurTime;
        _sites.RemoveAll(site => site.Until <= now);
        if (NearSite(at))
            return;

        var proto = _proto.Index(_random.Pick(spawner.Vaults));
        if (!TryFindVaultSpot(at, out var point) ||
            !TryLoad(proto.Path, point, Loc.GetString(proto.Name), out var grid))
            return;

        _sites.Add((at.MapId, point.Position, now + SiteCooldown));

        // Whoever breaks in is left to the vault's own defences, so the guards don't fire on the loot.
        _tag.AddTag(grid, AiIgnoreTag);

        var vault = EnsureComp<DroneVaultComponent>(grid);
        vault.GuardRadius = spawner.GuardRadius;
        vault.NextGuard = now;
        vault.NextBearing = _random.NextAngle();
        vault.BearingStep = new Angle(Math.Tau / Math.Max(1, spawner.DroneCount));

        for (var i = 0; i < spawner.DroneCount; i++)
        {
            vault.PendingGuards.Enqueue(_random.Pick(spawner.Drones));
        }

        SpawnLoot(grid, vault, proto);
    }

    private bool NearSite(MapCoordinates at)
    {
        foreach (var site in _sites)
        {
            if (site.Map == at.MapId && Vector2.Distance(site.Position, at.Position) < SiteSpacing)
                return true;
        }

        return false;
    }

    /// <summary>
    /// World generation only runs a few hundred metres around players, so a vault left where it was generated would
    /// open fire at once. Moves the spot away from everyone, straight ahead of the nearest player first.
    /// </summary>
    private bool TryFindVaultSpot(MapCoordinates at, out MapCoordinates spot)
    {
        var players = new List<Vector2>();
        var query = EntityQueryEnumerator<ActorComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out var xform))
        {
            if (xform.MapID == at.MapId && !HasComp<GhostComponent>(uid))
                players.Add(_transform.GetWorldPosition(xform));
        }

        var from = at.Position;
        var nearest = float.MaxValue;
        foreach (var player in players)
        {
            var distance = Vector2.Distance(player, at.Position);
            if (distance >= nearest)
                continue;

            nearest = distance;
            from = player;
        }

        var away = nearest < PlayerClearance;
        var bearing = away && nearest > 1f ? (at.Position - from).ToAngle() : _random.NextAngle();
        for (var i = 0; i < PlacementAttempts; i++)
        {
            // Alternates sides, turning further each time until it has gone all the way round.
            var turn = (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * Math.Tau / PlacementAttempts;
            var start = away
                ? new MapCoordinates(from + (bearing + new Angle(turn)).ToVec() * (PlayerClearance + 1f), at.MapId)
                : at;

            if (TryFindClear(start, 0f, bearing + new Angle(turn), out spot) &&
                ClearOfPlayers(players, spot.Position) &&
                !NearSite(spot) &&
                !_territory.IsHeldOrClearing(spot) &&
                _spacing.ClearOfStations(spot.MapId, spot.Position, StationClearance))
                return true;
        }

        spot = at;
        return false;
    }

    private static bool ClearOfPlayers(List<Vector2> players, Vector2 position)
    {
        foreach (var player in players)
        {
            if (Vector2.Distance(player, position) < PlayerClearance)
                return false;
        }

        return true;
    }

    /// <summary>
    /// Fills the vault's free spots, taking its guards in turn: the tier of each sets how good the loot is.
    /// </summary>
    private void SpawnLoot(EntityUid grid, DroneVaultComponent vault, ForgeDroneVaultPrototype proto)
    {
        var markers = new List<(EntityUid Uid, EntityCoordinates Coordinates)>();
        var query = EntityQueryEnumerator<DroneVaultLootMarkerComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out var xform))
        {
            if (xform.GridUid == grid)
                markers.Add((uid, xform.Coordinates));
        }

        _random.Shuffle(markers);
        var guards = vault.PendingGuards.ToArray();
        for (var i = 0; i < markers.Count; i++)
        {
            var guard = _proto.Index(guards[i % guards.Length]);
            Spawn(proto.Loot[guard.Tier], markers[i].Coordinates);
            QueueDel(markers[i].Uid);
        }
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<DroneVaultComponent>();
        while (query.MoveNext(out var uid, out var vault))
        {
            if (vault.PendingGuards.Count == 0 || vault.NextGuard > now)
                continue;

            vault.NextGuard = now + GuardInterval;
            var drone = vault.PendingGuards.Dequeue();
            var bearing = vault.NextBearing;
            vault.NextBearing += vault.BearingStep;

            if (TryFindClear(_transform.GetMapCoordinates(uid), GuardDistance, bearing, out var point) &&
                TrySpawnDrone(drone, point, out var grid))
                AssignGuard(grid, uid);
        }
    }

    /// <summary>
    /// Makes a drone guard a vault.
    /// </summary>
    private void AssignGuard(EntityUid grid, EntityUid vault)
    {
        EnsureComp<DroneVaultGuardComponent>(grid).Vault = vault;

        foreach (var core in GetCores(grid))
        {
            core.Comp.RootTask = new HTNCompoundTask { Task = GuardTasks[core.Comp.RootTask.Task] };
            _npc.SetBlackboard(core, HomeKey, new EntityCoordinates(vault, Vector2.Zero), core.Comp);
        }
    }

    /// <summary>
    /// The ship AI cores of a freshly loaded drone.
    /// </summary>
    private List<Entity<HTNComponent>> GetCores(EntityUid grid)
    {
        var cores = new List<Entity<HTNComponent>>();
        var children = Transform(grid).ChildEnumerator;
        while (children.MoveNext(out var child))
        {
            if (TryComp<HTNComponent>(child, out var htn) && GuardTasks.ContainsKey(htn.RootTask.Task))
                cores.Add((child, htn));
        }

        return cores;
    }

    /// <summary>
    /// Whether a ship AI on a grid may attack a target. Vaults and their guards only attack what is near the vault.
    /// Nobody hunts the Lattice's anchor stations: the drones round them are their own defenders.
    /// </summary>
    public bool CanTarget(EntityUid? grid, EntityUid target)
    {
        if (HasComp<WGLatticeAnchorStationComponent>(Transform(target).GridUid))
            return false;

        if (grid is not { } own)
            return true;

        if (TryComp<DroneVaultGuardComponent>(own, out var guard))
            own = guard.Vault;

        // A guard whose vault is gone hunts freely.
        if (!TryComp<DroneVaultComponent>(own, out var vault))
            return true;

        // Whoever shoots at them is hunted as far as their sensors reach, so nobody picks them off from out of range.
        return Transform(target).GridUid is { } targetGrid &&
               vault.Attackers.TryGetValue(targetGrid, out var until) && until > _timing.CurTime ||
               _transform.InRange(Transform(own).Coordinates, Transform(target).Coordinates, vault.GuardRadius);
    }

    /// <summary>
    /// Turns a vault and all its guards on a ship that damages any of them from outside the guard radius.
    /// Called from the one <see cref="BeforeDamageChangedEvent"/> subscriber on <see cref="DamageableComponent"/>.
    /// </summary>
    public void NoticeAttack(EntityUid damaged, EntityUid origin)
    {
        if (Transform(damaged).GridUid is not { } hit)
            return;

        var site = TryComp<DroneVaultGuardComponent>(hit, out var guard) ? guard.Vault : hit;
        if (!TryComp<DroneVaultComponent>(site, out var vault) ||
            TerminatingOrDeleted(origin) ||
            Transform(origin).GridUid is not { } attacker ||
            attacker == site ||
            HasComp<DroneVaultGuardComponent>(attacker))
            return;

        vault.Attackers[attacker] = _timing.CurTime + AttackMemory;
    }

    private bool TrySpawnDrone(ProtoId<ForgeDronePrototype> id, MapCoordinates at, out EntityUid grid, bool keepOut = true)
    {
        var drone = _proto.Index(id);
        // The same kind of name for every drone, so a scanner doesn't give away its type.
        var name = $"{_random.Pick(_proto.Index(NameDataset))} 0x{_random.Next(0x1000000):X6}";
        return TryLoad(drone.Path, at, name, out grid, keepOut);
    }

    /// <summary>
    /// Loads a grid centred on a point, marked as a drone on radars and for cleanup. With <paramref name="keepOut"/>
    /// it is driven off near stations and the sector's centre.
    /// </summary>
    private bool TryLoad(ResPath path, MapCoordinates at, string name, out EntityUid uid, bool keepOut = true)
    {
        uid = default;
        if (!_loader.TryLoadGrid(at.MapId, path, out var grid, offset: at.Position))
        {
            Log.Error($"Failed to load drone grid {path}");
            return false;
        }

        uid = grid.Value;
        var centre = Vector2.Transform(grid.Value.Comp.LocalAABB.Center, _transform.GetWorldMatrix(uid));
        _transform.SetWorldPosition(uid, _transform.GetWorldPosition(uid) + at.Position - centre);

        _metadata.SetEntityName(uid, name);
        EnsureComp<ForgeDroneGridComponent>(uid);
        EnsureComp<IFFComponent>(uid);
        _shuttle.AddIFFFlag(uid, IFFFlags.AlwaysShowColor);
        _shuttle.SetIFFColor(uid, DroneColor);

        // DroneInnerZoneFleeSystem also knows worldgen drones by these two flags.
        var cleanup = EnsureComp<GridCleanupGridComponent>(uid);
        cleanup.IgnorePowered = true;
        cleanup.IgnoreIFF = keepOut;
        cleanup.IgnorePrice = true;
        cleanup.CleanupAcceleration = 3f;
        cleanup.DistanceOverride = 3000f; // so it doesn't despawn mid-fight or in view
        return true;
    }

    /// <summary>
    /// Finds a point with no grids around it, at a distance and bearing or further out with a wider spread.
    /// </summary>
    private bool TryFindClear(MapCoordinates around, float distance, Angle bearing, out MapCoordinates point)
    {
        point = around;
        for (var i = 0; i < PlacementAttempts; i++)
        {
            var angle = bearing + new Angle(_random.NextFloat(-0.1f, 0.1f) * i);
            point = around.Offset(angle.ToVec() * (distance + i * 20f));

            _nearby.Clear();
            _map.FindGridsIntersecting(point.MapId,
                Box2.CenteredAround(point.Position, new Vector2(Clearance * 2f)),
                ref _nearby,
                approx: true,
                includeMap: false);

            if (_nearby.Count == 0)
                return true;
        }

        return false;
    }
}
