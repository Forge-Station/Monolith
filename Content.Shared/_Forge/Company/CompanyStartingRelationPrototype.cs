using Content.Shared._Mono.Company;
using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Company;

/// <summary>
/// A relation two companies start with on a fresh database. Applied once per prototype id:
/// once players change or break it, the server does not bring it back.
/// </summary>
[Prototype("companyStartingRelation")]
public sealed partial class CompanyStartingRelationPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public ProtoId<CompanyPrototype> First;

    [DataField(required: true)]
    public ProtoId<CompanyPrototype> Second;

    [DataField]
    public CompanyRelationKind Kind = CompanyRelationKind.Alliance;
}
