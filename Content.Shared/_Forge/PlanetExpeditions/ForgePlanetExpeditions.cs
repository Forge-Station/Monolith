namespace Content.Shared._Forge.PlanetExpeditions;

public static class ForgePlanetExpeditions
{
    /// <summary>
    /// Time a crew has on site. A world spawned for the claim also stays this long, even when the objectives are done.
    /// </summary>
    public static readonly TimeSpan MissionDuration = TimeSpan.FromMinutes(60);
}
