using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Content.Shared._Forge.CCVars;
using Content.Shared._Onyx.Wounds;
using Content.Shared._WF.ArmorSpecialization;
using Content.Shared._WF.SoftShield;
using Content.Shared._WF.Wolfmed.Armor;
using Content.Shared.Armor;
using Content.Shared.Body.Part;
using Content.Shared.Chemistry.Components;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Clothing;
using Content.Shared.Clothing.Components;
using Content.Shared.Damage;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.DoAfter;
using Content.Shared.Examine;
using Content.Shared.FixedPoint;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Interaction.Events;
using Content.Shared.Inventory;
using Content.Shared.Inventory.Events;
using Content.Shared.Movement.Systems;
using Content.Shared.Popups;
using Content.Shared.Projectiles;
using Content.Shared.Stacks;
using Content.Shared.Tools;
using Content.Shared.Tools.Systems;
using Content.Shared.Verbs;
using Content.Shared.Weapons.Melee;
using Robust.Shared.Configuration;
using Robust.Shared.Containers;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Shared._Forge.ArmorPlates;

/// <summary>
/// Plate armour. A hit on a zone first loses the suit's percentage, then wears the zone's plate for the rest, scaled
/// by the round's armour penetration and the plate's material; the wearer takes stamina damage for what the plate
/// held, and only what the plate could not hold reaches the body. Without a plate the hit reaches the body whole:
/// the suit's percentage only ever lengthens the plate's life.
/// </summary>
public sealed partial class ForgeArmorPlateSystem : EntitySystem
{
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private SharedContainerSystem _container = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private MovementSpeedModifierSystem _movementSpeed = default!;
    [Dependency] private INetManager _net = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedStackSystem _stack = default!;
    [Dependency] private StaminaSystem _stamina = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedToolSystem _tool = default!;
    [Dependency] private SharedSolutionContainerSystem _solutions = default!;

    public const string ContainerPrefix = "forge_plate_";

    /// <summary>The damage types a plate stands in for the suit against: what bullets, lasers and blades deal.</summary>
    public static readonly ProtoId<DamageTypePrototype>[] PlateDamageTypes = ["Blunt", "Slash", "Piercing", "Heat"];

    /// <summary>The armour-penetration multiplier against a plate is clamped to this range.</summary>
    public const float MinAmmoMultiplier = 0.25f;
    public const float MaxAmmoMultiplier = 2f;

    /// <summary>A laser hit on a plate hot from the last one costs this much more per hit before it, up to the cap.</summary>
    public const float BurnPerHit = 0.15f;
    public const float BurnMax = 2f;

    /// <summary>A plate that takes no laser hit for this long cools down.</summary>
    public static readonly TimeSpan BurnWindow = TimeSpan.FromSeconds(5);

    /// <summary>Share of a laser's Heat that burns through a plate at full heat, straight into the flesh.</summary>
    public const float BurnThrough = 0.25f;

    private static readonly ProtoId<DamageTypePrototype> HeatType = "Heat";

    private bool _enabled;
    private float _structuralCap;

    public override void Initialize()
    {
        base.Initialize();

        Subs.CVar(_config, ForgeCCVars.ArmorPlateModel, v => _enabled = v, true);
        Subs.CVar(_config, ForgeCCVars.ArmorPlateStructuralCap, v => _structuralCap = v, true);

        SubscribeLocalEvent<ForgePlateCarrierComponent, ComponentInit>(OnCarrierInit);
        SubscribeLocalEvent<ArmorComponent, MapInitEvent>(OnArmorMapInit);
        SubscribeLocalEvent<ForgePlateCarrierComponent, ArmorExamineEvent>(OnArmorExamine);
        SubscribeLocalEvent<ForgePlateCarrierComponent, InventoryRelayedEvent<PartDamageModifyEvent>>(OnPartDamageModify,
            after: [typeof(WFSoftShieldSystem), typeof(WFArmorSpecializationSystem)],
            before: [typeof(WolfmedPartArmorSystem)]);
        SubscribeLocalEvent<ForgePlateCarrierComponent, InventoryRelayedEvent<RefreshMovementSpeedModifiersEvent>>(OnRefreshSpeed);
        SubscribeLocalEvent<ForgePlateCarrierComponent, GotEquippedEvent>(OnCarrierEquipped);
        SubscribeLocalEvent<ForgePlateCarrierComponent, GotUnequippedEvent>(OnCarrierUnequipped);
        SubscribeLocalEvent<ForgePlateCarrierComponent, EntInsertedIntoContainerMessage>(OnCarrierContentsChanged);
        SubscribeLocalEvent<ForgePlateCarrierComponent, EntRemovedFromContainerMessage>(OnCarrierContentsChanged);
        SubscribeLocalEvent<ForgePlateCarrierComponent, InteractUsingEvent>(OnCarrierInteractUsing);
        SubscribeLocalEvent<ForgePlateCarrierComponent, GetVerbsEvent<Verb>>(OnCarrierVerbs);
        SubscribeLocalEvent<ForgePlateCarrierComponent, ExaminedEvent>(OnCarrierExamined);
        SubscribeLocalEvent<ForgePlateCarrierComponent, ForgePlateInsertDoAfterEvent>(OnInsertDoAfter);
        SubscribeLocalEvent<ForgePlateCarrierComponent, ForgePlateRemoveDoAfterEvent>(OnRemoveDoAfter);

        SubscribeLocalEvent<ForgeArmorPlateComponent, ComponentInit>(OnPlateInit);
        SubscribeLocalEvent<ForgeArmorPlateComponent, UseInHandEvent>(OnPlateUseInHand);
        SubscribeLocalEvent<ForgeArmorPlateComponent, InteractUsingEvent>(OnPlateInteractUsing);
        SubscribeLocalEvent<ForgeArmorPlateComponent, ForgePlateRepairDoAfterEvent>(OnRepairDoAfter);
        SubscribeLocalEvent<ForgeArmorPlateComponent, ForgePlateWeldDoAfterEvent>(OnWeldDoAfter);
        SubscribeLocalEvent<ForgeArmorPlateComponent, ForgePlateDeconDoAfterEvent>(OnDeconDoAfter);
        SubscribeLocalEvent<ForgeArmorPlateComponent, ExaminedEvent>(OnPlateExamined);
    }

