using Content.Server.Cargo.Components;
using Content.Server.Cargo.Systems;
using Content.Shared._Forge.Auction;
using Content.Shared.Mind.Components;
using Content.Shared.Mobs.Components;
using Content.Shared.Stacks;
using Robust.Shared.Containers;
using Robust.Shared.Map;
using Robust.Shared.Player;

namespace Content.Server._Forge.Auction;

public sealed partial class AuctionSystem
{
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private PricingSystem _pricing = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    private readonly HashSet<EntityUid> _intersecting = new();

    /// <summary>
    /// Anchored cargo pallets of any kind on the terminal's grid within its reach.
    /// </summary>
    private List<Entity<TransformComponent>> GetPallets(EntityUid console, AuctionConsoleComponent comp)
    {
        var result = new List<Entity<TransformComponent>>();
        var consoleXform = Transform(console);
        if (consoleXform.GridUid is not { } grid)
            return result;

        var query = EntityQueryEnumerator<CargoPalletComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out var xform))
        {
            if (xform.ParentUid != grid || !xform.Anchored)
                continue;

            if (!_transform.InRange(consoleXform.Coordinates, xform.Coordinates, comp.PalletDistance))
                continue;

            result.Add((uid, xform));
        }

        return result;
    }

    /// <summary>
    /// Loose objects lying on the terminal's pallets that may be put up for sale.
    /// </summary>
    private List<EntityUid> GetListableItems(EntityUid console, AuctionConsoleComponent comp, out int palletCount)
    {
        var items = new List<EntityUid>();
        var seen = new HashSet<EntityUid>();
        var pallets = GetPallets(console, comp);
        palletCount = pallets.Count;

        var grid = Transform(console).GridUid;
        if (grid == null)
            return items;

        foreach (var pallet in pallets)
        {
            _intersecting.Clear();
            _lookup.GetEntitiesIntersecting(pallet.Owner, _intersecting, LookupFlags.Dynamic | LookupFlags.Sundries);

            foreach (var ent in _intersecting)
            {
                if (!seen.Add(ent))
                    continue;

                var xform = Transform(ent);
                if (xform.Anchored || xform.ParentUid != grid)
                    continue;

                if (!CanList(ent, xform))
                    continue;

                items.Add(ent);
            }
        }

        items.Sort((a, b) => string.CompareOrdinal(MetaData(a).EntityName, MetaData(b).EntityName));
        return items;
    }

    /// <summary>
    /// No living or controlled beings, nothing cargo refuses to sell, and the same for everything inside.
    /// </summary>
    private bool CanList(EntityUid uid, TransformComponent xform)
    {
        if (HasComp<CargoSellBlacklistComponent>(uid)
            || HasComp<MobStateComponent>(uid)
            || HasComp<ActorComponent>(uid)
            || HasComp<CargoPalletComponent>(uid))
        {
            return false;
        }

        if (TryComp<MindContainerComponent>(uid, out var mind) && mind.HasMind)
            return false;

        var children = xform.ChildEnumerator;
        while (children.MoveNext(out var child))
        {
            if (!CanList(child, Transform(child)))
                return false;
        }

        return true;
    }

    private bool TryGetFreePallet(EntityUid console, AuctionConsoleComponent comp, out EntityCoordinates coordinates)
    {
        coordinates = default;
        if (Transform(console).GridUid is not { } grid)
            return false;

        foreach (var (uid, xform) in GetPallets(console, comp))
        {
            var aabb = _lookup.GetAABBNoContainer(uid, xform.LocalPosition, xform.LocalRotation);
            if (_lookup.AnyLocalEntitiesIntersecting(grid, aabb, LookupFlags.Dynamic))
                continue;

            coordinates = xform.Coordinates;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Moves every item of a lot out of the vault onto the given spot.
    /// </summary>
    private void DeliverLot(AuctionLot lot, EntityCoordinates coordinates)
    {
        if (!TryGetLotContainer(lot, out var container))
            return;

        foreach (var item in new List<EntityUid>(container.ContainedEntities))
        {
            _container.Remove(item, container, destination: coordinates);
        }

        _container.ShutdownContainer(container);
    }

    private AuctionItemState Summarize(EntityUid ent)
    {
        var meta = MetaData(ent);
        var count = TryComp<StackComponent>(ent, out var stack) ? stack.Count : 1;
        return new AuctionItemState(meta.EntityPrototype?.ID, meta.EntityName, count);
    }
}
