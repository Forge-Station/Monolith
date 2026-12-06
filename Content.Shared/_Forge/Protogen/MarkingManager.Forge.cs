using System.Linq;
using Robust.Shared.Prototypes;

namespace Content.Shared.Humanoid.Markings;

// Forge: species access to markings written for other species, see MarkingSpeciesAccessPrototype.
public sealed partial class MarkingManager
{
    /// <summary>
    /// Adds the accessing species to the <c>speciesRestriction</c> of every marking a
    /// <see cref="Content.Shared._Forge.Protogen.MarkingSpeciesAccessPrototype"/> opens up. Runs after the cache is
    /// built; the restriction lists are the prototypes' own, so a reload (which makes new prototypes) starts clean.
    /// </summary>
    private void ApplyForgeSpeciesAccess()
    {
        foreach (var access in _prototypeManager.EnumeratePrototypes<Content.Shared._Forge.Protogen.MarkingSpeciesAccessPrototype>())
        {
            var species = access.Species.Id;
            var from = access.From.Select(id => id.Id).ToHashSet();

            foreach (var marking in _index)
            {
                var restrictions = marking.SpeciesRestrictions;
                if (restrictions == null || restrictions.Contains(species))
                    continue;

                if (!restrictions.Any(from.Contains))
                    continue;

                if (!access.Categories.Contains(marking.MarkingCategory) && !access.Markings.Contains(marking.ID))
                    continue;

                restrictions.Add(species);
            }
        }
    }
}
