namespace Content.Shared._Forge.Genetics;

/// <summary>
/// The rack sprite grows one tube layer per inserted vial. Liquid layers are tinted from that vial's reagent.
/// </summary>
[RegisterComponent]
public sealed partial class GeneSampleRackVisualsComponent : Component
{
    public const int Slots = 8;
}
