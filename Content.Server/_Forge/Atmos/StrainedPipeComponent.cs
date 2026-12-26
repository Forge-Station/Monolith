namespace Content.Server._Forge.Atmos;

/// <summary>A pipe holding far more pressure than any pump can make. It bursts unless the pressure drops in time.</summary>
[RegisterComponent, Access(typeof(PipeBurstSystem))]
public sealed partial class StrainedPipeComponent : Component
{
    /// <summary>Seconds the pipe has been over the limit.</summary>
    [ViewVariables]
    public float Strain;
}
