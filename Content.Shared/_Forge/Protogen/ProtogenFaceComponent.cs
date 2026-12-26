using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;

namespace Content.Shared._Forge.Protogen;

[Serializable, NetSerializable]
public enum ProtogenFaceState : byte
{
    Neutral,
    Happy,
    Sad,
    Angry,
    Alert,
    Glitch,
    Off,
    Love,

    /// <summary>Knocked out by an EMP: an error screen, until the visor restarts.</summary>
    Crash,
}

/// <summary>
/// The LED face and lights of a Protogen: a mood shown on them, and whether the body is running hot. The mood tints
/// the lights and swaps the face for that mood's one on the client; the markings themselves are not touched.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class ProtogenFaceComponent : Component
{
    [DataField, AutoNetworkedField]
    public ProtogenFaceState State = ProtogenFaceState.Neutral;

    /// <summary>The mood a temporary state falls back to: Off while down or asleep, otherwise the picked one.</summary>
    [AutoNetworkedField]
    public ProtogenFaceState Resting = ProtogenFaceState.Neutral;

    /// <summary>The mood picked in the face menu, kept until another is picked.</summary>
    [DataField, AutoNetworkedField]
    public ProtogenFaceState Picked = ProtogenFaceState.Neutral;

    /// <summary>The mouth moves until then.</summary>
    [AutoNetworkedField]
    public TimeSpan TalkUntil;

    /// <summary>The stock mood faces, drawn to fit this frame's visor.</summary>
    [DataField]
    public ResPath Faces = new("/Textures/_Forge/Mobs/Customization/Protogen/protogen/faces.rsi");

    [DataField]
    public EntProtoId Action = "ActionForgeProtogenFace";

    [ViewVariables]
    public EntityUid? ActionEntity;

    /// <summary>The shortest and longest an EMP keeps the visor down.</summary>
    [DataField]
    public TimeSpan MinCrash = TimeSpan.FromSeconds(4);

    [DataField]
    public TimeSpan MaxCrash = TimeSpan.FromSeconds(12);

    /// <summary>How fast the body moves while the systems restart after an EMP.</summary>
    [DataField]
    public float CrashSpeedModifier = 0.6f;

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
