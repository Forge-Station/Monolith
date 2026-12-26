namespace Content.Shared._Forge.LivingNpc.Components;

/// <summary>
/// Marks the inside of a brig cell. Living security NPCs put offenders here and start the nearest brig timer,
/// so a cell without a timer nearby is not used.
/// </summary>
[RegisterComponent]
public sealed partial class LivingNpcCellComponent : Component
{
    /// <summary>How far from the marker the cell's timer may hang.</summary>
    [DataField]
    public float TimerRange = 5f;

    /// <summary>A prisoner further than this from the marker has escaped.</summary>
    [DataField]
    public float Radius = 4.5f;

    /// <summary>If set, only NPCs with this group use the cell.</summary>
    [DataField]
    public string? Group;
}
