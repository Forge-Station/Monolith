using Content.Shared._Lua.AmmoLoader;
using Content.Shared._Mono.AmmoLoader;
using Content.Shared.Tag;
using Content.Shared.Weapons.Ranged.Components;
using Robust.Shared.GameObjects;

namespace Content.Shared._Forge.ShipAmmo;

/// <summary>Per-class capacity rules of an ammo loader, on top of its total capacity.</summary>
public static class ShipAmmoStorage
{
    public static ShipAmmoClass Classify(IEntityManager entMan, EntityUid item)
    {
        if (entMan.TryGetComponent(item, out BallisticAmmoProviderComponent? _))
        {
            if (entMan.TryGetComponent(item, out TagComponent? tags))
            {
                foreach (var tag in tags.Tags)
                {
                    if (tag.Id.StartsWith("Magazine", StringComparison.Ordinal))
                        return ShipAmmoClass.Magazine;
                }
            }

            return ShipAmmoClass.Rounds;
        }

        if (entMan.HasComponent<CartridgeAmmoComponent>(item))
            return ShipAmmoClass.Rounds;

        return entMan.HasComponent<AmmoComponent>(item) ? ShipAmmoClass.Missile : ShipAmmoClass.Rounds;
    }

    public static ShipAmmoKind GetKind(IEntityManager entMan, EntityUid item)
    {
        if (entMan.HasComponent<BallisticAmmoProviderComponent>(item))
            return Classify(entMan, item) == ShipAmmoClass.Magazine ? ShipAmmoKind.Magazine : ShipAmmoKind.Box;

        if (entMan.HasComponent<CartridgeAmmoComponent>(item))
            return ShipAmmoKind.Round;

        return entMan.HasComponent<AmmoComponent>(item) ? ShipAmmoKind.Missile : ShipAmmoKind.Round;
    }

    public static Dictionary<ShipAmmoClass, int> GetUsage(IEntityManager entMan, AmmoLoaderComponent comp)
    {
        var usage = new Dictionary<ShipAmmoClass, int>();
        foreach (var contained in comp.Container.ContainedEntities)
        {
            var cls = Classify(entMan, contained);
            usage.TryGetValue(cls, out var current);
            usage[cls] = current + AmmoLoaderCapacity.GetStoredAmmoUnitCount(entMan, contained);
        }

        return usage;
    }

    /// <summary>True when the item fits the total capacity, its class cap and the reserves of the other classes.</summary>
    public static bool CanFit(IEntityManager entMan, AmmoLoaderComponent comp, EntityUid item, out ShipAmmoClass cls)
    {
        cls = Classify(entMan, item);
        var units = AmmoLoaderCapacity.GetStoredAmmoUnitCount(entMan, item);
        var usage = GetUsage(entMan, comp);

        var total = 0;
        foreach (var used in usage.Values)
            total += used;

        if (total + units > comp.MaxCapacity)
            return false;

        usage.TryGetValue(cls, out var classUsed);
        if (comp.ClassLimits.TryGetValue(cls, out var limit) && classUsed + units > limit)
            return false;

        var reserved = 0;
        foreach (var (other, reserve) in comp.ClassReserve)
        {
            if (other == cls)
                continue;

            usage.TryGetValue(other, out var otherUsed);
            reserved += Math.Max(0, reserve - otherUsed);
        }

        return total + units + reserved <= comp.MaxCapacity;
    }

    public static List<ShipAmmoClassUsage> BuildUsage(IEntityManager entMan, AmmoLoaderComponent comp)
    {
        var usage = GetUsage(entMan, comp);
        var list = new List<ShipAmmoClassUsage>();
        foreach (var cls in Enum.GetValues<ShipAmmoClass>())
        {
            usage.TryGetValue(cls, out var used);
            comp.ClassLimits.TryGetValue(cls, out var limit);
            comp.ClassReserve.TryGetValue(cls, out var reserve);
            if (used == 0 && limit == 0 && reserve == 0)
                continue;

            list.Add(new ShipAmmoClassUsage(cls, used, limit, reserve));
        }

        return list;
    }
}
