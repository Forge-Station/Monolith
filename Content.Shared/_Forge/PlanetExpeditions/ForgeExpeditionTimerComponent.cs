using Robust.Shared.GameStates;

namespace Content.Shared._Forge.PlanetExpeditions;

/// <summary>
/// On every map of a planet with an expedition clock running: everyone there sees the time left.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState, UnsavedComponent]
public sealed partial class ForgeExpeditionTimerComponent : Component
{
    /// <summary>Server time the clock runs out.</summary>
    [DataField, AutoNetworkedField]
    public TimeSpan EndTime;

    /// <summary>Whether the planet is removed at <see cref="EndTime"/>, rather than only the expedition ending.</summary>
    [DataField, AutoNetworkedField]
    public bool Closing;
}
