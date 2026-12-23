using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Genetics.Mutations;

/// <summary>
/// Pulls a bone spear out of the body and grows bone armour over it. Both cost slash damage.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class GeneticBoneWeaponComponent : Component
{
    [DataField]
    public float GrowSlash = 15f;

    [DataField]
    public float ArmorSlash = 20f;

    [DataField]
    public EntProtoId Action = "ActionGeneticBoneWeapon";

    [DataField]
    public EntProtoId ArmorAction = "ActionGeneticBoneArmor";

    [DataField]
    public EntProtoId WeaponPrototype = "GeneBoneSpear";

    /// <summary>
    /// Armour pieces by the inventory slot they cover. A slot with clothing in it stays bare.
    /// </summary>
    [DataField]
    public Dictionary<string, EntProtoId> ArmorPrototypes = new()
    {
        ["outerClothing"] = "ClothingOuterGeneBoneArmor",
        ["head"] = "ClothingHeadGeneBoneHelmet",
    };

    [ViewVariables]
    public EntityUid? ActionEntity;

    [ViewVariables]
    public EntityUid? ArmorActionEntity;

    /// <summary>
    /// The last spear. Only one exists at a time: growing another crumbles it wherever it lies.
    /// </summary>
    [ViewVariables]
    public EntityUid? SpawnedWeapon;

    [ViewVariables]
    public List<EntityUid> SpawnedArmor = new();
}
