using Content.Shared.FixedPoint;
using Robust.Shared.Prototypes;

namespace Content.Server._Forge.Genetics.Components;

[RegisterComponent]
public sealed partial class GeneticsConsoleComponent : Component
{
    public const string ScannerPort = "GeneticsScannerSender";
    public const string ServerPort = "GeneticsServerSender";

    public const string TubeSlot = "tube";

    [DataField]
    public float MaxDistance = 4f;

    [ViewVariables]
    public EntityUid? Scanner;

    /// <summary>
    /// DNA servers linked from this console with a multitool or network configurator.
    /// </summary>
    [ViewVariables]
    public HashSet<EntityUid> Servers = new();

    [ViewVariables]
    public bool ScannerInRange = true;

    [DataField]
    public EntProtoId InjectorPrototype = "DnaInjector";

    /// <summary>
    /// Mutagen taken from the linked scanner to print one tube with a journaled gene.
    /// </summary>
    [DataField]
    public FixedPoint2 PrintCost = 10;

    /// <summary>
    /// Verdict of the last read of the tube in the slot.
    /// </summary>
    [ViewVariables]
    public string TubeVerdict = string.Empty;
}
