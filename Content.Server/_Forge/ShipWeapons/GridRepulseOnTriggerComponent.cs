namespace Content.Server._Forge.ShipWeapons;

/// <summary>
/// On trigger, shoves the shuttle that was hit away from the gun that fired this. Ship shields absorb the shove.
/// </summary>
[RegisterComponent]
[Access(typeof(GridRepulseOnTriggerSystem))]
public sealed partial class GridRepulseOnTriggerComponent : Component
{
    /// <summary>Impulse per hit. A shuttle weighs half a unit per tile, so 400 tiles gain 20 m/s.</summary>
    [DataField]
    public float Impulse = 4000f;

    /// <summary>Repeated hits stop adding speed past this, in m/s along the push.</summary>
    [DataField]
    public float MaxSpeed = 25f;

    /// <summary>One shell can touch several walls in a tick, but pushes once.</summary>
    [ViewVariables]
    public bool Spent;
}
