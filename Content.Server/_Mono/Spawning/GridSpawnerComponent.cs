using Content.Shared.Dataset;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Server._Mono.Spawning;

/// <summary>
/// Immediately loads in a grid at the location of this entity.
/// </summary>
[RegisterComponent]
public sealed partial class GridSpawnerComponent : Component
{
    [DataField(required: true)]
    public ResPath Path = ResPath.Empty; // Forge-Change: the default was a removed drone map

    [DataField]
    public ProtoId<LocalizedDatasetPrototype>? NameDataset = null;

    [DataField, AlwaysPushInheritance]
    public ComponentRegistry AddComponents = new();

    [DataField]
    public bool NameGrid = true;
}