    #region Rules

    /// <summary>The suit's class: as set, or by how much it slows its wearer.</summary>
    public ForgeSuitClass GetClass(Entity<ForgePlateCarrierComponent> carrier)
    {
        if (carrier.Comp.Class is { } set)
            return set;

        return ClassForSpeed(SuitSpeed(carrier));
    }

    /// <summary>The worse of the suit's walk and sprint modifiers: some suits walk freely but can barely run.</summary>
    private float SuitSpeed(EntityUid suit) =>
        TryComp(suit, out ClothingSpeedModifierComponent? speed)
            ? MathF.Min(speed.WalkModifier, speed.SprintModifier)
            : 1f;

    /// <summary>Light without a slowdown, medium down to -20%, heavy past that.</summary>
    public static ForgeSuitClass ClassForSpeed(float speedModifier) => speedModifier switch
    {
        >= 0.995f => ForgeSuitClass.Light,
        >= 0.795f => ForgeSuitClass.Medium,
        _ => ForgeSuitClass.Heavy,
    };

    /// <summary>
    /// The class's share of a hit, growing with the slowdown so a slower suit always protects more: light 25%, medium
    /// 35% at -8% speed to 45% at -20%, heavy 50% at -20% to 65% at -35%.
    /// </summary>
    public static float ClassPercent(ForgeSuitClass suitClass, float speedModifier) => suitClass switch
    {
        ForgeSuitClass.Light => 0.25f,
        ForgeSuitClass.Medium => MathHelper.Lerp(0.35f, 0.45f, Math.Clamp((0.92f - speedModifier) / 0.12f, 0f, 1f)),
        _ => MathHelper.Lerp(0.50f, 0.65f, Math.Clamp((0.80f - speedModifier) / 0.15f, 0f, 1f)),
    };

    /// <summary>The share of a hit the suit takes off before the plate.</summary>
    public float GetPercent(Entity<ForgePlateCarrierComponent> carrier) =>
        Math.Clamp(carrier.Comp.Percent ?? ClassPercent(GetClass(carrier), SuitSpeed(carrier)), 0f, 0.95f);

    public IReadOnlyList<ForgePlateZone> GetZones(Entity<ForgePlateCarrierComponent> carrier)
    {
        if (carrier.Comp.Zones is { } zones)
            return zones;

        return GetClass(carrier) == ForgeSuitClass.Light
            ? [ForgePlateZone.Chest]
            : [ForgePlateZone.Chest, ForgePlateZone.Arms, ForgePlateZone.Legs];
    }

    public static ForgePlateSize SizeFor(ForgePlateZone zone) => zone switch
    {
        ForgePlateZone.Chest => ForgePlateSize.Chest,
        ForgePlateZone.Head => ForgePlateSize.Head,
        _ => ForgePlateSize.Limb,
    };

    /// <summary>The zone that protects a body part, or null for a part no plate covers.</summary>
    public static ForgePlateZone? ZoneFor(BodyPartType part) => part switch
    {
        BodyPartType.Torso => ForgePlateZone.Chest,
        BodyPartType.Head => ForgePlateZone.Head,
        BodyPartType.Arm or BodyPartType.Hand => ForgePlateZone.Arms,
        BodyPartType.Leg or BodyPartType.Foot => ForgePlateZone.Legs,
        _ => null,
    };

    /// <summary>Light suits take light plates, medium ones light and normal, heavy ones any. Helmets take any.</summary>
    public static bool KindAllowed(ForgeSuitClass suitClass, ForgePlateZone zone, ForgePlateKind kind)
    {
        if (zone == ForgePlateZone.Head)
            return true;

        return suitClass switch
        {
            ForgeSuitClass.Light => kind == ForgePlateKind.Light,
            ForgeSuitClass.Medium => kind != ForgePlateKind.Heavy,
            _ => true,
        };
    }

    /// <summary>
    /// The carriers that go together with this one: the suit and helmet of the same wearer, and a hardsuit's own
    /// helmet even while it is stowed in the suit. The given carrier comes first.
    /// </summary>
    public List<Entity<ForgePlateCarrierComponent>> GetLinkedCarriers(Entity<ForgePlateCarrierComponent> carrier)
    {
        var result = new List<Entity<ForgePlateCarrierComponent>> { carrier };

        void Add(EntityUid? uid)
        {
            if (uid is { } id && TryComp(id, out ForgePlateCarrierComponent? comp) && result.All(c => c.Owner != id))
                result.Add((id, comp));
        }

        void AddToggleables(EntityUid suit)
        {
            if (!TryComp(suit, out ToggleableClothingComponent? toggleable))
                return;

            foreach (var piece in toggleable.ClothingUids.Keys)
                Add(piece);
        }

        // A stowed or deployed hardsuit helmet knows its suit through the attached-clothing component.
        if (TryComp(carrier, out AttachedClothingComponent? attached))
            Add(attached.AttachedUid);

        if (_inventory.TryGetContainingEntity(carrier.Owner, out var wearer))
        {
            foreach (var slot in new[] { "outerClothing", "head" })
            {
                if (_inventory.TryGetSlotEntity(wearer.Value, slot, out var worn))
                    Add(worn);
            }
        }

        foreach (var linked in result.ToList())
            AddToggleables(linked);

        return result;
    }

