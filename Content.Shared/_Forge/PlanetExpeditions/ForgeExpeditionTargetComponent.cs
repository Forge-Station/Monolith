using System.Numerics;
using Robust.Shared.GameStates;

namespace Content.Shared._Forge.PlanetExpeditions;

/// <summary>
/// On the hull a planet expedition was claimed from, for as long as the mission runs: which world to fly to and where
/// its site is, so the helm can mark the world's orbit zone and the site, and the crew gets the right hints.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class ForgeExpeditionTargetComponent : Component
{
    /// <summary>The sector body of the world.</summary>
    [DataField, AutoNetworkedField]
    public NetEntity? Body;

    /// <summary>The world's display name.</summary>
    [DataField, AutoNetworkedField]
    public string World = string.Empty;

    /// <summary>Locale id of the site's name, once the site is armed.</summary>
    [DataField, AutoNetworkedField]
    public string? Site;

    /// <summary>The site's middle. Every layer of a world shares the sector's frame, so this is also where it is on the sector map.</summary>
    [DataField, AutoNetworkedField]
    public Vector2 SitePosition;

    /// <summary>Sector map position the autopilot is flying the hull to; null when it is not flying.</summary>
    [DataField, AutoNetworkedField]
    public Vector2? Autopilot;

    /// <summary>The station that claimed the mission; server-side bookkeeping.</summary>
    [ViewVariables]
    public EntityUid Station;
}
