namespace Content.Server._Forge.Genetics.Mutations;

/// <summary>
/// On an object flung by telekinesis that does no throw damage of its own: it hits by weight, once.
/// </summary>
[RegisterComponent]
public sealed partial class TelekineticImpactComponent : Component
{
    [ViewVariables]
    public EntityUid Thrower;

    [ViewVariables]
    public float Damage;
}