    public static string ContainerId(ForgePlateZone zone) => ContainerPrefix + zone.ToString().ToLowerInvariant();

    /// <summary>Why the plate cannot go into the zone, as a locale id, or null when it can.</summary>
    public string? InsertBlocker(Entity<ForgePlateCarrierComponent> carrier, Entity<ForgeArmorPlateComponent> plate, ForgePlateZone zone)
    {
        if (!GetZones(carrier).Contains(zone))
            return "forge-plate-popup-no-zone";

        if (plate.Comp.Size != SizeFor(zone))
            return "forge-plate-popup-wrong-size";

        if (!KindAllowed(GetClass(carrier), zone, plate.Comp.Kind))
            return "forge-plate-popup-too-heavy";

        return null;
    }

    public bool TryGetPlate(Entity<ForgePlateCarrierComponent> carrier, ForgePlateZone zone, out Entity<ForgeArmorPlateComponent> plate)
    {
        plate = default;
        if (!_container.TryGetContainer(carrier, ContainerId(zone), out var container) ||
            container.ContainedEntities.Count == 0)
            return false;

        var uid = container.ContainedEntities[0];
        if (!TryComp(uid, out ForgeArmorPlateComponent? comp))
            return false;

        plate = (uid, comp);
        return true;
    }

    public IEnumerable<(ForgePlateZone Zone, Entity<ForgeArmorPlateComponent> Plate)> GetPlates(Entity<ForgePlateCarrierComponent> carrier)
    {
        foreach (var zone in GetZones(carrier))
        {
            if (TryGetPlate(carrier, zone, out var plate))
                yield return (zone, plate);
        }
    }

    /// <summary>
    /// Whether this part hit goes through plates: a hit someone dealt, not a blast, while the plate model is on. Suit
    /// armour then leaves the plate damage types to the plates.
    /// </summary>
    public bool IsPlateHit(PartDamageModifyEvent ev) => _enabled && ev.Origin != null && !ev.IsExplosion;

    /// <summary>
    /// For suit armour: takes the plate damage types of a plate hit out of the event and returns them, so the suit's
    /// coefficients never touch them. Null when the hit is not a plate hit.
    /// </summary>
    public DamageSpecifier? TakePlateTypes(PartDamageModifyEvent ev)
    {
        if (!IsPlateHit(ev))
            return null;

        var held = new DamageSpecifier();
        foreach (var type in PlateDamageTypes)
        {
            if (ev.Damage.DamageDict.Remove(type, out var amount))
                held.DamageDict[type] = amount;
        }

        return held;
    }

    /// <summary>The multiplier a round's armour penetration gives against a plate.</summary>
    public static float AmmoMultiplier(float armorPenetration) =>
        Math.Clamp(1f + armorPenetration, MinAmmoMultiplier, MaxAmmoMultiplier);

    #endregion

    #region Damage

    private void OnPartDamageModify(Entity<ForgePlateCarrierComponent> ent, ref InventoryRelayedEvent<PartDamageModifyEvent> args)
    {
        var ev = args.Args;
        if (!IsPlateHit(ev) || !IsWorn(ent, ev.Body) || ZoneFor(ev.PartType) is not { } zone)
            return;

        if (!GetZones(ent).Contains(zone))
            return;

        // An empty slot: the suit's own percentage still comes off the hit, there is just no plate behind it.
        if (!TryGetPlate(ent, zone, out var plate))
        {
            ev.Damage = SuitOnly(ent, ev.Damage);
            return;
        }

        var laser = IsLaser(ev.Damage, ev.Tool);
        var result = Resolve(ent, plate, ev.Damage, ev.ArmorPenetration, ev.Tool, ev.Origin);
        if (result.PlateDamage <= 0f)
            return;

        ev.Damage = result.Body;

        // Client damage prediction stops here: durability, stamina and breaking are the server's.
        if (_net.IsClient)
            return;

        plate.Comp.Durability = MathF.Max(0f, plate.Comp.Durability - result.PlateDamage);
        if (ev.Tool is { } tool && TryComp(tool, out ForgePlateContaminatingComponent? dirty))
            plate.Comp.Contamination += dirty.Amount;

        if (laser)
        {
            var now = _timing.CurTime;
            plate.Comp.BurnStacks = now < plate.Comp.BurnResetAt ? plate.Comp.BurnStacks + 1 : 1;
            plate.Comp.BurnResetAt = now + BurnWindow;
        }
        Dirty(plate);

        if (result.Held > 0f)
        {
            var stamina = result.Held * plate.Comp.StaminaMultiplier;
            if (ev.Tool is { } blunt && TryComp(blunt, out ForgePlateStaminaComponent? rubber))
                stamina *= rubber.Multiplier;

            _stamina.TakeStaminaDamage(ev.Body, stamina, source: ev.Origin, with: ev.Tool, visual: false);
        }

        if (plate.Comp.Durability <= 0f)
            Break(ent, plate, ev.Body);
    }

    /// <summary>
    /// A laser hit: Heat with no kinetic part, from a ranged weapon. An energy sword or a burning round is not one.
    /// </summary>
    public bool IsLaser(DamageSpecifier damage, EntityUid? tool)
    {
        if (IsMelee(tool) || damage.DamageDict.GetValueOrDefault(HeatType) <= FixedPoint2.Zero)
            return false;

        foreach (var type in PlateDamageTypes)
        {
            if (type != HeatType && damage.DamageDict.GetValueOrDefault(type) > FixedPoint2.Zero)
                return false;
        }

        return true;
    }

