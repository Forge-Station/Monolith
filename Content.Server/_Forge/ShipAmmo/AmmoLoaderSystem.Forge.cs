using Content.Shared._Forge.ShipAmmo;
using Content.Shared._Lua.AmmoLoader;
using Content.Shared._Mono.AmmoLoader;
using Content.Shared.Weapons.Ranged.Components;
using Robust.Shared.Containers;
using Robust.Shared.Prototypes;

namespace Content.Server._Mono.AmmoLoader;

// Forge: per-gun feed profiles, forced refills and storage classes of the ammo loader.
public sealed partial class AmmoLoaderSystem
{
    /// <summary>Whether the item is ammo the loader could hold if there were room.</summary>
    private bool IsLoadableAmmo(EntityUid item)
    {
        if (AmmoLoaderCapacity.IsEmptyAmmoContainer(EntityManager, item))
            return false;

        return HasComp<BallisticAmmoProviderComponent>(item)
               || HasComp<AmmoComponent>(item)
               || HasComp<CartridgeAmmoComponent>(item);
    }

    /// <summary>The item is ammo and the loader would take it, were it not for a class cap or reserve.</summary>
    private bool IsBlockedByClassRules(Entity<AmmoLoaderComponent> loader, EntityUid item)
    {
        if (!Transform(loader).Anchored || !IsLoadableAmmo(item))
            return false;

        return !ShipAmmoStorage.CanFit(EntityManager, loader.Comp, item, out _);
    }

    public ShipAmmoFeedMode GetFeedMode(EntityUid gun)
    {
        return CompOrNull<ShipAmmoFeedComponent>(gun)?.Mode ?? ShipAmmoFeedMode.WhenEmpty;
    }

    public EntProtoId? GetPreferredAmmo(EntityUid gun)
    {
        return CompOrNull<ShipAmmoFeedComponent>(gun)?.PreferredAmmo;
    }

    /// <summary>Distinct ammo prototypes in storage that fit the gun, fullest first.</summary>
    public List<EntProtoId> GetCompatibleAmmo(Entity<AmmoLoaderComponent> loader, EntityUid gun)
    {
        var counts = new Dictionary<EntProtoId, int>();
        foreach (var contained in loader.Comp.Container.ContainedEntities)
        {
            if (AmmoLoaderCapacity.IsEmptyAmmoContainer(EntityManager, contained))
                continue;

            if (MetaData(contained).EntityPrototype?.ID is not { } proto)
                continue;

            if (!IsAmmoCompatible(loader, gun, contained))
                continue;

            var id = new EntProtoId(proto);
            counts.TryGetValue(id, out var current);
            counts[id] = current + AmmoLoaderCapacity.GetStoredAmmoUnitCount(EntityManager, contained);
        }

        var list = new List<EntProtoId>(counts.Keys);
        list.Sort((a, b) => counts[b].CompareTo(counts[a]));
        return list;
    }

    public ShipAmmoGunStatus GetGunStatus(Entity<AmmoLoaderComponent> loader, EntityUid gun)
    {
        if (IsInfiniteSupply(gun))
            return ShipAmmoGunStatus.Infinite;

        if (!TryGetTurretAmmoState(gun, out _, out var count, out var capacity, out var canModify))
            return ShipAmmoGunStatus.NotApplicable;

        if (!canModify)
            return ShipAmmoGunStatus.Locked;

        var preferred = GetPreferredAmmo(gun);
        if (preferred != null && !HasStock(loader, gun, preferred.Value))
            return ShipAmmoGunStatus.PreferredMissing;

        if (count <= 0)
            return GetCompatibleAmmo(loader, gun).Count == 0 ? ShipAmmoGunStatus.NoStock : ShipAmmoGunStatus.Empty;

        return capacity > 0 && count * 4 <= capacity ? ShipAmmoGunStatus.Low : ShipAmmoGunStatus.Ok;
    }

