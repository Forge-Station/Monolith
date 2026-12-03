using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.ShipyardService.Components;

/// <summary>
/// Console on a shipyard that repairs and upgrades a currently docked shuttle.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class ShipyardServiceConsoleComponent : Component
{
    [DataField]
    public int RepairBaseCost = 0;

    [DataField]
    public int RepairPerObjectCost = 50;

    [DataField]
    public int PartUpgradeCost = 15000;

    [DataField]
    public int ReinforceCost = 10000;

    [DataField]
    public int PlastitaniumCost = 20000;

    [DataField]
    public int VoidPlatingCost = 35000;

    /// <summary>
    /// Sheets of void plating consumed per wall upgraded to void plating.
    /// </summary>
    [DataField]
    public int VoidPlatingSheetsPerWall = 1;

    [DataField]
    public int VoidEmpLatticeCost = 45000;

    /// <summary>
    /// Ion organs consumed per wall upgraded to EMP lattice.
    /// </summary>
    [DataField]
    public int VoidEmpOrgansPerWall = 1;

    [DataField]
    public TimeSpan RepairCooldown = TimeSpan.FromMinutes(15);

    /// <summary>
    /// Machine part rating treated as "super" / T3 in this fork.
    /// </summary>
    [DataField]
    public int SuperPartRating = 4;

    [DataField]
    public Dictionary<string, EntProtoId> SuperPartPrototypes = new()
    {
        ["Capacitor"] = "SuperCapacitorStockPart",
        ["Manipulator"] = "PicoManipulatorStockPart",
        ["MatterBin"] = "SuperMatterBinStockPart",
        ["PowerCell"] = "PowerCellHyper"
    };

    /// <summary>
    /// Regular walls/windows upgraded to reinforced. Key is the current prototype id.
    /// </summary>
    [DataField]
    public Dictionary<EntProtoId, EntProtoId> RegularUpgrades = new()
    {
        ["WallSolid"] = "WallReinforced",
        ["WallSolidDiagonal"] = "WallReinforcedDiagonal",
        ["WallShuttleDiagonal"] = "WallReinforcedDiagonal",
        ["Window"] = "ReinforcedWindow",
        ["WindowDiagonal"] = "ReinforcedWindowDiagonal",
        ["WindowDirectional"] = "WindowReinforcedDirectional"
    };

    /// <summary>
    /// Reinforced (or shuttle-grade) structures upgraded to plastitanium.
    /// </summary>
    [DataField]
    public Dictionary<EntProtoId, EntProtoId> ReinforcedUpgrades = new()
    {
        ["WallReinforced"] = "WallPlastitanium",
        ["WallReinforcedDiagonal"] = "WallPlastitaniumDiagonal",
        ["WallShuttle"] = "WallPlastitanium",
        ["ShuttleWindow"] = "PlastitaniumWindow",
        ["ShuttleWindowDiagonal"] = "PlastitaniumWindowDiagonal",
        ["ReinforcedWindow"] = "PlastitaniumWindow",
        ["ReinforcedWindowDiagonal"] = "PlastitaniumWindowDiagonal"
    };

    /// <summary>
    /// Plastitanium walls upgraded to leviathan void plating (requires SheetVoidPlating on the shuttle).
    /// </summary>
    [DataField]
    public Dictionary<EntProtoId, EntProtoId> VoidPlatingUpgrades = new()
    {
        ["WallPlastitanium"] = "WallVoidPlating",
        ["WallPlastitaniumDiagonal"] = "WallVoidPlatingDiagonal"
    };

    /// <summary>
    /// Void plating upgraded to EMP-absorbing lattice (requires IonOrgan on the shuttle).
    /// </summary>
    [DataField]
    public Dictionary<EntProtoId, EntProtoId> VoidEmpLatticeUpgrades = new()
    {
        ["WallVoidPlating"] = "WallVoidEmpLattice",
        ["WallVoidPlatingDiagonal"] = "WallVoidEmpLatticeDiagonal"
    };

    [ViewVariables]
    public EntityUid? SelectedShuttle;

    [DataField]
    public EntProtoId UpgradeAction = "ActionShipyardServiceUpgrade";
}
