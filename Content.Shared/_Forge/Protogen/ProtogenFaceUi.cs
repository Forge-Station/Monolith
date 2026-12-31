using Content.Shared.Actions;
using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Protogen;

[Serializable, NetSerializable]
public enum ProtogenFaceUiKey : byte
{
    Key,
}

/// <summary>Client to server: keep this mood on my face until I pick another.</summary>
[Serializable, NetSerializable]
public sealed class ProtogenFaceSelectMessage(ProtogenFaceState state) : BoundUserInterfaceMessage
{
    public readonly ProtogenFaceState State = state;
}

/// <summary>The action that opens the face menu.</summary>
public sealed partial class ProtogenFaceMenuEvent : InstantActionEvent;
