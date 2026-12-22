using Robust.Shared.GameStates;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared._Forge.Genetics.Mutations;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentPause]
public sealed partial class GeneticCoughComponent : Component
{
    [DataField]
    public float MinInterval = 12f;

    [DataField]
    public float MaxInterval = 35f;

    [DataField]
    public string Emote = "Cough";

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoPausedField]
    public TimeSpan NextIncident;

    /// <summary>
    /// One entry per gene. Cough, sneeze and hysteria share this component and keep their own timers.
    /// </summary>
    [DataField]
    public Dictionary<string, GeneticCoughSource> Sources = new();
}

[DataDefinition]
public sealed partial class GeneticCoughSource
{
    [DataField]
    public string Emote = "Cough";

    [DataField]
    public float MinInterval = 12f;

    [DataField]
    public float MaxInterval = 35f;

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer))]
    public TimeSpan NextIncident;
}
