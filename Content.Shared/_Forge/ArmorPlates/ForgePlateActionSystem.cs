using Content.Shared.Actions;
using Content.Shared.Inventory;

namespace Content.Shared._Forge.ArmorPlates;

/// <summary>
/// Gives the wearer of a plate carrier an action that opens the plate window. One button per wearer: the suit grants
/// it, and a helmet only when no plated suit is worn (a hardsuit's deployed helmet comes with its suit).
/// </summary>
public sealed class ForgePlateActionSystem : EntitySystem
{
    [Dependency] private ActionContainerSystem _actionContainer = default!;
    [Dependency] private ForgeArmorPlateSystem _plates = default!;
    [Dependency] private InventorySystem _inventory = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<ForgePlateCarrierComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<ForgePlateCarrierComponent, GetItemActionsEvent>(OnGetActions);
    }

    private void OnMapInit(Entity<ForgePlateCarrierComponent> ent, ref MapInitEvent args)
    {
        _plates.EnsureCarrierContainers(ent);
        _actionContainer.EnsureAction(ent, ref ent.Comp.ActionEntity, ent.Comp.Action);
        Dirty(ent);
    }

    private void OnGetActions(Entity<ForgePlateCarrierComponent> ent, ref GetItemActionsEvent args)
    {
        // A carrier added at map init by another system may have missed its own map init.
        if (ent.Comp.ActionEntity == null)
            _actionContainer.EnsureAction(ent, ref ent.Comp.ActionEntity, ent.Comp.Action);

        if (ent.Comp.ActionEntity is not { } action || args.SlotFlags is not { } slot)
            return;

        if ((slot & SlotFlags.OUTERCLOTHING) != 0)
        {
            args.AddAction(action);
            return;
        }

        if ((slot & SlotFlags.HEAD) == 0)
            return;

        if (_inventory.TryGetSlotEntity(args.User, "outerClothing", out var suit) &&
            HasComp<ForgePlateCarrierComponent>(suit))
            return;

        args.AddAction(action);
    }
}
