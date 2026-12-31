namespace Content.Server._Forge.PlanetExpeditions;

/// <summary>
/// Marks the orbit layer of a world that is waiting to be deleted: no hull may enter it, leaving still works.
/// </summary>
[RegisterComponent]
public sealed partial class ForgeClosedWorldComponent : Component;
