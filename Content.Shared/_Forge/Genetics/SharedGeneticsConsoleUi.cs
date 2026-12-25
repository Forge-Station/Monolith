using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Genetics;

[Serializable, NetSerializable]
public enum GeneticsConsoleUiKey : byte
{
    Key,
}

[Serializable, NetSerializable]
public enum GeneticsConsoleAction : byte
{
    Irradiate,
    Identify,
    Activate,
    Deactivate,
    Isolate,
    Clean,
    Eject,
    PulseBlock,
    Print,
}

[Serializable, NetSerializable]
public enum GeneBlockHint : byte
{
    None = 0,
    OffTrack = 1,
    OnTrack = 2,
}

[Serializable, NetSerializable]
public sealed class GeneticsConsoleBoundUserInterfaceState : BoundUserInterfaceState
{
    public bool Powered;
    public bool ScannerConnected;
    public bool ScannerInRange;
    public bool ServerConnected;
    public bool OccupantPresent;
    public NetEntity? Occupant;
    public bool OccupantCritical;
    public string OccupantName = string.Empty;
    public string UniqueDna = string.Empty;
    public int Instability;
    public int InstabilityThreshold;
    public float Mutagen;
    public float MutagenMax;
    public float IrradiateCost;
    public float PulseCost;
    public float PrintCost;
    public string TubeVerdict = string.Empty;
    public GeneticsConsoleSampleEntry? Sample;
    public List<GeneticsConsoleBranchProgress> Progress = new();
    public List<string> HybridHints = new();
    public List<GeneticsConsoleBranchEntry> Branches = new();
    public List<GeneticsConsoleDiscoveryEntry> Discoveries = new();
    public List<GeneticsConsoleOrderEntry> Orders = new();
}

/// <summary>
/// Lab stages in the order a gene goes through them.
/// </summary>
[Serializable, NetSerializable]
public enum GeneLabStage : byte
{
    None,
    Gene,
    Clean,
    Amplify,
    Cut,
    Ligate,
    Culture,
}

/// <summary>
/// The tube in the console slot.
/// </summary>
[Serializable, NetSerializable]
public sealed class GeneticsConsoleSampleEntry
{
    public string Donor = string.Empty;
    public bool Plasmid;
    public int Purity;
    public bool Clean;
    public GeneLabStage Stage;
    public string Step = string.Empty;
    public List<GeneticsConsoleFragmentEntry> Fragments = new();
}

[Serializable, NetSerializable]
public sealed class GeneticsConsoleFragmentEntry
{
    /// <summary>
    /// The breed trace of the donor rather than a gene.
    /// </summary>
    public bool Entity;
    public string Name = string.Empty;
    public GeneBranch Branch;
    public int Copies;
    public List<string> Codons = new();
    public string Step = string.Empty;
}

[Serializable, NetSerializable]
public sealed class GeneticsConsoleBranchProgress
{
    public GeneBranch Branch;
    public int Known;
    public int Total;
}

[Serializable, NetSerializable]
public sealed class GeneticsConsoleBranchEntry
{
    public string Id = string.Empty;
    public GeneBranch Branch;
    public List<string> Sequence = new();
    public bool Expressed;
    public bool Discovered;
    public bool CanIsolate;
    public bool CanClean;
    public bool CanDeactivate;
    public string Title = string.Empty;
    public string Description = string.Empty;
    public List<byte> BlockHints = new();
    public List<GeneticsConsolePhenotypeEntry> Phenotypes = new();
}

[Serializable, NetSerializable]
public sealed class GeneticsConsolePhenotypeEntry
{
    public string GeneId = string.Empty;
    public string Name = string.Empty;
    public string Description = string.Empty;
    public GeneQuality Quality;
    public bool Active;
    public bool Assembled;
    public bool Forced;
    public bool CanIsolate;
    public bool CanDeactivate;
    public bool CanClean;
}

[Serializable, NetSerializable]
public sealed class GeneticsConsoleDiscoveryEntry
{
    public string GeneId = string.Empty;
    public string Name = string.Empty;
    public string Description = string.Empty;
    public GeneQuality Quality;
    public GeneBranch Branch;
    public List<string> Codons = new();
    public bool Complex;
    public string Parents = string.Empty;
}

[Serializable, NetSerializable]
public enum GeneOrderKind : byte
{
    Gene,
    Load,
    Hybrid,
}

[Serializable, NetSerializable]
public sealed class GeneticsConsoleOrderEntry
{
    public GeneOrderKind Kind;
    public string Title = string.Empty;

    /// <summary>
    /// Where to look for the gene: its branch, or the pair a hybrid is crossed from.
    /// </summary>
    public string Source = string.Empty;
    public int Reward;
    public int MinutesLeft;
}

[Serializable, NetSerializable]
public sealed class GeneticsConsoleActionMessage : BoundUserInterfaceMessage
{
    public GeneticsConsoleAction Action;
    public string? GeneId;
    public int? BlockIndex;

    public GeneticsConsoleActionMessage(GeneticsConsoleAction action, string? geneId = null, int? blockIndex = null)
    {
        Action = action;
        GeneId = geneId;
        BlockIndex = blockIndex;
    }
}
