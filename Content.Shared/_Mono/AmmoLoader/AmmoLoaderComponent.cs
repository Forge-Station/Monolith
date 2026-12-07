using Content.Shared._Forge.ShipAmmo; // Forge-Change
using Content.Shared.DeviceLinking;
using Robust.Shared.Containers;
using Robust.Shared.GameObjects;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Mono.AmmoLoader;

/// <summary>
/// Loading system that can transfer ammunition to linked ship artillery.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class AmmoLoaderComponent : Component
{
    public const string ContainerId = "ammo_loader";

    /// <summary>
    /// Container holding the ammo to be loaded.
    /// </summary>
    [ViewVariables]
    public Container Container = default!;

    /// <summary>
    /// Whether the loader is currently engaged for flushing.
    /// </summary>
    [DataField, AutoNetworkedField]
    public bool Engaged;

    /// <summary>
    /// Source port for sending load signals to linked artillery.
    /// </summary>
    [DataField(customTypeSerializer: typeof(ProtoId<SourcePortPrototype>))]
    public string LoadPort = "AmmoLoaderLoad";

    /// <summary>
    /// Maximum number of network connections allowed on this ammo loader. Connections beyond this limit will be rejected.
    /// </summary>
    [DataField, AutoNetworkedField]
    public int MaxConnections = 1;

    /// <summary>
    /// Maximum number of items that can be stored in the loader's container.
    /// </summary>
    [DataField, AutoNetworkedField]
    public int MaxCapacity = 1;

    // Forge-Change-Start: feed every anchored ship gun on this grid without a multitool link.
    /// <summary>
    /// When anchored, the loader lists every ship gun on its grid and can load them.
    /// </summary>
    [DataField]
    public bool AutoAssign = true;

    /// <summary>
    /// Top up assigned guns from storage on a timer.
    /// </summary>
    [DataField]
    public bool AutoReplenish = true;

    /// <summary>
    /// Ship guns currently on this loader's grid. Server-only, refreshed by the loader.
    /// </summary>
    [ViewVariables]
    public List<EntityUid> GridGuns = new();

    /// <summary>
    /// Cap per ammo class, in rounds. A class missing here has no cap of its own.
    /// </summary>
    [DataField]
    public Dictionary<ShipAmmoClass, int> ClassLimits = new();

    /// <summary>
    /// Space kept free for a class so one kind of ammo cannot crowd the others out.
    /// </summary>
    [DataField]
    public Dictionary<ShipAmmoClass, int> ClassReserve = new();
    // Forge-Change-End
}

