using Content.Shared._WF.CustomMarkings;

namespace Content.Shared._Forge.Protogen;

/// <summary>Which moods a player can pick, and which custom marking is worn for each.</summary>
public static class ProtogenFaces
{
    /// <summary>The moods in the face menu, in the order it shows them. Off and Crash are never picked.</summary>
    public static readonly IReadOnlyList<ProtogenFaceState> Pickable = new[]
    {
        ProtogenFaceState.Neutral,
        ProtogenFaceState.Happy,
        ProtogenFaceState.Love,
        ProtogenFaceState.Alert,
        ProtogenFaceState.Angry,
        ProtogenFaceState.Sad,
        ProtogenFaceState.Glitch,
    };

    /// <summary>The placement of the custom marking that draws a mood, or null for a mood that has none.</summary>
    public static CustomMarkingPlacement? PlacementOf(ProtogenFaceState state)
    {
        return state switch
        {
            ProtogenFaceState.Happy => CustomMarkingPlacement.FaceHappy,
            ProtogenFaceState.Sad => CustomMarkingPlacement.FaceSad,
            ProtogenFaceState.Angry => CustomMarkingPlacement.FaceAngry,
            ProtogenFaceState.Alert => CustomMarkingPlacement.FaceAlert,
            ProtogenFaceState.Love => CustomMarkingPlacement.FaceLove,
            ProtogenFaceState.Glitch => CustomMarkingPlacement.FaceGlitch,
            _ => null,
        };
    }
}
