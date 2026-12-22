using System.Numerics;
using Robust.Shared.GameStates;

namespace Content.Shared._Forge.Genetics.Components;

/// <summary>
/// On a body standing inside a DNA modifier. The client lifts its sprite so it lines up with the glass.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class InsideDnaModifierComponent : Component
{
    [ViewVariables]
    public Vector2 PreviousOffset;
}
