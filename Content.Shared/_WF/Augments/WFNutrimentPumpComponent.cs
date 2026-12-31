using Content.Shared.Nutrition.Prototypes;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared._WF.Augments;

/// <summary>
/// A nutriment pump in the torso: when its body is starving it feeds it a little, enough to stop the starving and
/// not enough to stop the hunger.
/// </summary>
[RegisterComponent, AutoGenerateComponentPause]
public sealed partial class WFNutrimentPumpComponent : Component
{
    /// <summary>The pump feeds while hunger is below this satiation threshold.</summary>
    [DataField]
    public SatiationValue Threshold = "Starving";

    /// <summary>The hunger one feed gives back.</summary>
    [DataField]
    public float Amount = 15f;

    /// <summary>How often the pump looks at its body's hunger.</summary>
    [DataField]
    public TimeSpan Interval = TimeSpan.FromSeconds(5);

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoPausedField]
    public TimeSpan NextCheck;
}
