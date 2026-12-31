using Robust.Shared.Serialization;

namespace Content.Shared._Forge.SlotStorage;

[Serializable, NetSerializable]
public enum SlotStorageUiKey : byte
{
    Key,
}

[Serializable, NetSerializable]
public sealed class SlotStorageEntry
{
    public NetEntity Item;
    public string Name = string.Empty;
    public string? Prototype;
    public int Count = 1;
    public bool Readable;
}

[Serializable, NetSerializable]
public sealed class SlotStorageBoundUiState : BoundUserInterfaceState
{
    public List<SlotStorageEntry> Entries = new();
    public int Slots;

    /// <summary>Only look: nothing goes in or comes out. Papers still open for reading.</summary>
    public bool Locked;
}

/// <summary>Puts the item in the active hand into a free slot.</summary>
[Serializable, NetSerializable]
public sealed class SlotStorageInsertMessage : BoundUserInterfaceMessage;

[Serializable, NetSerializable]
public sealed class SlotStorageTakeMessage(NetEntity item) : BoundUserInterfaceMessage
{
    public readonly NetEntity Item = item;
}

[Serializable, NetSerializable]
public sealed class SlotStorageReadMessage(NetEntity item) : BoundUserInterfaceMessage
{
    public readonly NetEntity Item = item;
}

/// <summary>
/// Raised on the storage to ask whether its contents may change right now.
/// The company safe locks itself for anyone without the safe permission.
/// </summary>
[ByRefEvent]
public record struct SlotStorageLockedEvent(EntityUid? User, bool Locked = false);
