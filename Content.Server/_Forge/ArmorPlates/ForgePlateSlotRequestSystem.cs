using Content.Shared._Forge.ArmorPlates;
using Content.Shared.ActionBlocker;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Popups;
using Robust.Shared.Containers;

namespace Content.Server._Forge.ArmorPlates;

/// <summary>
/// The plate window's buttons. A player may work the plates of what they wear or carry, of a hardsuit helmet stowed in
/// their suit, and of a suit or helmet in reach; the do-after is the same one the hands use.
/// </summary>
public sealed class ForgePlateSlotRequestSystem : EntitySystem
{
    [Dependency] private ActionBlockerSystem _actionBlocker = default!;
    [Dependency] private ForgeArmorPlateSystem _plates = default!;
    [Dependency] private SharedContainerSystem _container = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedInteractionSystem _interaction = default!;
    [Dependency] private SharedPopupSystem _popup = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeNetworkEvent<ForgePlateSlotRequestEvent>(OnRequest);
    }

    private void OnRequest(ForgePlateSlotRequestEvent ev, EntitySessionEventArgs args)
    {
        if (args.SenderSession.AttachedEntity is not { } user ||
            !TryGetEntity(ev.Carrier, out var carrierUid) ||
            !TryComp(carrierUid, out ForgePlateCarrierComponent? carrierComp))
            return;

        Request(user, (carrierUid.Value, carrierComp), ev.Zone, ev.Insert);
    }

    /// <summary>What a button press does. Public so tests can press it.</summary>
    public bool Request(EntityUid user, Entity<ForgePlateCarrierComponent> carrier, ForgePlateZone zone, bool insert)
    {
        if (!_actionBlocker.CanInteract(user, null))
            return false;

        if (!CanReach(user, carrier))
        {
            _popup.PopupEntity(Loc.GetString("forge-plate-popup-too-far", ("carrier", carrier.Owner)), user, user);
            return false;
        }

        if (!insert)
            return _plates.TryStartRemove(user, carrier, zone);

        if (_hands.GetActiveItem(user) is not { } held || !TryComp(held, out ForgeArmorPlateComponent? plate))
        {
            _popup.PopupEntity(Loc.GetString("forge-plate-popup-hand-empty"), user, user);
            return false;
        }

        return _plates.TryStartInsert(user, carrier, (held, plate), zone);
    }

    /// <summary>Worn, carried, or stowed in something the user wears; otherwise it has to be in reach.</summary>
    private bool CanReach(EntityUid user, EntityUid carrier) =>
        IsOwnedBy(carrier, user) ||
        !_container.IsEntityInContainer(carrier) && _interaction.InRangeUnobstructed(user, carrier);

    private bool IsOwnedBy(EntityUid item, EntityUid user)
    {
        var uid = item;
        while (_container.TryGetContainingContainer(uid, out var container))
        {
            uid = container.Owner;
            if (uid == user)
                return true;
        }

        return false;
    }
}
