namespace Content.Server._Forge.Genetics.Components;

/// <summary>
/// Gene journal of one DNA server.
/// A console reads it only after the two are linked.
/// </summary>
[RegisterComponent]
public sealed partial class GeneticsServerComponent : Component
{
    public const string Port = "GeneticsServerReceiver";

    /// <summary>
    /// Genes read this round. Not a data field on purpose: a ship saved to the hangar or sold and loaded again
    /// must come back with an empty journal, the same way its R&amp;D is wiped.
    /// </summary>
    [ViewVariables]
    public HashSet<string> Discovered = new();
}