    /// <summary>How hard the next laser hit burns this plate: 1 when cool, +15% per recent hit, at most x2.</summary>
    public float BurnFactor(ForgeArmorPlateComponent plate)
    {
        if (plate.BurnStacks <= 0 || _timing.CurTime >= plate.BurnResetAt)
            return 1f;

        return MathF.Min(BurnMax, 1f + BurnPerHit * plate.BurnStacks);
    }

    /// <summary>What one hit does to a plate and to the body behind it.</summary>
    /// <param name="Body">The hit's damage as it reaches the body.</param>
    /// <param name="PlateDamage">Durability the plate loses.</param>
    /// <param name="Held">Damage the plate stopped, in post-suit points; the wearer's stamina pays for it.</param>
    public readonly record struct PlateHit(DamageSpecifier Body, float PlateDamage, float Held);

    /// <summary>
    /// The plate formula: D_plate = (D + min(S, cap)) x (1 - k_suit) x m_ammo x m_material. What the plate cannot hold
    /// reaches the body at the suit-reduced amount; a bypassing round sends its share to the body regardless.
    /// </summary>
    public PlateHit Resolve(
        Entity<ForgePlateCarrierComponent> carrier,
        Entity<ForgeArmorPlateComponent> plate,
        DamageSpecifier incoming,
        float armorPenetration,
        EntityUid? tool,
        EntityUid? origin)
    {
        var body = new DamageSpecifier(incoming);
        var suit = GetPercent(carrier);
        var ammo = AmmoMultiplier(armorPenetration);
        if (IsMelee(tool))
            ammo *= plate.Comp.MeleeMultiplier;

        // A laser heats the plate: every hit within the window burns harder, and at full heat some Heat goes through.
        var burn = IsLaser(incoming, tool) ? BurnFactor(plate.Comp) : 1f;
        var heatThrough = burn >= BurnMax ? BurnThrough : 0f;

        var bypass = 0f;
        var structural = 0f;
        if (tool != null)
        {
            if (TryComp(tool, out ForgePlateBypassComponent? piercing))
                bypass = Math.Clamp(piercing.Fraction, 0f, 1f);

            if (TryComp(tool, out ProjectileComponent? projectile) &&
                projectile.Damage.DamageDict.TryGetValue("Structural", out var structuralRaw))
                structural = MathF.Min(structuralRaw.Float(), _structuralCap);
        }

        // Per type: the share that bypasses the plate, and the suit-reduced rest the plate is asked to hold.
        // Plain arrays: the client sandbox's IL verifier rejects stackalloc.
        var through = new float[PlateDamageTypes.Length];
        var reduced = new float[PlateDamageTypes.Length];
        var cost = 0f;
        var any = false;
        for (var i = 0; i < PlateDamageTypes.Length; i++)
        {
            if (!incoming.DamageDict.TryGetValue(PlateDamageTypes[i], out var raw) || raw <= FixedPoint2.Zero)
                continue;

            any = true;
            var amount = raw.Float();
            var isHeat = PlateDamageTypes[i] == HeatType;
            var share = isHeat ? 1f - (1f - bypass) * (1f - heatThrough) : bypass;
            through[i] = amount * share;
            reduced[i] = (amount - through[i]) * (1f - suit);
            cost += reduced[i] * ammo * plate.Comp.TypeMultipliers.GetValueOrDefault(PlateDamageTypes[i], 1f) *
                    (isHeat ? burn : 1f);
        }

        if (!any)
            return new PlateHit(body, 0f, 0f);

        cost += structural * (1f - suit) * ammo;
        if (cost <= 0f)
            return new PlateHit(body, 0f, 0f);

        var durability = MathF.Max(0f, plate.Comp.Durability);
        var heldShare = cost <= durability ? 1f : durability / cost;
        var held = 0f;
        for (var i = 0; i < PlateDamageTypes.Length; i++)
        {
            var type = PlateDamageTypes[i];
            if (!body.DamageDict.ContainsKey(type))
                continue;

            held += reduced[i] * heldShare;
            var reaches = through[i] + reduced[i] * (1f - heldShare);
            if (reaches > 0.005f)
                body.DamageDict[type] = FixedPoint2.New(reaches);
            else
                body.DamageDict.Remove(type);
        }

        return new PlateHit(body, MathF.Min(cost, durability), held);
    }

    /// <summary>A hit on a zone with an empty slot: the plate damage types lose the suit's percentage.</summary>
    public DamageSpecifier SuitOnly(Entity<ForgePlateCarrierComponent> carrier, DamageSpecifier incoming)
    {
        var body = new DamageSpecifier(incoming);
        var keep = 1f - GetPercent(carrier);
        foreach (var type in PlateDamageTypes)
        {
            if (body.DamageDict.TryGetValue(type, out var amount) && amount > FixedPoint2.Zero)
                body.DamageDict[type] = amount * keep;
        }

        return body;
    }

    private bool IsMelee(EntityUid? tool) =>
        tool is { } uid && !HasComp<ProjectileComponent>(uid) && HasComp<MeleeWeaponComponent>(uid);

    private void Break(Entity<ForgePlateCarrierComponent> carrier, Entity<ForgeArmorPlateComponent> plate, EntityUid wearer)
    {
        _popup.PopupEntity(Loc.GetString("forge-plate-popup-broke", ("plate", plate.Owner)), wearer, wearer, PopupType.MediumCaution);
        QueueDel(plate);
    }

