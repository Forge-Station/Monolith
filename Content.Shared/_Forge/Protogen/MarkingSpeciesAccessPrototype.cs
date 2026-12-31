using Content.Shared.Humanoid.Markings;
using Content.Shared.Humanoid.Prototypes;
using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Protogen;

/// <summary>
/// Lets one species wear markings that were written for other species. A marking that lists any of
/// <see cref="From"/> in its <c>speciesRestriction</c> is also opened to <see cref="Species"/> when its category is in
/// <see cref="Categories"/> or its id is in <see cref="Markings"/>. Applied by <see cref="MarkingManager"/> after the
/// marking prototypes are cached, so the marking files themselves stay untouched.
/// </summary>
[Prototype]
public sealed partial class MarkingSpeciesAccessPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>The species that gains access.</summary>
    [DataField(required: true)]
    public ProtoId<SpeciesPrototype> Species;

    /// <summary>Species whose markings are shared.</summary>
    [DataField(required: true)]
    public List<ProtoId<SpeciesPrototype>> From = new();

    /// <summary>Every marking of these categories is shared.</summary>
    [DataField]
    public HashSet<MarkingCategories> Categories = new();

    /// <summary>These markings are shared whatever their category.</summary>
    [DataField]
    public HashSet<ProtoId<MarkingPrototype>> Markings = new();
}
