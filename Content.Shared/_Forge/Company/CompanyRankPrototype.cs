using Content.Shared.Roles;
using Content.Shared._Mono.Company;
using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Company;

/// <summary>
/// A rank of a large company: a role its leader hands out, and the jobs that role opens.
/// A company with at least one rank has its jobs granted by rank instead of by playtime.
/// </summary>
[Prototype("companyRank")]
public sealed partial class CompanyRankPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public ProtoId<CompanyPrototype> Company { get; private set; }

    /// <summary>Locale id of the role name. The entry rank has no role, so it needs none.</summary>
    [DataField]
    public string Name { get; private set; } = string.Empty;

    /// <summary>Seniority. A member only promotes people below them, to ranks below their own.</summary>
    [DataField]
    public int Order { get; private set; }

    [DataField(required: true)]
    public List<ProtoId<JobPrototype>> Jobs { get; private set; } = new();

    /// <summary>
    /// The job a member on duty is moved to, with its ID and access, the moment they get the rank.
    /// For the entry rank: the job of a member who lost their rank.
    /// </summary>
    [DataField(required: true)]
    public ProtoId<JobPrototype> Job { get; private set; }

    /// <summary>The job after losing the rank, for companies with no entry rank.</summary>
    [DataField]
    public ProtoId<JobPrototype>? DemotedJob { get; private set; }

    /// <summary>
    /// The jobs of this rank are trial places: open to every member and to anyone outside the other large
    /// companies. Taking one does not join the company, that takes an invitation.
    /// </summary>
    [DataField]
    public bool Entry { get; private set; }

    /// <summary>How many members may hold the rank at once. 0 means no limit.</summary>
    [DataField]
    public int MaxHolders { get; private set; }

    [DataField]
    public CompanyAccessTier Tier { get; private set; } = CompanyAccessTier.Low;

    [DataField]
    public List<CompanyPermission> Permissions { get; private set; } = new();
}
