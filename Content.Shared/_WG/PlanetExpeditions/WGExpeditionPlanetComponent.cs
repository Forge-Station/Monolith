using Content.Shared._WG.PlanetPois;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.Shared._WG.PlanetExpeditions;

/// <summary>
/// Stamped on an on-demand expedition world's ground so POI placement uses a thin mission table
/// instead of the surface's full settlement layout.
/// </summary>
[RegisterComponent]
public sealed partial class WGExpeditionPlanetComponent : Component
{
    [DataField]
    public ProtoId<WGPlanetPoiTablePrototype> PoiTable = "WGPoisExpeditionMission";
}
