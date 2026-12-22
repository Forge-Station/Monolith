using Content.Shared._Forge.ArmorPlates;
using Content.Shared.DoAfter;
using Content.Shared.GameTicking;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction.Events;
using Content.Shared.Inventory;
using Content.Shared.Popups;
using Robust.Shared.Containers;
using Robust.Shared.Prototypes;

namespace Content.Server._Forge.ArmorPlates;

/// <summary>
/// Unpacks plate kits: a plate for every empty slot of the worn suit and helmet (a hardsuit's stowed helmet too), of the
/// weight the suit takes, so one loadout kit fits whichever suit the player picked. By hand it takes a do-after that
/// grows with the number of plates; a spawn loadout is fitted at once.
/// </summary>
public sealed class ForgePlateKitSystem : EntitySystem
{
    [Dependency] private ForgeArmorPlateSystem _plates = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private SharedContainerSystem _container = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private IPrototypeManager _proto = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<PlayerSpawnCompleteEvent>(OnSpawnComplete);
        SubscribeLocalEvent<ForgePlateKitComponent, UseInHandEvent>(OnUseInHand);
        SubscribeLocalEvent<ForgePlateKitComponent, ForgePlateKitDoAfterEvent>(OnDoAfter);
    }

    private void OnSpawnComplete(PlayerSpawnCompleteEvent ev)
    {
        var kits = new List<Entity<ForgePlateKitComponent>>();
        var query = EntityQueryEnumerator<ForgePlateKitComponent>();
        while (query.MoveNext(out var uid, out var kit))
        {
            if (IsCarriedBy(uid, ev.Mob))
                kits.Add((uid, kit));
        }

        // One kit fills the slots; a second one, if any, stays packed for later.
        if (kits.Count > 0 && Unpack(kits[0], ev.Mob) > 0)
            QueueDel(kits[0]);
    }

    private void OnUseInHand(Entity<ForgePlateKitComponent> ent, ref UseInHandEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = true;
        var planned = Plan(ent, args.User).Count;
        if (planned == 0)
        {
            // Nothing to fit: the plates come out loose, there is nothing to strap in.
            Finish(ent, args.User, SpillLoose(ent, args.User));
            return;
        }

        var doAfter = new DoAfterArgs(EntityManager, args.User, TimeSpan.FromSeconds(ent.Comp.SecondsPerPlate * planned),
            new ForgePlateKitDoAfterEvent(), ent, args.User, ent)
        {
            BreakOnDamage = true,
            BreakOnDropItem = true,
            BreakOnHandChange = true,
            NeedHand = true,
        };

        if (_doAfter.TryStartDoAfter(doAfter))
            _popup.PopupEntity(Loc.GetString("forge-plate-kit-start", ("count", planned)), args.User, args.User);
    }

    private void OnDoAfter(Entity<ForgePlateKitComponent> ent, ref ForgePlateKitDoAfterEvent args)
    {
        if (args.Handled || args.Cancelled)
            return;

        args.Handled = true;
        var fitted = Unpack(ent, args.User);
        if (fitted == 0)
            fitted = SpillLoose(ent, args.User);

        Finish(ent, args.User, fitted);
    }

    private void Finish(EntityUid kit, EntityUid user, int fitted)
    {
        _popup.PopupEntity(Loc.GetString("forge-plate-kit-unpacked", ("count", fitted)), user, user);
        QueueDel(kit);
    }

    /// <summary>
    /// The empty slots a kit would fill: of the worn suit and every carrier that goes with it (the worn helmet, a
    /// hardsuit's helmet stowed in the suit), or of the worn helmet alone.
    /// </summary>
    public List<(Entity<ForgePlateCarrierComponent> Carrier, ForgePlateZone Zone, string Plate)> Plan(
        Entity<ForgePlateKitComponent> kit, EntityUid wearer)
    {
        var result = new List<(Entity<ForgePlateCarrierComponent>, ForgePlateZone, string)>();
        List<Entity<ForgePlateCarrierComponent>> carriers;
        var kind = ForgePlateKind.Normal;
        if (_inventory.TryGetSlotEntity(wearer, "outerClothing", out var suit) &&
            TryComp(suit, out ForgePlateCarrierComponent? suitCarrier))
        {
            kind = KindFor(_plates.GetClass((suit.Value, suitCarrier)));
            carriers = _plates.GetLinkedCarriers((suit.Value, suitCarrier));
        }
        else if (_inventory.TryGetSlotEntity(wearer, "head", out var head) &&
                 TryComp(head, out ForgePlateCarrierComponent? headCarrier))
        {
            carriers = _plates.GetLinkedCarriers((head.Value, headCarrier));
        }
        else
        {
            return result;
        }

        foreach (var carrier in carriers)
        {
            foreach (var zone in _plates.GetZones(carrier))
            {
                if (_plates.TryGetPlate(carrier, zone, out _))
                    continue;

                var id = PlateId(kit.Comp, ForgeArmorPlateSystem.SizeFor(zone), kind);
                if (_proto.HasIndex<EntityPrototype>(id))
                    result.Add((carrier, zone, id));
            }
        }

        return result;
    }

    /// <summary>Puts a plate into every slot <see cref="Plan"/> finds. Returns how many it fitted.</summary>
    public int Unpack(Entity<ForgePlateKitComponent> kit, EntityUid wearer)
    {
        var fitted = 0;
        foreach (var (carrier, zone, id) in Plan(kit, wearer))
        {
            var container = _container.EnsureContainer<ContainerSlot>(carrier, ForgeArmorPlateSystem.ContainerId(zone));
            if (container.ContainedEntity != null)
                continue;

            var plate = Spawn(id, Transform(wearer).Coordinates);
            if (_plates.InsertBlocker(carrier, (plate, Comp<ForgeArmorPlateComponent>(plate)), zone) != null ||
                !_container.Insert(plate, container))
            {
                Del(plate);
                continue;
            }

            fitted++;
        }

        return fitted;
    }

    /// <summary>No suit to fit: a standard chest plate, two limb plates and a helmet plate, into the hands or at the feet.</summary>
    private int SpillLoose(Entity<ForgePlateKitComponent> kit, EntityUid user)
    {
        var count = 0;
        foreach (var size in new[] { ForgePlateSize.Chest, ForgePlateSize.Limb, ForgePlateSize.Limb, ForgePlateSize.Head })
        {
            var id = PlateId(kit.Comp, size, ForgePlateKind.Normal);
            if (!_proto.HasIndex<EntityPrototype>(id))
                continue;

            _hands.PickupOrDrop(user, Spawn(id, Transform(user).Coordinates));
            count++;
        }

        return count;
    }

    public static ForgePlateKind KindFor(ForgeSuitClass suitClass) => suitClass switch
    {
        ForgeSuitClass.Light => ForgePlateKind.Light,
        ForgeSuitClass.Medium => ForgePlateKind.Normal,
        _ => ForgePlateKind.Heavy,
    };

    public static string PlateId(ForgePlateKitComponent kit, ForgePlateSize size, ForgePlateKind kind) =>
        $"ForgeArmorPlate{kit.Material}{size}{kind}T{kit.Tier}";

    private bool IsCarriedBy(EntityUid item, EntityUid mob)
    {
        var uid = item;
        while (_container.TryGetContainingContainer(uid, out var container))
        {
            uid = container.Owner;
            if (uid == mob)
                return true;
        }

        return false;
    }
}
