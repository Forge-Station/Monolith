using System.Linq;
using Content.Shared._Forge.ArmorPlates;
using Content.Shared._Forge.Genetics.Mutations;
using Content.Shared.Actions;
using Content.Shared.Damage;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction.Components;
using Content.Shared.Inventory;
using Content.Shared.Popups;
using Robust.Shared.Containers;

namespace Content.Server._Forge.Genetics.Mutations;

/// <summary>
/// The combat skeleton: a bone spear to stab with or throw, and bone armour worn until it is drawn back in.
/// </summary>
public sealed partial class GeneticBoneWeaponSystem : EntitySystem
{
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private ForgeArmorPlateSystem _plates = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private SharedActionsSystem _actions = default!;
    [Dependency] private SharedContainerSystem _containers = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedPopupSystem _popup = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<GeneticBoneWeaponComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<GeneticBoneWeaponComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<GeneticBoneWeaponComponent, GeneticBoneWeaponActionEvent>(OnSpear);
        SubscribeLocalEvent<GeneticBoneWeaponComponent, GeneticBoneArmorActionEvent>(OnArmor);
        SubscribeLocalEvent<GeneticBonePlateComponent, EntGotRemovedFromContainerMessage>(OnPlateRemoved);
    }

    private void OnStartup(Entity<GeneticBoneWeaponComponent> ent, ref ComponentStartup args)
    {
        _actions.AddAction(ent.Owner, ref ent.Comp.ActionEntity, ent.Comp.Action);
        _actions.AddAction(ent.Owner, ref ent.Comp.ArmorActionEntity, ent.Comp.ArmorAction);
    }

    private void OnShutdown(Entity<GeneticBoneWeaponComponent> ent, ref ComponentShutdown args)
    {
        // Worn pieces go with the body, and a spear left behind outlives its owner.
        if (TerminatingOrDeleted(ent))
            return;

        _actions.RemoveAction(ent.Owner, ent.Comp.ActionEntity);
        _actions.RemoveAction(ent.Owner, ent.Comp.ArmorActionEntity);
        QueueDel(ent.Comp.SpawnedWeapon);
        RetractArmor(ent);
    }

    private void OnSpear(Entity<GeneticBoneWeaponComponent> ent, ref GeneticBoneWeaponActionEvent args)
    {
        if (args.Handled)
            return;

        // The spear in hand goes back in for free.
        if (ent.Comp.SpawnedWeapon is { } held && _hands.IsHolding(ent.Owner, held))
        {
            args.Handled = true;
            QueueDel(held);
            ent.Comp.SpawnedWeapon = null;
            _popup.PopupEntity(Loc.GetString("gene-bone-weapon-retracted"), ent.Owner, ent.Owner);
            return;
        }

        var weapon = Spawn(ent.Comp.WeaponPrototype, Transform(ent.Owner).Coordinates);
        if (!_hands.TryPickupAnyHand(ent.Owner, weapon, checkActionBlocker: false))
        {
            QueueDel(weapon);
            _popup.PopupEntity(Loc.GetString("gene-bone-weapon-drop"), ent.Owner, ent.Owner, PopupType.SmallCaution);
            return;
        }

        args.Handled = true;
        QueueDel(ent.Comp.SpawnedWeapon);
        ent.Comp.SpawnedWeapon = weapon;
        Tear(ent.Owner, ent.Comp.GrowSlash);
        _popup.PopupEntity(Loc.GetString("gene-bone-weapon-grown"), ent.Owner, ent.Owner);
    }

    private void OnArmor(Entity<GeneticBoneWeaponComponent> ent, ref GeneticBoneArmorActionEvent args)
    {
        if (args.Handled)
            return;

        if (RetractArmor(ent))
        {
            args.Handled = true;
            _popup.PopupEntity(Loc.GetString("gene-bone-armor-retracted"), ent.Owner, ent.Owner);
            return;
        }

        foreach (var (slot, prototype) in ent.Comp.ArmorPrototypes)
        {
            if (!_inventory.HasSlot(ent.Owner, slot) || _inventory.TryGetSlotEntity(ent.Owner, slot, out _))
                continue;

            var piece = Spawn(prototype, Transform(ent.Owner).Coordinates);
            if (_inventory.TryEquip(ent.Owner, piece, slot, silent: true, force: true))
                ent.Comp.SpawnedArmor.Add(piece);
            else
                QueueDel(piece);
        }

        if (ent.Comp.SpawnedArmor.Count == 0)
        {
            _popup.PopupEntity(Loc.GetString("gene-bone-armor-blocked"), ent.Owner, ent.Owner, PopupType.SmallCaution);
            return;
        }

        args.Handled = true;
        Tear(ent.Owner, ent.Comp.ArmorSlash);
        _popup.PopupEntity(Loc.GetString("gene-bone-armor-grown"), ent.Owner, ent.Owner);
    }

    private bool RetractArmor(Entity<GeneticBoneWeaponComponent> ent)
    {
        var any = false;
        foreach (var piece in ent.Comp.SpawnedArmor)
        {
            if (TerminatingOrDeleted(piece))
                continue;

            any = true;
            DropForeignPlates(piece);
            RemComp<UnremoveableComponent>(piece);
            QueueDel(piece);
        }

        ent.Comp.SpawnedArmor.Clear();
        return any;
    }

    /// <summary>
    /// Someone may have put a real plate where a bone one broke. That plate is not ours to eat.
    /// </summary>
    private void DropForeignPlates(EntityUid piece)
    {
        if (!TryComp<ForgePlateCarrierComponent>(piece, out var carrier))
            return;

        foreach (var (_, plate) in _plates.GetPlates((piece, carrier)).ToList())
        {
            if (!HasComp<GeneticBonePlateComponent>(plate))
                _containers.TryRemoveFromContainer(plate.Owner, force: true);
        }
    }

    private void OnPlateRemoved(Entity<GeneticBonePlateComponent> ent, ref EntGotRemovedFromContainerMessage args)
    {
        if (!TerminatingOrDeleted(ent))
            QueueDel(ent);
    }

    private void Tear(EntityUid uid, float amount)
    {
        var damage = new DamageSpecifier();
        damage.DamageDict["Slash"] = amount;
        _damageable.TryChangeDamage(uid, damage, ignoreResistances: true, interruptsDoAfters: false);
    }
}
