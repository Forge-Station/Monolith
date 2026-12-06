namespace Content.Server._Forge.PlanetExpeditions;

/// <summary>
/// On a station whose planet expedition is being flown in: the claiming hull jumps across the sector to the world,
/// then hops into orbit right above the site, and the crew takes the descent from there.
/// </summary>
[RegisterComponent, UnsavedComponent]
public sealed partial class ForgeExpeditionRouteComponent : Component
{
    /// <summary>The hull the expedition was claimed from.</summary>
    [ViewVariables]
    public EntityUid Hull;

    [ViewVariables]
    public ForgeExpeditionRouteStage Stage = ForgeExpeditionRouteStage.Plotting;

    /// <summary>The helm whose autopilot is flying the hull, while <see cref="ForgeExpeditionRouteStage.Cruising"/>.</summary>
    [ViewVariables]
    public EntityUid Helm;

    /// <summary>Retries wait until this time.</summary>
    [ViewVariables]
    public TimeSpan NextAttempt;

    /// <summary>Failed jump or orbit attempts; the route is handed to the pilot after a few.</summary>
    [ViewVariables]
    public int Failures;

    /// <summary>The last refusal announced, so the same one is not repeated every retry.</summary>
    [ViewVariables]
    public string? LastRefusal;
}

public enum ForgeExpeditionRouteStage : byte
{
    /// <summary>Waiting for the site to be armed, or for the hull to be able to jump.</summary>
    Plotting,

    /// <summary>The helm's autopilot is flying the hull to the world's orbit zone.</summary>
    Cruising,

    /// <summary>The FTL jump to the world's orbit range is under way, or the hull is there and the hop is next.</summary>
    Jumping,

    /// <summary>The hop from the sector into orbit above the site is under way.</summary>
    Inserting,
}
