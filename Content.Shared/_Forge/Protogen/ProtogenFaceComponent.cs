using Robust.Shared.GameStates;

namespace Content.Shared._Forge.Protogen;

public enum ProtogenFaceState : byte
{
    Neutral,
    Happy,
    Sad,
    Angry,
    Alert,
    Glitch,
    Off,
}

/// <summary>
/// The LED face and lights of a Protogen: a mood shown on them, and whether the body is running hot. The mood tints
/// the face layers on the client; the markings themselves are not touched.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class ProtogenFaceComponent : Component
{
    [DataField, AutoNetworkedField]
    public ProtogenFaceState State = ProtogenFaceState.Neutral;

    /// <summary>The mood a temporary state falls back to: Off while down or asleep, otherwise Neutral.</summary>
    [AutoNetworkedField]
    public ProtogenFaceState Resting = ProtogenFaceState.Neutral;

    /// <summary>When a temporary mood ends. Server only.</summary>
    public TimeSpan? ResetAt;

    /// <summary>Running hot: slower, and the face glitches. Server sets it from the body temperature.</summary>
    [DataField, AutoNetworkedField]
    public bool Overheated;

    /// <summary>Body temperature (K) from which the body counts as overheated.</summary>
    [DataField]
    public float OverheatAt = 345f;

    /// <summary>Temperature (K) it cools to before the overheat ends, so it does not flicker at the threshold.</summary>
    [DataField]
    public float OverheatRecoverAt = 335f;

    [DataField]
    public float OverheatSpeedModifier = 0.8f;
}
