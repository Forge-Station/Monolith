using Content.Shared.Actions;
using Content.Shared.Body.Part;
using Content.Shared.Damage.Prototypes;
using Content.Shared.DoAfter;
using Content.Shared.Inventory;
using Content.Shared.Stacks;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Forge.ArmorPlates;

/// <summary>A zone of the body a suit holds a plate for.</summary>
[Serializable, NetSerializable]
public enum ForgePlateZone : byte
{
    Chest,
    Arms,
    Legs,
    Head,
}

/// <summary>The cut of a plate: which zones it fits. A chest plate does not fit a helmet.</summary>
[Serializable, NetSerializable]
public enum ForgePlateSize : byte
{
    Chest,
    Limb,
    Head,
}

/// <summary>Weight class of a plate: sets its base durability and its speed penalty.</summary>
[Serializable, NetSerializable]
public enum ForgePlateKind : byte
{
    Light,
    Normal,
    Heavy,
}

/// <summary>Suit class, by how much the suit slows its wearer. Sets its zones and what plates it takes.</summary>
[Serializable, NetSerializable]
public enum ForgeSuitClass : byte
{
    Light,
    Medium,
    Heavy,
}

/// <summary>
/// An armour plate. Inserted into a <see cref="ForgePlateCarrierComponent"/> slot it takes the hits on its zone on its
/// durability and stops most of each. A plate at zero durability is destroyed.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class ForgeArmorPlateComponent : Component
{
    [DataField(required: true), AutoNetworkedField]
    public ForgePlateSize Size = ForgePlateSize.Chest;

    [DataField(required: true), AutoNetworkedField]
    public ForgePlateKind Kind = ForgePlateKind.Normal;

    /// <summary>Quality tier, 1 to 3. Shown on examine; durability already carries it.</summary>
    [DataField, AutoNetworkedField]
    public int Tier = 1;

    [DataField(required: true), AutoNetworkedField]
    public float MaxDurability = 150f;

    /// <summary>Current durability. Negative means a full plate: filled on startup and sent to the client.</summary>
    [DataField, AutoNetworkedField]
    public float Durability = -1f;

    /// <summary>
    /// The material's profile: how much more a damage type wears the plate. A ceramic plate takes lasers at 1.5,
    /// an ablative one bullets at 1.5. Types not listed wear it at 1.
    /// </summary>
    [DataField, AutoNetworkedField]
    public Dictionary<ProtoId<DamageTypePrototype>, float> TypeMultipliers = new();

    /// <summary>How much more a melee blow wears the plate than a shot of the same damage.</summary>
    [DataField, AutoNetworkedField]
    public float MeleeMultiplier = 1f;

    /// <summary>
    /// Share of a hit the intact plate stops, or null for its kind's default: light 70%, normal 80%, heavy 90%.
    /// </summary>
    [DataField, AutoNetworkedField]
    public float? Hold;

    /// <summary>Stamina damage dealt to the wearer per point of damage the plate holds.</summary>
    [DataField, AutoNetworkedField]
    public float StaminaMultiplier = 0.3f;

    /// <summary>Walk and sprint speed multiplier while worn in a slot.</summary>
    [DataField, AutoNetworkedField]
    public float SpeedModifier = 1f;

    /// <summary>The sheet that repairs this plate.</summary>
    [DataField, AutoNetworkedField]
    public ProtoId<StackPrototype>? RepairMaterial;

    /// <summary>Durability one sheet of <see cref="RepairMaterial"/> restores.</summary>
    [DataField, AutoNetworkedField]
    public float RepairPerSheet = 30f;

    /// <summary>Durability the sheets fitted on the plate restore once a welder fuses them in.</summary>
    [DataField, AutoNetworkedField]
    public float Patched;

    /// <summary>Radiation the plate soaked up from uranium rounds; it irradiates the wearer while worn.</summary>
    [DataField, AutoNetworkedField]
    public float Contamination;

    /// <summary>Laser hits that heated the plate in a row; each one makes the next burn harder.</summary>
    [DataField, AutoNetworkedField]
    public int BurnStacks;

    /// <summary>When the plate has cooled down and <see cref="BurnStacks"/> resets.</summary>
    [DataField, AutoNetworkedField]
    public TimeSpan BurnResetAt;
}

/// <summary>
/// Clothing that holds armour plates in zone slots: every combat suit, vest and helmet. The suit's class follows its
/// speed penalty unless set, and decides its zones and the plate kinds it takes.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class ForgePlateCarrierComponent : Component
{
    /// <summary>The class, or null to take it from the item's walk speed modifier.</summary>
    [DataField, AutoNetworkedField]
    public ForgeSuitClass? Class;

    /// <summary>
    /// How much of the suit's armour a body part gets: 0.8 on Arm turns a 50% reduction into 40%. Parts not listed get all
    /// of it. The head only counts while the suit's helmet is on.
    /// </summary>
    [DataField]
    public Dictionary<BodyPartType, float> PartProtection = new();

    /// <summary>The zones with a plate slot, or null for the class default: chest for light, all limbs for the rest.</summary>
    [DataField, AutoNetworkedField]
    public List<ForgePlateZone>? Zones;

    /// <summary>The worn slots where the carrier protects; in a hand or a bag it does nothing.</summary>
    [DataField]
    public SlotFlags Slots = SlotFlags.OUTERCLOTHING | SlotFlags.HEAD;

    /// <summary>Seconds to put in or pull out one plate. Taking damage interrupts it.</summary>
    [DataField]
    public float SwapDelay = 5f;

    /// <summary>The action the wearer gets to open the plate window.</summary>
    [DataField]
    public EntProtoId Action = "ActionForgeOpenPlates";

    [DataField, AutoNetworkedField]
    public EntityUid? ActionEntity;
}

