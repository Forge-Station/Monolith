namespace Content.Server._WG.Contracts;

/// <summary>A contract board; cargo for its contracts is left beside it.</summary>
[RegisterComponent]
public sealed partial class WGContractBoardComponent : Component
{
    /// <summary>Which contractors post here, by their <see cref="Shared._WG.Contracts.WGContractorPrototype.Board"/>.</summary>
    [DataField]
    public string Board = Shared._WG.Contracts.WGContractBoards.Central;
}

/// <summary>Where a station hands out contract cargo; else its warp point, else its centre.</summary>
[RegisterComponent]
public sealed partial class WGContractDropComponent : Component;

/// <summary>A pickup terminal where crews claim courier cargo originating on this station.</summary>
[RegisterComponent]
public sealed partial class WGContractPickupConsoleComponent : Component;

/// <summary>A package, crate or recovered item that belongs to a live contract.</summary>
[RegisterComponent]
public sealed partial class WGContractItemComponent : Component
{
    [ViewVariables]
    public int Contract;

    /// <summary>Set once it has counted towards its contract, so its removal does not fail it.</summary>
    [ViewVariables]
    public bool Delivered;
}

/// <summary>Cargo an inspection contract asks to be searched; its holder's crew get a verb to do it.</summary>
[RegisterComponent]
public sealed partial class WGContractInspectableComponent : Component
{
    [ViewVariables]
    public int Contract;
}

/// <summary>Marks the Contracts PDA app.</summary>
[RegisterComponent]
public sealed partial class WGContractCartridgeComponent : Component;
