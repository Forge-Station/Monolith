using System.Numerics;
using Content.Server._Mono.SpaceArtillery.Components;
using Content.Shared._Lua.AmmoLoader;
using Content.Shared._Mono.AmmoLoader;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.Examine;
using Content.Shared.Weapons.Ranged;
using Content.Shared.Weapons.Ranged.Components;

namespace Content.Server._Mono.AmmoLoader;

public sealed partial class AmmoLoaderSystem
{
    private const float ReplenishInterval = 0.5f; // Forge-Change: was 2f, a dry gun is refilled sooner

    private float _replenishAccumulator;

    // Forge-Change: ship guns on the loader's grid are assigned and topped up from storage.
    public override void Update(float frameTime)
    {
        _replenishAccumulator += frameTime;
        if (_replenishAccumulator < ReplenishInterval)
            return;

        _replenishAccumulator = 0f;
        var gunsByGrid = CollectGridGuns();

        var loaders = EntityQueryEnumerator<AmmoLoaderComponent, TransformComponent>();
        while (loaders.MoveNext(out var uid, out var comp, out var xform))
        {
            comp.GridGuns.Clear();
            if (!comp.AutoAssign || !xform.Anchored || xform.GridUid is not { } grid)
                continue;

            if (!gunsByGrid.TryGetValue(grid, out var guns))
                continue;

            var origin = _transform.GetWorldPosition(uid);
            guns.Sort((a, b) => DistanceSquared(origin, a).CompareTo(DistanceSquared(origin, b)));
            comp.GridGuns.AddRange(guns);

            if (comp.AutoReplenish && comp.Container is { } container && container.ContainedEntities.Count > 0)
                TryReplenish((uid, comp));
        }
    }

    /// <summary>Refreshes the grid list immediately, for the window opening before the next tick.</summary>
    public void RefreshGridGuns(Entity<AmmoLoaderComponent> loader)
    {
        loader.Comp.GridGuns.Clear();
        if (!loader.Comp.AutoAssign)
            return;

        var xform = Transform(loader);
        if (!xform.Anchored || xform.GridUid is not { } grid)
            return;

        var origin = _transform.GetWorldPosition(loader);
        var guns = new List<EntityUid>();
        var query = EntityQueryEnumerator<SpaceArtilleryComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out var gunXform))
        {
            if (!gunXform.Anchored || gunXform.GridUid != grid)
                continue;

            guns.Add(uid);
        }

        guns.Sort((a, b) => DistanceSquared(origin, a).CompareTo(DistanceSquared(origin, b)));
        loader.Comp.GridGuns.AddRange(guns);
    }

    // Forge-Change: TryReplenish and the ammo choice moved to Forge/ShipAmmo/AmmoLoaderSystem.Forge.cs.

    private void OnExamined(Entity<AmmoLoaderComponent> ent, ref ExaminedEvent args)
    {
        if (!ent.Comp.AutoAssign || !args.IsInDetailsRange)
            return;

        RefreshGridGuns(ent);
        args.PushMarkup(Loc.GetString("ammo-loader-examine-auto", ("count", ent.Comp.GridGuns.Count)));
    }

    private Dictionary<EntityUid, List<EntityUid>> CollectGridGuns()
    {
        var gunsByGrid = new Dictionary<EntityUid, List<EntityUid>>();
        var query = EntityQueryEnumerator<SpaceArtilleryComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out var xform))
        {
            if (!xform.Anchored || xform.GridUid is not { } grid)
                continue;

            if (!gunsByGrid.TryGetValue(grid, out var list))
            {
                list = new List<EntityUid>();
                gunsByGrid[grid] = list;
            }

            list.Add(uid);
        }

        return gunsByGrid;
    }

    private float DistanceSquared(Vector2 origin, EntityUid uid)
    {
        var delta = _transform.GetWorldPosition(uid) - origin;
        return delta.LengthSquared();
    }

    private bool IsMagazineGun(EntityUid artillery)
    {
        return _gun.TryGetGun(artillery, out var gunUid, out _)
               && HasComp<MagazineAmmoProviderComponent>(gunUid);
    }

    private bool IsInfiniteSupply(EntityUid artillery)
    {
        if (!_gun.TryGetGun(artillery, out var gunUid, out _))
            return false;

        if (TryComp<BallisticAmmoProviderComponent>(gunUid, out var ballistic) && ballistic.InfiniteUnspawned)
            return true;

        if (!TryComp<ItemSlotsComponent>(gunUid, out var slots))
            return false;

        if (slots.Slots.GetValueOrDefault("gun_magazine")?.Item is not { } magazine)
            return false;

        return TryComp<BallisticAmmoProviderComponent>(magazine, out var magazineAmmo) && magazineAmmo.InfiniteUnspawned;
    }
}
