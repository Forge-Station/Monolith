namespace Content.Shared._Forge.Pricing.Components;

/// <summary>
/// Runtime per-entity modifier applied to the resolved dynamic or static base price
/// (e.g., lathe ProductValueModifier on printed items).
/// </summary>
[RegisterComponent]
public sealed partial class DynamicPriceModifierComponent : Component
{
    [DataField]
    public double Multiplier = 1.0;

    [DataField]
    public double FlatOffset;
}
