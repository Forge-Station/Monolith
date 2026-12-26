using Content.Shared._Forge.ShipAmmo;
using Content.Shared._Mono.ShipGuns;
using Robust.Shared.Maths;

namespace Content.Client._Forge.ShipAmmo;

internal static class ShipAmmoVisuals
{
    public static Color StatusColor(ShipAmmoGunStatus status)
    {
        return status switch
        {
            ShipAmmoGunStatus.Ok => Color.FromHex("#7fd88f"),
            ShipAmmoGunStatus.Low => Color.FromHex("#e6c453"),
            ShipAmmoGunStatus.Empty => Color.FromHex("#e5675d"),
            ShipAmmoGunStatus.NoStock => Color.FromHex("#b3423a"),
            ShipAmmoGunStatus.PreferredMissing => Color.FromHex("#e8964f"),
            ShipAmmoGunStatus.Locked => Color.FromHex("#8a93a3"),
            ShipAmmoGunStatus.NotApplicable => Color.FromHex("#5b6573"),
            _ => Color.FromHex("#7ec8e3"),
        };
    }

    /// <summary>Colour of a gun class. Chosen apart from the status colours so the two never read alike.</summary>
    public static Color TypeColor(ShipGunType type)
    {
        return type switch
        {
            ShipGunType.Ballistic => ShipAmmoTheme.IsRetro ? Color.FromHex("#c97a45") : Color.FromHex("#d1895b"),
            ShipGunType.Missile => Color.FromHex("#b48cf2"),
            ShipGunType.Energy => ShipAmmoTheme.IsRetro ? Color.FromHex("#7fc7a8") : Color.FromHex("#4fd1d9"),
            _ => Color.FromHex("#8a93a3"),
        };
    }

    public static Color KindColor(ShipAmmoKind kind)
    {
        return kind switch
        {
            ShipAmmoKind.Magazine => ShipAmmoTheme.IsRetro ? Color.FromHex("#9db8c9") : Color.FromHex("#6ea8fe"),
            ShipAmmoKind.Box => Color.FromHex("#e0b84f"),
            ShipAmmoKind.Round => Color.FromHex("#a9b8c6"),
            _ => Color.FromHex("#b48cf2"),
        };
    }

    public static string KindText(ShipAmmoKind kind)
    {
        return Loc.GetString($"ship-ammo-kind-{kind.ToString().ToLowerInvariant()}");
    }

    public static string TypeText(ShipGunType type)
    {
        return Loc.GetString($"ship-ammo-type-{type.ToString().ToLowerInvariant()}");
    }

    public static string StatusText(ShipAmmoGunStatus status)
    {
        return Loc.GetString($"ship-ammo-status-{status.ToString().ToLowerInvariant()}");
    }

    /// <summary>Lower is worse. Used to show the worst state of a group of guns.</summary>
    public static int StatusPriority(ShipAmmoGunStatus status)
    {
        return status switch
        {
            ShipAmmoGunStatus.NoStock => 0,
            ShipAmmoGunStatus.Empty => 1,
            ShipAmmoGunStatus.PreferredMissing => 2,
            ShipAmmoGunStatus.Low => 3,
            ShipAmmoGunStatus.Locked => 4,
            ShipAmmoGunStatus.Ok => 5,
            ShipAmmoGunStatus.Infinite => 6,
            _ => 7,
        };
    }

    public static bool IsProblem(ShipAmmoGunStatus status)
    {
        return status is not (ShipAmmoGunStatus.Ok or ShipAmmoGunStatus.Infinite or ShipAmmoGunStatus.NotApplicable);
    }
}
