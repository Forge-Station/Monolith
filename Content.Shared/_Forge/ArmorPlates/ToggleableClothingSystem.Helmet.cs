using Content.Shared.Clothing.Components;

namespace Content.Shared.Clothing.EntitySystems;

/// <summary>Forge: asks about a suit's helmet and puts it on without the wearer's hand.</summary>
public sealed partial class ToggleableClothingSystem
{
    private const string HeadSlot = "head";

    // The helmet of a hardsuit also brings blockers for the slots on it; they go on together.
    private static bool IsHelmetSlot(string slot) => slot is HeadSlot or "helmetcover" or "helmetattachment";

    /// <summary>
    /// Whether the item has a helmet of its own, and whether it is on. For a modsuit part the control unit holds it.
    /// </summary>
    public bool TryGetHeadPiece(EntityUid item, out bool worn)
    {
        worn = false;
        if (GetHelmetHolder(item) is not { } holder)
            return false;

        foreach (var (piece, slot) in holder.Comp.ClothingUids)
        {
            if (slot != HeadSlot)
                continue;

            worn = holder.Comp.Container?.Contains(piece) == false;
            return true;
        }

        return false;
    }

    /// <summary>Puts the item's stowed helmet on its wearer. False when there is none, it is on already or it can't go on.</summary>
    public bool TryRaiseHelmet(EntityUid wearer, EntityUid item)
    {
        if (!TryGetHeadPiece(item, out var worn) || worn || GetHelmetHolder(item) is not { } holder ||
            !CanToggleClothing(wearer, holder))
            return false;

        // A copy: equipping raises events that may touch the dictionary.
        var pieces = new List<KeyValuePair<EntityUid, string>>(holder.Comp.ClothingUids);
        foreach (var (piece, slot) in pieces)
        {
            if (IsHelmetSlot(slot) && holder.Comp.Container?.Contains(piece) == true)
                EquipClothing(wearer, holder, piece, slot);
        }

        return TryGetHeadPiece(item, out worn) && worn;
    }

    private Entity<ToggleableClothingComponent>? GetHelmetHolder(EntityUid item)
    {
        if (TryComp(item, out ToggleableClothingComponent? own))
            return (item, own);

        if (TryComp(item, out AttachedClothingComponent? attached) &&
            TryComp(attached.AttachedUid, out ToggleableClothingComponent? control))
            return (attached.AttachedUid, control);

        return null;
    }
}