    /// <summary>Whether the carrier is worn by this body in a slot where it protects.</summary>
    private bool IsWorn(Entity<ForgePlateCarrierComponent> carrier, EntityUid body)
    {
        if (!_inventory.TryGetContainingSlot(carrier.Owner, out var slot) ||
            !_inventory.TryGetContainingEntity(carrier.Owner, out var wearer) || wearer != body)
            return false;

        return (slot.SlotFlags & carrier.Comp.Slots) != 0;
    }

    #endregion

    #region Slots

    private void OnCarrierInit(Entity<ForgePlateCarrierComponent> ent, ref ComponentInit args)
    {
        foreach (var zone in GetZones(ent))
            _container.EnsureContainer<ContainerSlot>(ent, ContainerId(zone));
    }

    /// <summary>Below this coefficient against bullets or lasers a suit counts as combat armour.</summary>
    public const float CombatCoefficient = 0.95f;

    /// <summary>
    /// A helmet that cuts a plate damage type takes a head plate. Light suits' helmets cut bullets by exactly 5%, so
    /// that much counts here; hats that only cut one other type that little don't.
    /// </summary>
    public static bool HelmetTakesPlate(IReadOnlyDictionary<string, float> coefficients) =>
        coefficients.GetValueOrDefault("Piercing", 1f) <= CombatCoefficient ||
        PlateDamageTypes.Any(type => coefficients.GetValueOrDefault(type, 1f) < CombatCoefficient);

    /// <summary>
    /// Every combat suit takes plates: outer armour that cuts Piercing or Heat gets a carrier even when its prototype
    /// never asked for one, so no suit is left that only had percentages. Helmets that cut any plate type get a head
    /// slot the same way.
    /// </summary>
    /// <summary>
    /// With the plate model on, a carrier's coefficients for the plate damage types never touch an attack (the plates
    /// take those), so the armour list leaves them out.
    /// </summary>
    public bool HidesArmorType(EntityUid uid, string damageType) =>
        _enabled && HasComp<ForgePlateCarrierComponent>(uid) && PlateDamageTypes.Any(t => t.Id == damageType);

    // Says where the hidden coefficients went: plates against attacks, the suit only against blasts and surroundings.
    private void OnArmorExamine(Entity<ForgePlateCarrierComponent> ent, ref ArmorExamineEvent args)
    {
        if (!_enabled || !TryComp(ent, out ArmorComponent? armor))
            return;

        var parts = new List<string>();
        foreach (var type in PlateDamageTypes)
        {
            if (!armor.Modifiers.Coefficients.TryGetValue(type, out var coefficient) || coefficient >= 1f)
                continue;

            parts.Add(Loc.GetString("forge-plate-armor-examine-part",
                ("type", Loc.GetString("armor-damage-type-" + type.Id.ToLowerInvariant())),
                ("value", MathF.Round((1f - coefficient) * 100, 1))));
        }

        args.Msg.PushNewline();
        args.Msg.AddMarkupOrThrow(parts.Count == 0
            ? Loc.GetString("forge-plate-armor-examine-plates")
            : Loc.GetString("forge-plate-armor-examine", ("list", string.Join(", ", parts))));
    }

    private void OnArmorMapInit(Entity<ArmorComponent> ent, ref MapInitEvent args)
    {
        if (HasComp<ForgePlateCarrierComponent>(ent) ||
            !TryComp(ent, out ClothingComponent? clothing))
            return;

        if (ent.Comp.Modifiers is not { } modifiers)
            return;

        var coefficients = modifiers.Coefficients;

        // A helmet that stops anything a plate would take gets a head slot, whatever base it was built on: hardsuit
        // helmets of other layers copy the base instead of inheriting it.
        if ((clothing.Slots & SlotFlags.OUTERCLOTHING) == 0)
        {
            if ((clothing.Slots & SlotFlags.HEAD) == 0 ||
                !HelmetTakesPlate(coefficients))
                return;

            // Zones set before the add, so its init makes only the head container.
            AddComp(ent, new ForgePlateCarrierComponent { Zones = new List<ForgePlateZone> { ForgePlateZone.Head } }); // no [..]: sandbox
            return;
        }

        if (coefficients.GetValueOrDefault("Piercing", 1f) >= CombatCoefficient &&
            coefficients.GetValueOrDefault("Heat", 1f) >= CombatCoefficient)
            return;

        AddComp<ForgePlateCarrierComponent>(ent);
    }

    private void OnPlateInit(Entity<ForgeArmorPlateComponent> ent, ref ComponentInit args)
    {
        if (ent.Comp.Durability < 0f)
            ent.Comp.Durability = ent.Comp.MaxDurability;
    }

    private void OnCarrierContentsChanged<T>(Entity<ForgePlateCarrierComponent> ent, ref T args) where T : ContainerModifiedMessage
    {
        var id = args.Container.ID;
        if (!id.StartsWith(ContainerPrefix))
            return;

        RefreshWearerSpeed(ent);
    }

    private void OnCarrierEquipped(Entity<ForgePlateCarrierComponent> ent, ref GotEquippedEvent args) =>
        _movementSpeed.RefreshMovementSpeedModifiers(args.Equipee);

    private void OnCarrierUnequipped(Entity<ForgePlateCarrierComponent> ent, ref GotUnequippedEvent args) =>
        _movementSpeed.RefreshMovementSpeedModifiers(args.Equipee);

    private void RefreshWearerSpeed(EntityUid carrier)
    {
        if (_inventory.TryGetContainingEntity(carrier, out var wearer))
            _movementSpeed.RefreshMovementSpeedModifiers(wearer.Value);
    }

