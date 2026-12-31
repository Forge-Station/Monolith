using Content.Shared.StationRecords;
using Robust.Shared.Map;

namespace Content.Server._Forge.LivingNpc.Components;

/// <summary>Someone serving time in a cell where a living security NPC put them. The cell's timer runs the sentence.</summary>
[RegisterComponent, Access(typeof(LivingNpcArrestSystem))]
public sealed partial class LivingNpcPrisonerComponent : Component
{
    [ViewVariables]
    public EntityUid Cell;

    [ViewVariables]
    public EntityUid Timer;

    /// <summary>Where they were taken in tow.</summary>
    [ViewVariables]
    public EntityCoordinates? TakenAt;

    [ViewVariables]
    public string Reason = string.Empty;

    [ViewVariables]
    public StationRecordKey? Record;
}
