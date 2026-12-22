using System.Numerics;
using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Leviathans.Components;

/// <summary>
/// One virtual body link of a void worm. Synced for client overlay; HP stays server-only.
/// </summary>
[DataDefinition, Serializable, NetSerializable]
public partial struct VoidWormPathPoint
{
    [DataField]
    public Vector2 Position;

    [DataField]
    public Angle Angle;

    [DataField]
    public bool Alive = true;
}
