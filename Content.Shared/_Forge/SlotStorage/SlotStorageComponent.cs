using Content.Shared.Whitelist;
using Robust.Shared.Audio;
using Robust.Shared.Containers;
using Robust.Shared.GameStates;

namespace Content.Shared._Forge.SlotStorage;

/// <summary>
/// Storage shown as a list: each slot holds one item of any size, and a stack counts as one item.
/// Item size and weight do not matter. Containers cannot go in.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class SlotStorageComponent : Component
{
    /// <summary>Same id as grid storage, so items saved by the old storage load straight in.</summary>
    public const string ContainerId = "storagebase";

    /// <summary>How many items fit. Anything already inside past this stays, but nothing new goes in.</summary>
    [DataField, AutoNetworkedField]
    public int Slots = 3;

    [DataField]
    public EntityWhitelist? Whitelist;

    [DataField]
    public EntityWhitelist? Blacklist;

    /// <summary>Using an item on this entity puts the item in.</summary>
    [DataField]
    public bool ClickInsert = true;

    [DataField]
    public SoundSpecifier? InsertSound = new SoundCollectionSpecifier("storageRustle");

    [DataField]
    public SoundSpecifier? RemoveSound = new SoundCollectionSpecifier("storageRustle");

    [ViewVariables]
    public Container Container = default!;
}
