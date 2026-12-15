using Content.Shared._Lua.AmmoLoader;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Forge.ShipAmmo;

/// <summary>Set the feed profile of one gun. Sent to a loader or to a gunnery console.</summary>
[Serializable, NetSerializable]
public sealed class ShipAmmoSetProfileMessage : BoundUserInterfaceMessage
{
    public readonly NetEntity Turret;
    public readonly ShipAmmoFeedMode Mode;
    public readonly EntProtoId? PreferredAmmo;

    public ShipAmmoSetProfileMessage(NetEntity turret, ShipAmmoFeedMode mode, EntProtoId? preferredAmmo)
    {
        Turret = turret;
        Mode = mode;
        PreferredAmmo = preferredAmmo;
    }
}

/// <summary>Force a refill of one gun now, whatever its feed mode.</summary>
[Serializable, NetSerializable]
public sealed class ShipAmmoFeedTurretMessage : BoundUserInterfaceMessage
{
    public readonly NetEntity Turret;

    public ShipAmmoFeedTurretMessage(NetEntity turret)
    {
        Turret = turret;
    }
}

/// <summary>Console tab opened or refreshed: ask for the state of the loader on this ship.</summary>
[Serializable, NetSerializable]
public sealed class ShipAmmoConsoleRequestMessage : BoundUserInterfaceMessage;

/// <summary>Console tab closed: stop sending the loader state.</summary>
[Serializable, NetSerializable]
public sealed class ShipAmmoConsoleCloseMessage : BoundUserInterfaceMessage;

/// <summary>Loader state for the gunnery console tab. State is null when the ship has no loader.</summary>
[Serializable, NetSerializable]
public sealed class ShipAmmoConsoleStateMessage : BoundUserInterfaceMessage
{
    public readonly AmmoLoaderBoundUserInterfaceState? State;

    public ShipAmmoConsoleStateMessage(AmmoLoaderBoundUserInterfaceState? state)
    {
        State = state;
    }
}
