using Content.Shared._Mono.Company;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Company;

[Serializable, NetSerializable]
public sealed class CompanyRoleData
{
    public Guid RoleId;
    public string Name = string.Empty;
    public CompanyPermission Permissions;
    public CompanyAccessTier AccessTier;
    public bool IsDefault;
}

[Serializable, NetSerializable]
public sealed class CompanyMemberData
{
    public Guid PlayerUserId;
    public int CharacterSlot;
    public string PlayerName = string.Empty;
    public bool Owner;
    public Guid? RoleId;
    public string RoleName = string.Empty;
    public CompanyAccessTier AccessTier;
    public bool Online;
    public string? CharacterName;
}

[Serializable, NetSerializable]
public sealed class CompanyRelationData
{
    public ProtoId<CompanyPrototype> OtherCompany;
    public string OtherCompanyName = string.Empty;
    public CompanyRelationKind Kind;
    public string? IconId;
    public bool WeOfferFreePeace;
    public bool TheyOfferFreePeace;
    public int OurRansomPercent;
    public int TheirRansomPercent;
    public int TheirRansomAmount;
    public bool WeOfferAlliance;
    public bool TheyOfferAlliance;
    /// <summary>Seconds until peace talks open after a war declaration. 0 when talks are open.</summary>
    public int PeaceLockSeconds;
}

[Serializable, NetSerializable]
public sealed class CompanyPickerEntry
{
    public string Id = string.Empty;
    public string Name = string.Empty;
    public string Description = string.Empty;
    public string Note = string.Empty;
    public Color Color = Color.White;
    public string? IconId;
    /// <summary>Whitelisted members of the company. Sizes its node on the diplomacy map.</summary>
    public int MemberCount;
    /// <summary>Jobs this company finished and failed as a taker.</summary>
    public int JobsDone;
    public int JobsFailed;
}

/// <summary>
/// One war or alliance anywhere in the sector, for the diplomacy map. Neutral pairs are not sent.
/// </summary>
[Serializable, NetSerializable]
public sealed class CompanyWorldRelationData
{
    public string CompanyA = string.Empty;
    public string CompanyB = string.Empty;
    public CompanyRelationKind Kind;
}

[Serializable, NetSerializable]
public sealed class CompanyInvitationData
{
    public Guid InviteId;
    public ProtoId<CompanyPrototype> Company;
    public string CompanyName = string.Empty;
    public Guid FromUserId;
    public string FromUserName = string.Empty;
    public Guid TargetUserId;
    public string TargetUserName = string.Empty;
    public TimeSpan CreatedAt;
    public bool Incoming;
}

[Serializable, NetSerializable]
public sealed class CompanyLogData
{
    public long Id;
    public CompanyLogType LogType;
    public string Message = string.Empty;
    /// <summary>UTC time the entry was written.</summary>
    public DateTime Timestamp;
    public string? ActorName;
}
