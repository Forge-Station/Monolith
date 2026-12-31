using System.Linq;
using Content.Shared.Containers;
using Content.Shared.Inventory;
using Content.Shared.Preferences.Loadouts;
using Content.Shared.Radio.Components;
using Content.Shared.Roles;
using Content.Shared.Station.Systems;
using Robust.Shared.Containers;
using Robust.Shared.Prototypes;

namespace Content.Server._Forge.Radio;

/// <summary>
/// Gives a character with a built-in radio and no ears slot (an IPC) the keys of the headset its role hands out.
/// The headset itself has nowhere to go, so without this the role's channels were lost.
/// </summary>
public sealed partial class InternalHeadsetKeysSystem : EntitySystem
{
    [Dependency] private IComponentFactory _factory = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private SharedContainerSystem _container = default!;

    private const string EarsSlot = "ears";

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<PlayerRoleLoadoutEquipEvent>(OnRoleLoadout);
    }

    private void OnRoleLoadout(ref PlayerRoleLoadoutEquipEvent args)
    {
        if (!TryComp<EncryptionKeyHolderComponent>(args.Entity, out var holder) || _inventory.HasSlot(args.Entity, EarsSlot))
            return;

        foreach (var selected in args.Loadout.SelectedLoadouts.Values.SelectMany(group => group))
        {
            if (_proto.TryIndex(selected.Prototype, out var loadout))
                InsertKeys((args.Entity, holder), loadout);
        }
    }

    /// <summary>Copies the keys of the headset in some gear into the holder, skipping the ones it already has.</summary>
    private void InsertKeys(Entity<EncryptionKeyHolderComponent> holder, IEquipmentLoadout gear)
    {
        if (!_proto.TryIndex<EntityPrototype>(gear.GetGear(EarsSlot), out var headset)
            || !headset.TryComp<ContainerFillComponent>(out var fill, _factory)
            || !fill.Containers.TryGetValue(EncryptionKeyHolderComponent.KeyContainerName, out var keys))
            return;

        var present = holder.Comp.KeyContainer.ContainedEntities
            .Select(key => MetaData(key).EntityPrototype?.ID)
            .ToHashSet();

        foreach (var key in keys)
        {
            if (holder.Comp.KeyContainer.ContainedEntities.Count >= holder.Comp.KeySlots)
                return;

            if (!present.Add(key))
                continue;

            var spawned = Spawn(key, Transform(holder).Coordinates);
            if (!_container.Insert(spawned, holder.Comp.KeyContainer))
                Del(spawned);
        }
    }
}
