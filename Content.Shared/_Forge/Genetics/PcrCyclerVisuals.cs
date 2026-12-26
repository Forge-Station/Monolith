using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Genetics;

[Serializable, NetSerializable]
public enum PcrCyclerVisuals : byte
{
    Loaded,
}

[Serializable, NetSerializable]
public enum PcrCyclerVisualLayers : byte
{
    Vial,
}