    private bool HasStock(Entity<AmmoLoaderComponent> loader, EntityUid gun, EntProtoId proto)
    {
        foreach (var contained in loader.Comp.Container.ContainedEntities)
        {
            if (MetaData(contained).EntityPrototype?.ID != proto.Id)
                continue;

            if (!AmmoLoaderCapacity.IsEmptyAmmoContainer(EntityManager, contained) &&
                IsAmmoCompatible(loader, gun, contained))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Feeds one gun from storage. Automatic feeding follows the gun's mode, a forced one ignores it.
    /// A gun that still holds rounds is never switched to another ammo type.
    /// </summary>
    public bool TryFeedGun(Entity<AmmoLoaderComponent> loader, EntityUid gun, EntityUid? user = null, bool force = false)
    {
        if (IsInfiniteSupply(gun))
            return false;

        var profile = CompOrNull<ShipAmmoFeedComponent>(gun);
        var mode = profile?.Mode ?? ShipAmmoFeedMode.WhenEmpty;
        if (!force && mode == ShipAmmoFeedMode.Off)
            return false;

        if (!TryGetTurretAmmoState(gun, out var loadedProto, out var count, out var capacity, out var canModify) || !canModify)
            return false;

        var empty = count <= 0;
        var magazine = IsMagazineGun(gun);

        if (capacity > 0 && count >= capacity)
            return false;

        if (!force)
        {
            if (mode == ShipAmmoFeedMode.WhenEmpty && !empty)
                return false;

            // A magazine that still has rounds stays in the gun. Only an empty slot gets a new one.
            if (magazine && !empty)
                return false;
        }

        if (!TryFindAmmoFor(loader, gun, profile?.PreferredAmmo, loadedProto, empty, magazine, count, out var ammo))
            return false;

        if (MetaData(ammo).EntityPrototype?.ID is not { } proto)
            return false;

        return TryLoadAmmoToTurret(loader, gun, proto, user);
    }

    private bool TryFindAmmoFor(
        Entity<AmmoLoaderComponent> loader,
        EntityUid gun,
        EntProtoId? preferred,
        EntProtoId? loadedProto,
        bool empty,
        bool magazine,
        int gunCount,
        out EntityUid ammo)
    {
        ammo = default;
        var bestCount = 0;

        foreach (var contained in loader.Comp.Container.ContainedEntities)
        {
            if (AmmoLoaderCapacity.IsEmptyAmmoContainer(EntityManager, contained))
                continue;

            var proto = MetaData(contained).EntityPrototype?.ID;
            if (proto == null)
                continue;

            if (preferred != null && proto != preferred.Value.Id)
                continue;

            // A gun with rounds in it keeps its type: no mixing, no swapping the whole load out.
            if (!empty && loadedProto != null && proto != loadedProto.Value.Id)
                continue;

            if (!IsAmmoCompatible(loader, gun, contained))
                continue;

            var units = AmmoLoaderCapacity.GetStoredAmmoUnitCount(EntityManager, contained);

            // A forced swap of a part-used magazine only makes sense for a fuller one.
            if (magazine && !empty && units <= gunCount)
                continue;

            if (units <= bestCount)
                continue;

            bestCount = units;
            ammo = contained;
        }

        return bestCount > 0;
    }

    /// <summary>
    /// Feeds every assigned gun. Automatic passes follow each gun's mode, a forced one (<paramref name="force"/>)
    /// fills every gun that is not full. Returns how many guns took ammo.
    /// </summary>
    public int TryReplenish(Entity<AmmoLoaderComponent> loader, EntityUid? user = null, bool force = false)
    {
        var fed = 0;
        foreach (var gun in GetLinkedArtillery(loader))
        {
            if (TryFeedGun(loader, gun, user, force))
                fed++;
        }

        if (user != null)
        {
            var message = fed > 0
                ? Loc.GetString("ammo-loader-replenished", ("count", fed))
                : Loc.GetString("ammo-loader-replenish-none");
            _popup.PopupEntity(message, loader, user.Value);
        }

        return fed;
    }

    /// <summary>Forced refill of one gun, with feedback for the user.</summary>
    public bool TryFeedGunNow(Entity<AmmoLoaderComponent> loader, EntityUid gun, EntityUid? user)
    {
        if (!Transform(loader).Anchored)
        {
            if (user != null)
                _popup.PopupEntity(Loc.GetString("ammo-loader-not-anchored"), loader, user.Value);

            return false;
        }

        if (!IsTurretLinked(loader, gun))
            return false;

        var fed = TryFeedGun(loader, gun, user, force: true);
        if (user != null)
        {
            var key = fed ? "ammo-loader-feed-ok" : "ammo-loader-feed-none";
            _popup.PopupEntity(Loc.GetString(key, ("gun", MetaData(gun).EntityName)), loader, user.Value);
        }

        return fed;
    }
}
