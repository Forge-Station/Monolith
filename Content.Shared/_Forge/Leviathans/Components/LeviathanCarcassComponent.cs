using Content.Shared.DoAfter;
using Content.Shared.Storage;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;

namespace Content.Shared._Forge.Leviathans.Components;

/// <summary>
/// Multi-stage industrial harvest of a dead forge leviathan. Replaces knife <c>Butcherable</c>.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class LeviathanCarcassComponent : Component
{
    /// <summary>Ordered harvest steps. Completing the last one destroys the carcass.</summary>
    [DataField(required: true)]
    public List<LeviathanHarvestStage> Stages = new();

    [DataField, AutoNetworkedField]
    public int StageIndex;

    /// <summary>Running harvest do-after, if any. Checked against the do-after system so it can never get stuck.</summary>
    [ViewVariables]
    public DoAfterId? ActiveDoAfter;

    /// <summary>Optional sound played when a stage finishes.</summary>
    [DataField]
    public SoundSpecifier? SoundComplete = new SoundPathSpecifier("/Audio/Weapons/Guns/Hits/energy_meat1.ogg");
}

[DataDefinition]
public sealed partial class LeviathanHarvestStage
{
    /// <summary>Popup / examine key for this step (e.g. forge-leviathan-harvest-flense).</summary>
    [DataField(required: true)]
    public LocId Name = string.Empty;

    /// <summary>Base do-after duration in seconds before tool speed modifiers.</summary>
    [DataField]
    public float Delay = 60f;

    [DataField(required: true)]
    public List<EntitySpawnEntry> Spawned = new();
}
