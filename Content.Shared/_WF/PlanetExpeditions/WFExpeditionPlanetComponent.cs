using Content.Shared._WF.PlanetPois;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.Shared._WF.PlanetExpeditions;

/// <summary>
/// Stamped on an on-demand expedition world's ground so POI placement uses a thin mission table
/// instead of the surface's full settlement layout.
/// </summary>
[RegisterComponent]
public sealed partial class WFExpeditionPlanetComponent : Component
{
    [DataField]
    public ProtoId<WFPlanetPoiTablePrototype> PoiTable = "WFPoisExpeditionMission";
}
