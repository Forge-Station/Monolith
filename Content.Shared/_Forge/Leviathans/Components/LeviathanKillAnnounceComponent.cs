using Robust.Shared.GameStates;

namespace Content.Shared._Forge.Leviathans.Components;

/// <summary>
/// Marks an AI leviathan for a one-shot global kill announcement with the finishing shuttle's name.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class LeviathanKillAnnounceComponent : Component
{
    /// <summary>
    /// Locale id for the leviathan type (e.g. forge-leviathan-drake-round-end).
    /// </summary>
    [DataField(required: true)]
    public string TypeLocale = string.Empty;

    [ViewVariables]
    public bool Announced;

    /// <summary>
    /// Last player shuttle grid that damaged this leviathan (from DamageChanged origin).
    /// </summary>
    [ViewVariables]
    public EntityUid? LastAttackerShuttle;
}