/// <summary>Opens the plate window of the carrier that granted the action. Client only.</summary>
public sealed partial class ForgeOpenPlatesActionEvent : InstantActionEvent;

/// <summary>
/// A round that drives part of its damage through an intact plate into the body, like an armour-piercing core.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class ForgePlateBypassComponent : Component
{
    /// <summary>Share of the hit that goes straight to the body while the plate holds.</summary>
    [DataField, AutoNetworkedField]
    public float Fraction = 0.25f;
}

/// <summary>A round that leaves radiation in the plate it strikes.</summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class ForgePlateContaminatingComponent : Component
{
    /// <summary>Contamination added to the struck plate per hit.</summary>
    [DataField, AutoNetworkedField]
    public float Amount = 1f;
}

/// <summary>
/// A round that tears through the body: part of its damage lands on the parts next to the one it hit, where each share
/// meets that zone's plate, or the flesh if the zone is open.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class ForgeSplitHitComponent : Component
{
    /// <summary>
    /// Share of the hit spread evenly over the neighbouring parts. A quarter: at a half, plates on every zone ate
    /// RIP whole and limb shares never count towards traumatic shock (bench: 85 hits on a heavy plated suit).
    /// </summary>
    [DataField, AutoNetworkedField]
    public float Share = 0.25f;
}

/// <summary>A round whose blow a plate passes on to the wearer's stamina harder than usual, like a rubber bullet.</summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class ForgePlateStaminaComponent : Component
{
    /// <summary>Multiplier on the stamina damage a plate passes on when it stops this round.</summary>
    [DataField, AutoNetworkedField]
    public float Multiplier = 2f;
}

/// <summary>A suit whose electronics an EMP knocked out: shields, servos and specialisations are off until then.</summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState, AutoGenerateComponentPause]
public sealed partial class ForgeSuitEmpDisabledComponent : Component
{
    [DataField, AutoNetworkedField, AutoPausedField]
    public TimeSpan Until;
}

/// <summary>
/// The plate window's buttons: put the plate in the active hand into a zone, or take the zone's plate out. The server
/// checks the carrier is the sender's own (worn, carried, or a hardsuit helmet stowed in their suit) or in reach.
/// </summary>
[Serializable, NetSerializable]
public sealed class ForgePlateSlotRequestEvent : EntityEventArgs
{
    public NetEntity Carrier;
    public ForgePlateZone Zone;
    public bool Insert;

    public ForgePlateSlotRequestEvent(NetEntity carrier, ForgePlateZone zone, bool insert)
    {
        Carrier = carrier;
        Zone = zone;
        Insert = insert;
    }
}

[Serializable, NetSerializable]
public sealed partial class ForgePlateInsertDoAfterEvent : DoAfterEvent
{
    public ForgePlateZone Zone;

    public ForgePlateInsertDoAfterEvent(ForgePlateZone zone)
    {
        Zone = zone;
    }

    public override DoAfterEvent Clone() => this;
}

[Serializable, NetSerializable]
public sealed partial class ForgePlateRemoveDoAfterEvent : DoAfterEvent
{
    public ForgePlateZone Zone;

    public ForgePlateRemoveDoAfterEvent(ForgePlateZone zone)
    {
        Zone = zone;
    }

    public override DoAfterEvent Clone() => this;
}

[Serializable, NetSerializable]
public sealed partial class ForgePlateRepairDoAfterEvent : SimpleDoAfterEvent;

[Serializable, NetSerializable]
public sealed partial class ForgePlateWeldDoAfterEvent : SimpleDoAfterEvent;

[Serializable, NetSerializable]
public sealed partial class ForgePlateDeconDoAfterEvent : SimpleDoAfterEvent;

/// <summary>
/// A plate kit: unpacks into plates that fit the suit and helmet its owner wears, of the suit's weight class. A
/// loadout kit unpacks itself when its owner spawns; otherwise use it in hand.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class ForgePlateKitComponent : Component
{
    /// <summary>Plate material, as in the plate prototype ids (Steel, Ceramic, Ablative, Polymer).</summary>
    [DataField]
    public string Material = "Steel";

    [DataField]
    public int Tier = 1;

    /// <summary>Unpacking by hand takes this long for every plate the kit will fit; a spawn loadout is instant.</summary>
    [DataField]
    public float SecondsPerPlate = 2.5f;
}

/// <summary>Fitting a kit's plates into the user's suit and helmet, one do-after for the lot.</summary>
[Serializable, NetSerializable]
public sealed partial class ForgePlateKitDoAfterEvent : SimpleDoAfterEvent;
