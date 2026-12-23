using Robust.Shared.GameStates;

namespace Content.Shared._Forge.Genetics.Mutations;

/// <summary>
/// An armour plate grown as a part of bone armour. It crumbles once it is taken out.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class GeneticBonePlateComponent : Component;