    private void OnRefreshSpeed(Entity<ForgePlateCarrierComponent> ent, ref InventoryRelayedEvent<RefreshMovementSpeedModifiersEvent> args)
    {
        var modifier = 1f;
        foreach (var (_, plate) in GetPlates(ent))
            modifier *= plate.Comp.SpeedModifier;

        if (!MathHelper.CloseTo(modifier, 1f))
            args.Args.ModifySpeed(modifier, modifier);
    }

    /// <summary>The zone a plate goes to on this carrier: an empty fitting slot first, else the most worn plate.</summary>
    public bool TryPickZone(Entity<ForgePlateCarrierComponent> carrier, Entity<ForgeArmorPlateComponent> plate,
        out ForgePlateZone zone, [NotNullWhen(false)] out string? blocker)
    {
        zone = default;
        // No slot of this plate's size at all reads as "takes only ...", not as a missing slot.
        blocker = GetZones(carrier).Any(z => SizeFor(z) == plate.Comp.Size)
            ? "forge-plate-popup-no-zone"
            : "forge-plate-popup-wrong-size-carrier";
        ForgePlateZone? swap = null;
        var swapDurability = float.MaxValue;
        foreach (var candidate in GetZones(carrier))
        {
            if (InsertBlocker(carrier, plate, candidate) is { } why)
            {
                if (SizeFor(candidate) == plate.Comp.Size)
                    blocker = why;
                continue;
            }

            if (!TryGetPlate(carrier, candidate, out var current))
            {
                zone = candidate;
                blocker = null;
                return true;
            }

            if (current.Comp.Durability < swapDurability)
            {
                swap = candidate;
                swapDurability = current.Comp.Durability;
            }
        }

        if (swap is not { } swapZone)
            return false;

        zone = swapZone;
        blocker = null;
        return true;
    }

    /// <summary>The plate sizes a carrier takes, as words for a popup: "chest, limb".</summary>
    public string AcceptedSizes(Entity<ForgePlateCarrierComponent> carrier) =>
        string.Join(", ", GetZones(carrier).Select(SizeFor).Distinct()
            .Select(size => Loc.GetString("forge-plate-size-" + size.ToString().ToLowerInvariant())));

    private void PopupBlocker(string blocker, EntityUid user, Entity<ForgePlateCarrierComponent> carrier,
        Entity<ForgeArmorPlateComponent> plate)
    {
        _popup.PopupClient(Loc.GetString(blocker, ("plate", plate.Owner), ("carrier", carrier.Owner),
            ("sizes", AcceptedSizes(carrier)),
            ("size", Loc.GetString("forge-plate-size-" + plate.Comp.Size.ToString().ToLowerInvariant()))), carrier, user);
    }

    /// <summary>
    /// Starts putting a plate into a carrier, swapping out the plate already there: into the given zone, or the one
    /// <see cref="TryPickZone"/> picks.
    /// </summary>
    public bool TryStartInsert(EntityUid user, Entity<ForgePlateCarrierComponent> carrier,
        Entity<ForgeArmorPlateComponent> plate, ForgePlateZone? into = null)
    {
        ForgePlateZone zone;
        if (into is { } forced)
        {
            zone = forced;
            if (InsertBlocker(carrier, plate, zone) is { } why)
            {
                PopupBlocker(why, user, carrier, plate);
                return false;
            }
        }
        else if (!TryPickZone(carrier, plate, out zone, out var blocker))
        {
            PopupBlocker(blocker, user, carrier, plate);
            return false;
        }

        var args = new DoAfterArgs(EntityManager, user, carrier.Comp.SwapDelay, new ForgePlateInsertDoAfterEvent(zone),
            carrier, carrier, plate)
        {
            BreakOnDamage = true,
            BreakOnDropItem = true,
            BreakOnHandChange = true,
            NeedHand = true,
        };

        if (!_doAfter.TryStartDoAfter(args))
            return false;

        _popup.PopupClient(Loc.GetString("forge-plate-popup-inserting", ("plate", plate.Owner),
            ("zone", ZoneName(zone))), carrier, user);
        return true;
    }

    private void OnCarrierInteractUsing(Entity<ForgePlateCarrierComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled || !TryComp(args.Used, out ForgeArmorPlateComponent? plate))
            return;

