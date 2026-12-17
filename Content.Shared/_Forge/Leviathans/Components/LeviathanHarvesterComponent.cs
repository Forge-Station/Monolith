using Robust.Shared.GameStates;

namespace Content.Shared._Forge.Leviathans.Components;

/// <summary>
/// Industrial cutter capable of flensing forge leviathan carcasses. Kitchen knives are not enough.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class LeviathanHarvesterComponent : Component
{
    /// <summary>
    /// Multiplies stage do-after delay. Below 1 is faster.
    /// </summary>
    [DataField]
    public float SpeedModifier = 1f;
}
