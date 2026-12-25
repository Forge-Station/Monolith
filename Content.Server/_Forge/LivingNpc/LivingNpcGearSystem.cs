using System.Linq;
using Content.Server.Power.EntitySystems;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Inventory;
using Content.Shared.Power.Components;
using Content.Shared.Storage;
using Content.Shared.Storage.EntitySystems;
using Content.Shared.Tag;
using Content.Shared.Weapons.Ranged.Components;
using Content.Shared.Weapons.Ranged.Events;
using Content.Shared.Weapons.Ranged.Systems;
using Robust.Shared.Prototypes;

namespace Content.Server._Forge.LivingNpc;

/// <summary>Takes tools and weapons a living NPC carries into its hands and puts them back.</summary>
public sealed partial class LivingNpcGearSystem : EntitySystem
{
    [Dependency] private BatterySystem _battery = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private ItemSlotsSystem _slots = default!;
    [Dependency] private SharedGunSystem _guns = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedStorageSystem _storage = default!;
    [Dependency] private TagSystem _tags = default!;

    private const string MagazineSlot = "gun_magazine";
    private const string ChamberSlot = "gun_chamber";

    private static readonly ProtoId<TagPrototype> StunGunTag = "Taser";
    private static readonly string[] StowSlots = { "suitstorage", "pocket1", "pocket2", "belt" };

    /// <summary>Everything in the hands, in the slots and one level deep in worn bags and belts.</summary>
    public IEnumerable<EntityUid> GetCarried(EntityUid uid)
    {
        foreach (var item in _inventory.GetHandOrInventoryEntities(uid))
        {
            yield return item;

            if (!TryComp<StorageComponent>(item, out var storage))
                continue;

            foreach (var stored in storage.Container.ContainedEntities)
            {
                yield return stored;
            }
        }
    }

    public bool IsStunGun(EntityUid item)
    {
        return HasComp<GunComponent>(item) && _tags.HasTag(item, StunGunTag);
    }

    public bool IsLethalGun(EntityUid item)
    {
        return HasComp<GunComponent>(item) && !_tags.HasTag(item, StunGunTag);
    }

    /// <summary>Puts a carried item into the active hand, stowing whatever was held. False when they have none.</summary>
    public bool TryHold(EntityUid uid, Func<EntityUid, bool> wanted)
    {
        foreach (var held in _hands.EnumerateHeld(uid))
        {
            if (wanted(held))
                return _hands.TrySelect(uid, held);
        }

        var item = GetCarried(uid).FirstOrDefault(wanted);
        if (!item.IsValid())
            return false;

        Stow(uid);
        return TryTake(uid, item) && _hands.TrySelect(uid, item);
    }

    /// <summary>Empties the hands into slots, belts and bags. What fits nowhere stays in hand.</summary>
    public void Stow(EntityUid uid)
    {
        foreach (var held in _hands.EnumerateHeld(uid).ToList())
        {
            // Guns go where they are quick to draw, the rest goes into the belt.
            if (HasComp<GunComponent>(held))
            {
                if (!TryStowInSlot(uid, held))
                    TryStowInBag(uid, held);
            }
            else if (!TryStowInBag(uid, held))
            {
                TryStowInSlot(uid, held);
            }
        }
    }

    /// <summary>Draws a loaded gun, changing its magazine if need be. False when there is nothing left to fire.</summary>
    public bool TryReadyGun(EntityUid uid, bool lethal)
    {
        if (!TryHold(uid, lethal ? IsLethalGun : IsStunGun) || _hands.GetActiveItem(uid) is not { } gun)
            return false;

        if (AmmoCount(gun) > 0)
        {
            ReadyChamber(uid, gun);
            return true;
        }

        // Officers never run their stun guns flat. One taken off an officer is an ordinary gun.
        if (!lethal && TryComp<BatteryComponent>(gun, out var battery))
        {
            _battery.SetCharge(gun, battery.MaxCharge, battery);
            return AmmoCount(gun) > 0;
        }

        return TryReload(uid, gun);
    }

    private bool TryReload(EntityUid uid, EntityUid gun)
    {
        if (!_slots.TryGetSlot(gun, MagazineSlot, out var slot))
            return false;

        foreach (var magazine in GetCarried(uid).ToList())
        {
            if (magazine == gun
                || AmmoCount(magazine) <= 0
                || !_slots.CanInsert(gun, magazine, uid, slot, swap: true))
                continue;

            if (slot.HasItem && !_slots.TryEject(gun, slot, uid, out _)
                || !TryTake(uid, magazine)
                || !_slots.TryInsert(gun, slot, magazine, uid))
                return false;

            ReadyChamber(uid, gun);
            return AmmoCount(gun) > 0;
        }

        return false;
    }

    private void ReadyChamber(EntityUid uid, EntityUid gun)
    {
        if (!TryComp<ChamberMagazineAmmoProviderComponent>(gun, out var chamber) || chamber.BoltClosed == null)
            return;

        // New pistols come with the slide open, and working it feeds a round from the magazine.
        var empty = _slots.TryGetSlot(gun, ChamberSlot, out var slot) && !slot.HasItem;
        if (chamber.BoltClosed == true && empty)
            _guns.SetBoltClosed(gun, chamber, false, uid);
        if (chamber.BoltClosed == false)
            _guns.SetBoltClosed(gun, chamber, true, uid);
    }

    public int AmmoCount(EntityUid item)
    {
        var ev = new GetAmmoCountEvent();
        RaiseLocalEvent(item, ref ev);
        return ev.Count;
    }

    private bool TryTake(EntityUid uid, EntityUid item)
    {
        if (_hands.TryPickupAnyHand(uid, item, checkActionBlocker: false, animateUser: false, animate: false))
            return true;

        // Some slots only let go of a thing when it is taken off first.
        if (!_inventory.TryGetContainingSlot(item, out var slot)
            || !_inventory.TryUnequip(uid, slot.Name, silent: true, force: true))
            return false;

        if (_hands.TryPickupAnyHand(uid, item, checkActionBlocker: false, animateUser: false, animate: false))
            return true;

        _inventory.TryEquip(uid, item, slot.Name, silent: true, force: true);
        return false;
    }

    private bool TryStowInSlot(EntityUid uid, EntityUid item)
    {
        foreach (var slot in StowSlots)
        {
            if (_inventory.TryGetSlotEntity(uid, slot, out _) || !_inventory.CanEquip(uid, item, slot, out _))
                continue;

            if (_hands.TryDrop(uid, item, checkActionBlocker: false, doDropInteraction: false)
                && _inventory.TryEquip(uid, item, slot, silent: true))
                return true;

            TryTake(uid, item);
            return false;
        }

        return false;
    }

    private bool TryStowInBag(EntityUid uid, EntityUid item)
    {
        foreach (var bag in _inventory.GetHandOrInventoryEntities(uid).ToList())
        {
            if (bag == item
                || !TryComp<StorageComponent>(bag, out var storage)
                || !_storage.CanInsert(bag, item, out _, storage))
                continue;

            if (_storage.Insert(bag, item, out _, user: null, storageComp: storage, playSound: false))
                return true;
        }

        return false;
    }
}