        args.Handled = true;
        TryStartInsert(args.User, ent, (args.Used, plate));
    }

    /// <summary>A plate used in hand goes into whatever the user wears that takes it.</summary>
    private void OnPlateUseInHand(Entity<ForgeArmorPlateComponent> ent, ref UseInHandEvent args)
    {
        if (args.Handled)
            return;

        var slots = _inventory.GetSlotEnumerator(args.User);
        while (slots.NextItem(out var item, out var slot))
        {
            if (!TryComp(item, out ForgePlateCarrierComponent? carrier) || (slot.SlotFlags & carrier.Slots) == 0)
                continue;

            if (!TryPickZone((item, carrier), ent, out _, out _))
                continue;

            args.Handled = TryStartInsert(args.User, (item, carrier), ent);
            return;
        }

        _popup.PopupClient(Loc.GetString("forge-plate-popup-nowhere", ("plate", ent.Owner)), args.User, args.User);
        args.Handled = true;
    }

    private void OnInsertDoAfter(Entity<ForgePlateCarrierComponent> ent, ref ForgePlateInsertDoAfterEvent args)
    {
        if (args.Handled || args.Cancelled || args.Used is not { } used ||
            !TryComp(used, out ForgeArmorPlateComponent? plate) ||
            InsertBlocker(ent, (used, plate), args.Zone) != null)
            return;

        args.Handled = true;
        var container = _container.EnsureContainer<ContainerSlot>(ent, ContainerId(args.Zone));
        if (container.ContainedEntity is { } old)
        {
            _container.Remove(old, container);
            _hands.PickupOrDrop(args.User, old);
        }

        _container.Insert(used, container);
    }

    private void OnCarrierVerbs(Entity<ForgePlateCarrierComponent> ent, ref GetVerbsEvent<Verb> args)
    {
        if (!args.CanAccess || !args.CanInteract || args.Hands == null)
            return;

        var user = args.User;
        foreach (var (zone, plate) in GetPlates(ent).ToList())
        {
            var zoneCopy = zone;
            args.Verbs.Add(new Verb
            {
                Text = Loc.GetString("forge-plate-verb-remove", ("zone", ZoneName(zone))),
                Category = VerbCategory.Eject,
                Icon = new SpriteSpecifier.Texture(new("/Textures/Interface/VerbIcons/eject.svg.192dpi.png")),
                Act = () => TryStartRemove(user, ent, zoneCopy),
                Message = Loc.GetString("forge-plate-verb-remove-message", ("plate", plate.Owner)),
            });
        }
    }

    public bool TryStartRemove(EntityUid user, Entity<ForgePlateCarrierComponent> carrier, ForgePlateZone zone)
    {
        if (!TryGetPlate(carrier, zone, out _))
            return false;

        var args = new DoAfterArgs(EntityManager, user, carrier.Comp.SwapDelay, new ForgePlateRemoveDoAfterEvent(zone),
            carrier, carrier)
        {
            BreakOnDamage = true,
            BreakOnHandChange = true,
            NeedHand = true,
        };

        return _doAfter.TryStartDoAfter(args);
    }

    private void OnRemoveDoAfter(Entity<ForgePlateCarrierComponent> ent, ref ForgePlateRemoveDoAfterEvent args)
    {
        if (args.Handled || args.Cancelled || !TryGetPlate(ent, args.Zone, out var plate))
            return;

        args.Handled = true;
        _container.Remove(plate.Owner, _container.GetContainer(ent, ContainerId(args.Zone)));
        _hands.PickupOrDrop(args.User, plate);
    }

    #endregion

    #region Repair

    /// <summary>Welding quality that fuses fitted sheets into a plate.</summary>
    public static readonly ProtoId<ToolQualityPrototype> WeldingQuality = "Welding";

    /// <summary>Cleaner that washes radiation off a plate, and how much one wash takes.</summary>
    public const string Decontaminant = "SpaceCleaner";
    public static readonly FixedPoint2 DecontaminantPerWash = 5;

    public const float WeldFuel = 5f;
    public const float WeldSeconds = 3f;

    // Repair takes the plate's own material and a welder: sheets are fitted first, then a welder fuses them in.
    private void OnPlateInteractUsing(Entity<ForgeArmorPlateComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled)
            return;

        if (_tool.HasQuality(args.Used, WeldingQuality))
        {
            args.Handled = true;
            if (ent.Comp.Patched <= 0f)
            {
                _popup.PopupClient(Loc.GetString("forge-plate-popup-nothing-to-weld", ("plate", ent.Owner)), ent, args.User);
                return;
            }

            _tool.UseTool(args.Used, args.User, ent, WeldSeconds, [WeldingQuality], new ForgePlateWeldDoAfterEvent(), WeldFuel);
            return;
        }

        if (TryDecontaminant(args.Used, out _, out _))
        {
            if (ent.Comp.Contamination <= 0f)
                return;

            args.Handled = true;
            _doAfter.TryStartDoAfter(new DoAfterArgs(EntityManager, args.User, 3f, new ForgePlateDeconDoAfterEvent(),
                ent, ent, args.Used)
            {
                BreakOnMove = true,
                BreakOnDamage = true,
                NeedHand = true,
            });
            return;
        }

        if (ent.Comp.RepairMaterial is not { } material ||
            !TryComp(args.Used, out StackComponent? stack) || stack.StackTypeId != material)
            return;

        args.Handled = true;
        if (ent.Comp.Durability + ent.Comp.Patched >= ent.Comp.MaxDurability)
        {
            _popup.PopupClient(Loc.GetString("forge-plate-popup-intact", ("plate", ent.Owner)), ent, args.User);
            return;
        }

        _doAfter.TryStartDoAfter(new DoAfterArgs(EntityManager, args.User, 2f, new ForgePlateRepairDoAfterEvent(),
            ent, ent, args.Used)
        {
            BreakOnMove = true,
            BreakOnDamage = true,
            NeedHand = true,
        });
    }

    private void OnRepairDoAfter(Entity<ForgeArmorPlateComponent> ent, ref ForgePlateRepairDoAfterEvent args)
    {
        if (args.Handled || args.Cancelled || args.Used is not { } used || !TryComp(used, out StackComponent? stack))
            return;

        args.Handled = true;
        if (!_stack.Use(used, 1, stack))
            return;

        ent.Comp.Patched = MathF.Min(ent.Comp.MaxDurability - ent.Comp.Durability, ent.Comp.Patched + ent.Comp.RepairPerSheet);
        Dirty(ent);
        _popup.PopupClient(Loc.GetString("forge-plate-popup-patched", ("plate", ent.Owner),
            ("percent", PatchedPercent(ent.Comp))), ent, args.User);

        args.Repeat = ent.Comp.Durability + ent.Comp.Patched < ent.Comp.MaxDurability && _stack.GetCount(used, stack) > 0;
    }

    private void OnWeldDoAfter(Entity<ForgeArmorPlateComponent> ent, ref ForgePlateWeldDoAfterEvent args)
    {
        if (args.Handled || args.Cancelled || ent.Comp.Patched <= 0f)
            return;

        args.Handled = true;
        ent.Comp.Durability = MathF.Min(ent.Comp.MaxDurability, ent.Comp.Durability + ent.Comp.Patched);
        ent.Comp.Patched = 0f;
        Dirty(ent);
        _popup.PopupClient(Loc.GetString("forge-plate-popup-repaired", ("plate", ent.Owner),
            ("percent", DurabilityPercent(ent.Comp))), ent, args.User);
    }

    private void OnDeconDoAfter(Entity<ForgeArmorPlateComponent> ent, ref ForgePlateDeconDoAfterEvent args)
    {
        if (args.Handled || args.Cancelled || args.Used is not { } used || !TryDecontaminant(used, out var soln, out _))
            return;

        args.Handled = true;
        _solutions.RemoveReagent(soln.Value, Decontaminant, DecontaminantPerWash);
        ent.Comp.Contamination = 0f;
        Dirty(ent);
        _popup.PopupClient(Loc.GetString("forge-plate-popup-decontaminated", ("plate", ent.Owner)), ent, args.User);
    }

    /// <summary>A container holding enough cleaner for one wash.</summary>
    private bool TryDecontaminant(EntityUid used, [NotNullWhen(true)] out Entity<SolutionComponent>? soln,
        [NotNullWhen(true)] out Solution? solution)
    {
        if (!_solutions.TryGetDrainableSolution(used, out soln, out solution) &&
            !_solutions.TryGetRefillableSolution(used, out soln, out solution))
            return false;

        return solution.GetTotalPrototypeQuantity(Decontaminant) >= DecontaminantPerWash;
    }

    public static int PatchedPercent(ForgeArmorPlateComponent plate) =>
        plate.MaxDurability <= 0f ? 0 :
            (int) MathF.Round(Math.Clamp((plate.Durability + plate.Patched) / plate.MaxDurability, 0f, 1f) * 100f);

    #endregion

    #region Examine

    public static int DurabilityPercent(ForgeArmorPlateComponent plate) =>
        plate.MaxDurability <= 0f ? 0 : (int) MathF.Round(Math.Clamp(plate.Durability / plate.MaxDurability, 0f, 1f) * 100f);

    private static string DurabilityColor(int percent) => percent switch
    {
        > 66 => "green",
        >= 33 => "yellow",
        _ => "red",
    };

    public string ZoneName(ForgePlateZone zone) =>
        Loc.GetString("forge-plate-zone-" + zone.ToString().ToLowerInvariant());

    private void OnCarrierExamined(Entity<ForgePlateCarrierComponent> ent, ref ExaminedEvent args)
    {
        if (!args.IsInDetailsRange)
            return;

        using (args.PushGroup(nameof(ForgePlateCarrierComponent)))
        {
            args.PushMarkup(Loc.GetString("forge-plate-carrier-examine",
                ("class", Loc.GetString("forge-plate-class-" + GetClass(ent).ToString().ToLowerInvariant())),
                ("percent", (int) MathF.Round(GetPercent(ent) * 100f))));

            foreach (var zone in GetZones(ent))
            {
                if (TryGetPlate(ent, zone, out var plate))
                {
                    var percent = DurabilityPercent(plate.Comp);
                    args.PushMarkup(Loc.GetString("forge-plate-carrier-examine-slot",
                        ("zone", ZoneName(zone)), ("plate", plate.Owner),
                        ("percent", percent), ("color", DurabilityColor(percent))));
                }
                else
                {
                    args.PushMarkup(Loc.GetString("forge-plate-carrier-examine-empty", ("zone", ZoneName(zone))));
                }
            }
        }
    }

    private void OnPlateExamined(Entity<ForgeArmorPlateComponent> ent, ref ExaminedEvent args)
    {
        if (!args.IsInDetailsRange)
            return;

        var plate = ent.Comp;
        var percent = DurabilityPercent(plate);
        using (args.PushGroup(nameof(ForgeArmorPlateComponent)))
        {
            args.PushMarkup(Loc.GetString("forge-plate-examine",
                ("size", Loc.GetString("forge-plate-size-" + plate.Size.ToString().ToLowerInvariant())),
                ("kind", Loc.GetString("forge-plate-kind-" + plate.Kind.ToString().ToLowerInvariant())),
                ("tier", plate.Tier)));
            args.PushMarkup(Loc.GetString("forge-plate-examine-durability",
                ("current", (int) MathF.Ceiling(plate.Durability)), ("max", (int) plate.MaxDurability),
                ("percent", percent), ("color", DurabilityColor(percent))));

            foreach (var (type, multiplier) in plate.TypeMultipliers)
            {
                if (MathHelper.CloseTo(multiplier, 1f))
                    continue;

                args.PushMarkup(Loc.GetString("forge-plate-examine-material",
                    ("type", Loc.GetString("armor-damage-type-" + type.Id.ToLowerInvariant())),
                    ("multiplier", multiplier.ToString("0.##"))));
            }

            if (plate.Patched > 0f)
                args.PushMarkup(Loc.GetString("forge-plate-examine-patched", ("percent", PatchedPercent(plate))));

            if (!MathHelper.CloseTo(plate.MeleeMultiplier, 1f))
                args.PushMarkup(Loc.GetString("forge-plate-examine-melee", ("multiplier", plate.MeleeMultiplier.ToString("0.##"))));

            if (!MathHelper.CloseTo(plate.SpeedModifier, 1f))
                args.PushMarkup(Loc.GetString("forge-plate-examine-speed",
                    ("percent", (int) MathF.Round((1f - plate.SpeedModifier) * 100f))));

            if (plate.Contamination > 0f)
                args.PushMarkup(Loc.GetString("forge-plate-examine-contaminated"));
        }
    }

    #endregion
}
