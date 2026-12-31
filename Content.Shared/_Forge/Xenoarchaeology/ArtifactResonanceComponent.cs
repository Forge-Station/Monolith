using Robust.Shared.GameStates;

namespace Content.Shared._Forge.Xenoarchaeology;

/// <summary>
/// How far a crew has pushed an artifact since its points were last extracted. Every node unlocked in a row raises
/// the payout, a failed attempt halves the chain and extracting cashes it in.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class ArtifactResonanceComponent : Component
{
    /// <summary>Nodes unlocked in a row.</summary>
    [DataField, AutoNetworkedField]
    public int Chain;
}
