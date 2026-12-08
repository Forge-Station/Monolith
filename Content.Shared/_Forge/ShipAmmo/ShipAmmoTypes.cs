using Robust.Shared.Serialization;

namespace Content.Shared._Forge.ShipAmmo;

/// <summary>How a ship gun is fed by its ammo loader.</summary>
[Serializable, NetSerializable]
public enum ShipAmmoFeedMode : byte
{
    /// <summary>The loader never feeds this gun on its own. The manual button still works.</summary>
    Off,

    /// <summary>Feed only when the gun has run dry.</summary>
    WhenEmpty,

    /// <summary>Keep the gun topped up whenever it is not full.</summary>
    TopUp,
}

/// <summary>Storage class of an ammo item. Loaders cap and reserve space per class.</summary>
[Serializable, NetSerializable]
public enum ShipAmmoClass : byte
{
    /// <summary>Magazines and cassettes that go into a gun slot.</summary>
    Magazine,

    /// <summary>Round boxes and loose shells or cartridges.</summary>
    Rounds,

    /// <summary>Missiles and torpedoes.</summary>
    Missile,
}

/// <summary>What an item in storage physically is, so a box never reads as a magazine or a loose shell.</summary>
[Serializable, NetSerializable]
public enum ShipAmmoKind : byte
{
    /// <summary>A magazine or drum that goes into a gun slot.</summary>
    Magazine,

    /// <summary>A box of rounds that is emptied into a gun.</summary>
    Box,

    /// <summary>A loose shell or cartridge.</summary>
    Round,

    /// <summary>A missile or torpedo.</summary>
    Missile,
}

/// <summary>What the loader table shows for a gun.</summary>
[Serializable, NetSerializable]
public enum ShipAmmoGunStatus : byte
{
    Ok,
    Low,
    Empty,

    /// <summary>The gun is empty and the loader has nothing it accepts.</summary>
    NoStock,

    /// <summary>The preferred ammo is set but not in stock.</summary>
    PreferredMissing,

    /// <summary>The gun is locked against ammo changes.</summary>
    Locked,

    /// <summary>Unlimited supply, nothing to load.</summary>
    Infinite,

    /// <summary>The gun takes no ammo from a loader, an energy weapon for one.</summary>
    NotApplicable,
}

[Serializable, NetSerializable]
public sealed class ShipAmmoClassUsage
{
    public ShipAmmoClass Class;
    public int Used;

    /// <summary>Cap for the class, 0 when it has none.</summary>
    public int Limit;

    /// <summary>Space kept free for this class, 0 when none.</summary>
    public int Reserve;

    public ShipAmmoClassUsage()
    {
    }

    public ShipAmmoClassUsage(ShipAmmoClass cls, int used, int limit, int reserve)
    {
        Class = cls;
        Used = used;
        Limit = limit;
        Reserve = reserve;
    }
}
