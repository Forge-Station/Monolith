using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Mobs.Components;
using Content.Shared.Popups;
using Content.Shared.Stacks;
using Content.Shared.Storage;
using Content.Shared.Storage.EntitySystems;
using Content.Shared.Whitelist;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Containers;

namespace Content.Shared._Forge.SlotStorage;

/// <summary>
/// List storage: one item per slot, any size, a whole stack per slot, no containers.
/// </summary>
public abstract class SharedSlotStorageSystem : EntitySystem
{
    [Dependency] protected SharedContainerSystem Containers = default!;
    [Dependency] protected SharedHandsSystem Hands = default!;
    [Dependency] private SharedStackSystem _stack = default!;
    [Dependency] private EntityWhitelistSystem _whitelist = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] protected SharedPopupSystem Popup = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<SlotStorageComponent, ComponentInit>(OnInit, before: new[] { typeof(SharedContainerSystem) });
        SubscribeLocalEvent<SlotStorageComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<SlotStorageComponent, InteractUsingEvent>(OnInteractUsing);
    }

    private void OnInit(Entity<SlotStorageComponent> ent, ref ComponentInit args)
    {
        ent.Comp.Container = Containers.EnsureContainer<Container>(ent, SlotStorageComponent.ContainerId);
    }

    /// <summary>
    /// An entity saved while it still had grid storage loads it back from its saved data. The items stay in the
    /// shared container; only the grid goes.
    /// </summary>
    private void OnMapInit(Entity<SlotStorageComponent> ent, ref MapInitEvent args)
    {
        if (HasComp<StorageComponent>(ent))
            RemCompDeferred<StorageComponent>(ent);
    }

    private void OnInteractUsing(Entity<SlotStorageComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled || !ent.Comp.ClickInsert)
            return;

        args.Handled = TryInsert(ent, args.Used, args.User);
    }

    public int Used(SlotStorageComponent comp)
    {
        return comp.Container.ContainedEntities.Count;
    }

    public bool IsLocked(EntityUid uid, EntityUid? user)
    {
        var ev = new SlotStorageLockedEvent(user);
        RaiseLocalEvent(uid, ref ev);
        return ev.Locked;
    }

    /// <summary>
    /// Whether this kind of item may go in at all, without looking at free slots. Restoring saved contents uses
    /// this too, so an item the storage no longer takes can be handed back instead.
    /// </summary>
    public bool CanAccept(Entity<SlotStorageComponent> ent, EntityUid item, out string? reason)
    {
        reason = null;
        if (item == ent.Owner || HasComp<MobStateComponent>(item))
        {
            reason = "slot-storage-refused";
            return false;
        }

        if (IsContainer(item))
        {
            reason = "slot-storage-no-containers";
            return false;
        }

        if (_whitelist.IsWhitelistFail(ent.Comp.Whitelist, item) || _whitelist.IsBlacklistPass(ent.Comp.Blacklist, item))
        {
            reason = "slot-storage-refused";
            return false;
        }

        return true;
    }

    /// <summary>Bags, boxes, body bags and other list storages hold items of their own.</summary>
    public bool IsContainer(EntityUid item)
    {
        return HasComp<StorageComponent>(item) ||
               HasComp<SlotStorageComponent>(item) ||
               Containers.HasContainer(item, SharedEntityStorageSystem.ContainerName, null);
    }

    /// <summary>
    /// Puts an item from the user's hands in. A stack first tops up a stored stack of the same kind,
    /// and takes a free slot only for what is left.
    /// </summary>
    public bool TryInsert(Entity<SlotStorageComponent> ent, EntityUid item, EntityUid user, bool fromUi = false)
    {
        if (IsLocked(ent, user))
        {
            Notify(ent, user, "slot-storage-locked", fromUi);
            return false;
        }

        if (!CanAccept(ent, item, out var reason))
        {
            Notify(ent, user, reason ?? "slot-storage-refused", fromUi);
            return false;
        }

        if (!Hands.IsHolding(user, item) || !Hands.CanDrop(user, item))
            return false;

        if (TryComp<StackComponent>(item, out var stack) && MergeIntoStored(ent, item, stack))
        {
            PlaySound(ent.Comp.InsertSound, ent, user, fromUi);
            ContentsChanged(ent);
            return true;
        }

        if (Used(ent.Comp) >= ent.Comp.Slots)
        {
            Notify(ent, user, "slot-storage-full", fromUi);
            return false;
        }

        if (!Containers.Insert(item, ent.Comp.Container))
            return false;

        PlaySound(ent.Comp.InsertSound, ent, user, fromUi);
        return true;
    }

    /// <summary>Returns true when the whole stack went into stacks already stored.</summary>
    private bool MergeIntoStored(Entity<SlotStorageComponent> ent, EntityUid item, StackComponent stack)
    {
        foreach (var stored in ent.Comp.Container.ContainedEntities)
        {
            if (!TryComp<StackComponent>(stored, out var storedStack) || storedStack.StackTypeId != stack.StackTypeId)
                continue;

            var room = _stack.GetMaxCount(storedStack) - storedStack.Count;
            if (room <= 0)
                continue;

            var moved = Math.Min(room, stack.Count);
            _stack.SetCount(stored, storedStack.Count + moved, storedStack);
            var left = stack.Count - moved;
            _stack.SetCount(item, left, stack);
            if (left <= 0)
                return true;
        }

        return false;
    }

    public bool TryTake(Entity<SlotStorageComponent> ent, EntityUid item, EntityUid user, bool fromUi = false)
    {
        if (!ent.Comp.Container.Contains(item))
            return false;

        if (IsLocked(ent, user))
        {
            Notify(ent, user, "slot-storage-locked", fromUi);
            return false;
        }

        if (!Containers.Remove(item, ent.Comp.Container))
            return false;

        if (HasComp<StackComponent>(item))
            _stack.TryMergeToHands(item, user);
        else
            Hands.PickupOrDrop(user, item);

        PlaySound(ent.Comp.RemoveSound, ent, user, fromUi);
        return true;
    }

    /// <summary>
    /// Window buttons are handled by the server alone, so their feedback goes out from there.
    /// Clicks with an item are predicted, so the client shows its own.
    /// </summary>
    private void Notify(EntityUid ent, EntityUid user, string loc, bool fromUi)
    {
        if (fromUi)
            Popup.PopupEntity(Loc.GetString(loc), user, user);
        else
            Popup.PopupClient(Loc.GetString(loc), ent, user);
    }

    private void PlaySound(SoundSpecifier? sound, EntityUid ent, EntityUid user, bool fromUi)
    {
        if (fromUi)
            _audio.PlayPvs(sound, ent);
        else
            _audio.PlayPredicted(sound, ent, user);
    }

    /// <summary>Puts saved contents back, ignoring the slot count so nothing already stored is lost.</summary>
    public bool InsertRestored(Entity<SlotStorageComponent> ent, EntityUid item)
    {
        return Containers.Insert(item, ent.Comp.Container);
    }

    public void SetSlots(Entity<SlotStorageComponent?> ent, int slots)
    {
        if (!Resolve(ent, ref ent.Comp))
            return;

        ent.Comp.Slots = Math.Max(0, slots);
        Dirty(ent);
        ContentsChanged((ent, ent.Comp));
    }

    /// <summary>Called when stored items change without entering or leaving the container.</summary>
    protected virtual void ContentsChanged(Entity<SlotStorageComponent> ent)
    {
    }
}
