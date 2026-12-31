using Robust.Shared.Prototypes;

namespace Content.Server._Forge.Xenoarchaeology;

/// <summary>The artifact effects a research server has already described; each pays a discovery bonus once.</summary>
[RegisterComponent]
public sealed partial class ArtifactJournalComponent : Component
{
    [DataField]
    public HashSet<EntProtoId> Known = new();
}
