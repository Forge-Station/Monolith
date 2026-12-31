using Robust.Shared.GameStates;

namespace Content.Shared._Forge.Leviathans.Components;

/// <summary>
/// Marks a living forge leviathan so its current sector hex is painted as habitat on the sector map.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class LeviathanSectorHabitatComponent : Component;
