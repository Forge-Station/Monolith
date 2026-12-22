using Content.Shared.Materials;
using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.ShipWorkshop;

/// <summary>
/// One brush of the ship workshop editor: a floor tile or an anchored entity, and what it costs to build.
/// </summary>
[Prototype("forgeShipPart")]
public sealed partial class ShipPartPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>Heading the editor lists the part under.</summary>
    [DataField(required: true)]
    public ShipPartCategory Category;

    /// <summary>A cell holds at most one part of every layer.</summary>
    [DataField]
    public ShipPartLayer Layer = ShipPartLayer.Structure;

    /// <summary>Tile laid by a <see cref="ShipPartLayer.Floor"/> part.</summary>
    [DataField]
    public string? Tile;

    /// <summary>Entity of any other layer. It needs ShipRepairable, or the repair tool cannot build it.</summary>
    [DataField]
    public EntProtoId? Entity;

    [DataField]
    public Color Color = Color.Gray;

    /// <summary>Short mark drawn over the cell in the editor.</summary>
    [DataField]
    public string Glyph = string.Empty;

    [DataField]
    public bool Rotatable;

    /// <summary>Most parts of this kind in one design, 0 for no limit.</summary>
    [DataField]
    public int Max;

    [DataField]
    public int Order;

    [DataField]
    public Dictionary<ProtoId<MaterialPrototype>, int> Materials = new();
}

/// <summary>Palette sections, in the order the editor shows them.</summary>
public enum ShipPartCategory : byte
{
    Plating,
    Lattice,
    FloorSteel,
    FloorDark,
    FloorWhite,
    FloorShuttle,
    FloorTech,
    FloorDecor,
    Walls,
    Windows,
    Grilles,
    Doors,
    Engines,
    Bridge,
    Power,
    Cables,
    Pipes,
    Furniture,
}
