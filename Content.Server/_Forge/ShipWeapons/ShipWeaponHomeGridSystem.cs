using Content.Shared._Forge.ShipWeapons.Components;
using Content.Shared.Examine;

namespace Content.Server._Forge.ShipWeapons;

public sealed partial class ShipWeaponHomeGridSystem : EntitySystem
{
    [Dependency] private SharedTransformSystem _transform = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ShipWeaponHomeGridComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<ShipWeaponHomeGridComponent, EntParentChangedMessage>(OnParentChanged);
        SubscribeLocalEvent<ShipWeaponHomeGridComponent, ExaminedEvent>(OnExamined);
    }

    private void OnMapInit(EntityUid uid, ShipWeaponHomeGridComponent component, MapInitEvent args)
    {
        AdoptGrid(uid, component);
    }

    private void OnParentChanged(EntityUid uid, ShipWeaponHomeGridComponent component, ref EntParentChangedMessage args)
    {
        AdoptGrid(uid, component);
    }

    private void AdoptGrid(EntityUid uid, ShipWeaponHomeGridComponent component)
    {
        if (!component.Displaced)
            component.HomeGrid ??= _transform.GetGrid(uid);
    }

    /// <summary>
    /// Marks the weapons aboard that belong to another ship. Call before saving a grid: the saved copy cannot refer to
    /// the other ship, and an unmarked weapon would take the loaded copy for its home.
    /// </summary>
    public void MarkDisplacedWeapons(EntityUid grid)
    {
        var query = AllEntityQuery<ShipWeaponHomeGridComponent, TransformComponent>();
        while (query.MoveNext(out _, out var component, out var xform))
        {
            // Without a known home the mark from an earlier save stands.
            if (xform.GridUid == grid && component.HomeGrid != null)
                component.Displaced = component.HomeGrid != grid;
        }
    }

    /// <summary>
    /// Deletes every weapon aboard that is locked to a home grid, its own or another: a self-built hull keeps only the
    /// guns players can make or find. Call on the loaded copy, so a failed save costs nothing.
    /// </summary>
    public int RemoveLockedWeapons(EntityUid grid)
    {
        var removed = new List<EntityUid>();
        var query = AllEntityQuery<ShipWeaponHomeGridComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var component, out var xform))
        {
            if (xform.GridUid == grid && component.LockToHomeGrid)
                removed.Add(uid);
        }

        foreach (var uid in removed)
        {
            Log.Info($"Removing {ToPrettyString(uid)} from {ToPrettyString(grid)}: grid-locked weapons are not kept by the hangar.");
            Del(uid);
        }

        return removed.Count;
    }

    private void OnExamined(EntityUid uid, ShipWeaponHomeGridComponent component, ExaminedEvent args)
    {
        if (!args.IsInDetailsRange || component is { HomeGrid: null, Displaced: false })
            return;

        var loc = IsOnHomeGrid(uid, component)
            ? "ship-weapon-home-grid-examine-bound"
            : "ship-weapon-home-grid-examine-wrong-grid";

        args.PushMarkup(Loc.GetString(loc));
    }

    public bool IsOnHomeGrid(EntityUid uid, ShipWeaponHomeGridComponent? component = null)
    {
        if (!Resolve(uid, ref component))
            return true;

        if (!component.LockToHomeGrid)
            return true;

        if (component.HomeGrid == null)
            return !component.Displaced;

        return _transform.GetGrid(uid) == component.HomeGrid;
    }
}
