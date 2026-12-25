using Content.Shared.FixedPoint;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared._Forge.Genetics.Mutations;

/// <summary>
/// Pressure-adapted skin, halved blood volume, and a biological air sac inside the body.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentPause]
public sealed partial class GeneticOrganAdaptComponent : Component
{
    [DataField]
    public EntProtoId AirSacPrototype = "ClothingBackGeneticAirSac";

    [DataField]
    public float BloodVolumeFactor = 0.5f;

    [DataField]
    public FixedPoint2? OriginalBloodMaxVolume;

    [DataField]
    public EntityUid? AirSacEntity;

    [DataField]
    public bool AddedPressureImmunity;

    /// <summary>
    /// Air pressure in kPa under which the sac opens. Above it the sac closes and fills up again.
    /// </summary>
    [DataField]
    public float OpenPressure = 50f;

    /// <summary>
    /// Seconds a drained sac takes to fill.
    /// </summary>
    [DataField]
    public float RefillTime = 60f;

    /// <summary>
    /// What a full sac holds, read when it grows.
    /// </summary>
    [ViewVariables]
    public float FullMoles;

    [DataField]
    public TimeSpan CheckInterval = TimeSpan.FromSeconds(2);

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoPausedField]
    public TimeSpan NextCheck;
}
