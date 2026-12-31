using Content.Shared.Armor;
using Content.Shared.Body.Part;
using Content.Shared.Clothing.Components;
using Content.Shared.Clothing.EntitySystems;
using Content.Shared.Damage;
using Content.Shared.Inventory;

namespace Content.Shared._Forge.ArmorPlates;

/// <summary>
/// Which body parts worn outer armour really guards. A suit guards the head only while its own helmet is on; a vest or
/// coat without a helmet guards it only when its coverage names the head.
/// </summary>
public sealed class ForgeSuitCoverageSystem : EntitySystem
{
    [Dependency] private ToggleableClothingSystem _toggleable = default!;

    /// <summary>Whether the item comes with a helmet it can put on and take off.</summary>
    public bool HasHelmet(EntityUid item) => IsOuter(item) && _toggleable.TryGetHeadPiece(item, out _);

    /// <summary>Whether the item can guard this part at all right now. Its armour coverage is a separate question.</summary>
    public bool Protects(EntityUid item, BodyPartType part)
    {
        if (part != BodyPartType.Head || !IsOuter(item))
            return true;

        if (_toggleable.TryGetHeadPiece(item, out var worn))
            return worn;

        if (!TryComp(item, out ArmorComponent? armor))
            return true;

        if (armor.Coverage?.Contains(BodyPartType.Head) == true)
            return true;

        foreach (var profile in armor.PartModifiers)
        {
            if (profile.Parts.Contains(BodyPartType.Head))
                return true;
        }

        return false;
    }

    /// <summary>The armour a part gets: the suit's own, scaled by the carrier's <c>partProtection</c>.</summary>
    public DamageModifierSet Scale(EntityUid item, BodyPartType part, DamageModifierSet modifiers)
    {
        if (!TryComp(item, out ForgePlateCarrierComponent? carrier) ||
            !carrier.PartProtection.TryGetValue(part, out var scale))
            return modifiers;

        var result = new DamageModifierSet { IgnoreArmorPierceFlags = modifiers.IgnoreArmorPierceFlags };
        foreach (var (type, coefficient) in modifiers.Coefficients)
            result.Coefficients[type] = MathF.Max(0f, 1f - (1f - coefficient) * scale);
        foreach (var (type, flat) in modifiers.FlatReduction)
            result.FlatReduction[type] = flat * scale;

        return result;
    }

    private bool IsOuter(EntityUid item) =>
        TryComp(item, out ClothingComponent? clothing) && (clothing.Slots & SlotFlags.OUTERCLOTHING) != 0;
}
