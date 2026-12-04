using Content.Shared.Humanoid.Prototypes;
using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Protogen;

/// <summary>
/// Protogen is one species in the character creator; its former subspecies are the body frames the player picks
/// inside it. A frame is still a full species underneath (own doll, sprites, mob and damage), it just is not listed
/// as one.
/// </summary>
public static class ProtogenFrames
{
    public const string Root = "Protogen";

    /// <summary>True for a subspecies of Protogen, which the species list hides in favour of the frame picker.</summary>
    public static bool IsFrame(SpeciesPrototype species) => species.SubspeciesOf?.Id == Root;

    /// <summary>The species a frame belongs to under, or the species itself when it is not a frame.</summary>
    public static string FamilyOf(IPrototypeManager prototypes, string speciesId)
    {
        return prototypes.TryIndex<SpeciesPrototype>(speciesId, out var species) && IsFrame(species)
            ? Root
            : speciesId;
    }

    /// <summary>True when the species is Protogen or one of its frames.</summary>
    public static bool InFamily(IPrototypeManager prototypes, string speciesId) => FamilyOf(prototypes, speciesId) == Root;
}
