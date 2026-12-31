using Content.Shared._WF.SectorControl;
using Robust.Shared.Map;
using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Leviathans;

/// <summary>
/// Full set of hexes currently occupied by living forge leviathans, resent whenever the set changes.
/// </summary>
[Serializable, NetSerializable]
public sealed class ForgeLeviathanHabitatEvent : EntityEventArgs
{
    public MapId Map;
    public float CellSize = 3000f;
    public List<WFSectorCell> Cells = new();
}
