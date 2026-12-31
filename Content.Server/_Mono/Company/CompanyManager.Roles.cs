using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Content.Server.Database;
using Content.Shared._Forge.Company;
using Content.Shared._Mono.Company;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Server._Mono.Company;

public sealed partial class CompanyManager
{
    public CompanyPermission GetPermissions(ICommonSession session, ProtoId<CompanyPrototype> company)
    {
        // Strict character-slot isolation: never inherit another character's rights on this account.
        if (!TryGetCharacterContext(session.UserId, out var slot, out _))
            return CompanyPermission.None;

        if (IsOwnerCharacter(session.UserId, slot, company))
            return CompanyPermission.All;

        var bySlot = GetCompanyMember(company, session.UserId, slot);
        if (bySlot == null)
            return CompanyPermission.None;

        var role = ResolveRole(company, bySlot.Value.RoleId);
        return role == null
            ? CompanyPermission.MemberDefault
            : (CompanyPermission)role.Permissions;
    }

    public bool HasPermission(ICommonSession session, ProtoId<CompanyPrototype> company, CompanyPermission permission)
    {
        return (GetPermissions(session, company) & permission) == permission;
    }

    public CompanyAccessTier GetAccessTier(NetUserId userId, ProtoId<CompanyPrototype> company)
    {
        if (!TryGetCharacterContext(userId, out var slot, out _))
            return CompanyAccessTier.None;

        var bySlot = GetCompanyMember(company, userId, slot);
        if (bySlot == null)
            return CompanyAccessTier.None;

        if (bySlot.Value.Owner)
            return CompanyAccessTier.High;

        var role = ResolveRole(company, bySlot.Value.RoleId);
        return role == null
            ? CompanyAccessTier.Low
            : (CompanyAccessTier)role.AccessTier;
    }

    /// <summary>
    /// Whether the player's currently selected character is the company owner.
    /// Prefer this over account-wide <see cref="IsOwner"/> for gameplay authz.
    /// </summary>
    public bool IsOwnerSession(ICommonSession session, ProtoId<CompanyPrototype> company)
    {
        if (!TryGetCharacterContext(session.UserId, out var slot, out _))
            return false;

        return IsOwnerCharacter(session.UserId, slot, company);
    }

    public CompanyAccessTier GetMaxGrantableAccessTier(ICommonSession session, ProtoId<CompanyPrototype> company)
    {
        if (IsOwnerSession(session, company))
            return CompanyAccessTier.High;

        var tier = GetAccessTier(session.UserId, company);
        return tier < CompanyAccessTier.Low ? CompanyAccessTier.Low : tier;
    }

    public CompanyAccessTier ClampGrantableAccessTier(ICommonSession session, ProtoId<CompanyPrototype> company, CompanyAccessTier requested)
    {
        var max = GetMaxGrantableAccessTier(session, company);
        if (requested < CompanyAccessTier.Low)
            requested = CompanyAccessTier.Low;
        return requested > max ? max : requested;
    }

    public bool CanAssignRole(ICommonSession session, ProtoId<CompanyPrototype> company, Guid roleId)
    {
        if (IsOwnerSession(session, company))
            return true;

        if (!_roles.TryGetValue(company, out var roles))
            return false;

        var role = roles.FirstOrDefault(r => r.Id == roleId);
        if (role == null)
            return false;

        var actorPerms = GetPermissions(session, company);
        var actorTier = GetAccessTier(session.UserId, company);
        var rolePerms = (CompanyPermission)role.Permissions;
        var roleTier = (CompanyAccessTier)role.AccessTier;

        if ((rolePerms & ~actorPerms) != CompanyPermission.None)
            return false;
        if (roleTier > actorTier)
            return false;

        return true;
    }

    public Guid? PresetRoleId(ProtoId<CompanyPrototype> company, string presetName)
    {
        if (!_roles.TryGetValue(company.Id, out var roles))
            return null;

        return roles.FirstOrDefault(role => role.Name == presetName)?.Id;
    }

    public void ApplyPresetRole(ProtoId<CompanyPrototype> company, CompanyMemberRecord member, string presetName)
    {
        var roleId = PresetRoleId(company, presetName);
        if (roleId == null || member.RoleId == roleId)
            return;

        if (!_companies.TryGetValue(company, out var members))
            return;

        members.RemoveWhere(item => item.PlayerUserId == member.PlayerUserId && item.CharacterSlot == member.CharacterSlot);
        member.RoleId = roleId;
        members.Add(member);
        _ = _db.SetCompanyMemberRole(company, member.PlayerUserId, member.CharacterSlot, roleId);
    }

    public CompanyRole? ResolveRole(ProtoId<CompanyPrototype> company, Guid? roleId)
    {
        if (!_roles.TryGetValue(company.Id, out var roles))
            return null;

        if (roleId != null)
        {
            var match = roles.FirstOrDefault(r => r.Id == roleId);
            if (match != null)
                return match;
        }

        return roles.FirstOrDefault(r => r.IsDefault) ?? roles.FirstOrDefault();
    }

    public List<CompanyRoleData> GetRoleDatas(ProtoId<CompanyPrototype> company)
    {
        if (!_roles.TryGetValue(company.Id, out var roles))
            return new();

        return roles.Select(r => new CompanyRoleData
        {
            RoleId = r.Id,
            Name = r.Name,
            Permissions = (CompanyPermission)r.Permissions,
            AccessTier = (CompanyAccessTier)r.AccessTier,
            IsDefault = r.IsDefault,
        }).ToList();
    }

    public async Task<CompanyRoleData?> CreateRole(ProtoId<CompanyPrototype> company, string name, CompanyPermission permissions, CompanyAccessTier tier)
    {
        name = name.Trim();
        if (name.Length is < 1 or > CompanyOrgLimits.MaxRoleNameLength)
            return null;

        if (!_roles.TryGetValue(company, out var roles))
        {
            roles = new List<CompanyRole>();
            _roles[company] = roles;
        }

        if (roles.Count >= CompanyOrgLimits.MaxRolesPerCompany)
            return null;

        if (roles.Any(r => string.Equals(r.Name, name, StringComparison.OrdinalIgnoreCase)))
            return null;

        if (tier < CompanyAccessTier.Low)
            tier = CompanyAccessTier.Low;
        if (tier > CompanyAccessTier.High)
            tier = CompanyAccessTier.High;

        var role = new CompanyRole
        {
            Id = Guid.NewGuid(),
            CompanyId = company,
            Name = name,
            Permissions = (long)permissions,
            AccessTier = (int)tier,
            IsDefault = false,
        };

        await _db.UpsertCompanyRole(role);
        roles.Add(role);

        await AddLog(company, CompanyLogType.RoleCreated, $"Role '{name}' created", null);
        return new CompanyRoleData
        {
            RoleId = role.Id,
            Name = role.Name,
            Permissions = permissions,
            AccessTier = tier,
            IsDefault = false,
        };
    }

    public async Task<bool> UpdateRole(ProtoId<CompanyPrototype> company, Guid roleId, string name, CompanyPermission permissions, CompanyAccessTier tier)
    {
        name = name.Trim();
        if (name.Length is < 1 or > CompanyOrgLimits.MaxRoleNameLength)
            return false;

        if (!_roles.TryGetValue(company, out var roles))
            return false;

        var role = roles.FirstOrDefault(r => r.Id == roleId);
        if (role == null)
            return false;

        if (roles.Any(r => r.Id != roleId && string.Equals(r.Name, name, StringComparison.OrdinalIgnoreCase)))
            return false;

        if (tier < CompanyAccessTier.Low)
            tier = CompanyAccessTier.Low;
        if (tier > CompanyAccessTier.High)
            tier = CompanyAccessTier.High;

        role.Name = name;
        role.Permissions = (long)permissions;
        role.AccessTier = (int)tier;
        await _db.UpsertCompanyRole(role);
        await AddLog(company, CompanyLogType.RoleUpdated, $"Role '{name}' updated", null);
        return true;
    }

    public async Task<bool> DeleteRole(ProtoId<CompanyPrototype> company, Guid roleId)
    {
        if (!_roles.TryGetValue(company, out var roles))
            return false;

        var role = roles.FirstOrDefault(r => r.Id == roleId);
        if (role == null || role.IsDefault || CompanyRolePresets.IsPreset(role.Name) ||
            CompanyRanks.TryGetRank(_proto, roleId, out _)) // Forge-Change: rank roles stay
            return false;

        await _db.DeleteCompanyRole(roleId);
        roles.Remove(role);

        if (_companies.TryGetValue(company, out var members))
        {
            var updated = new HashSet<CompanyMemberRecord>();
            foreach (var m in members)
            {
                if (m.RoleId == roleId)
                {
                    var copy = m;
                    copy.RoleId = null;
                    updated.Add(copy);
                }
                else
                {
                    updated.Add(m);
                }
            }

            _companies[company] = updated;
        }

        await AddLog(company, CompanyLogType.RoleDeleted, $"Role '{role.Name}' deleted", null);
        return true;
    }

    public async Task<bool> AssignRole(ProtoId<CompanyPrototype> company, NetUserId player, Guid roleId, NetUserId? actor = null, int? characterSlot = null)
    {
        if (!_roles.TryGetValue(company, out var roles) || roles.All(r => r.Id != roleId))
            return false;

        var cached = characterSlot != null
            ? GetCompanyMember(company, player, characterSlot.Value)
            : GetCompanyMember(company, player);
        if (cached is not { } member)
            return false;

        await _db.SetCompanyMemberRole(company, player.UserId, member.CharacterSlot, roleId);
        _companies[company].RemoveWhere(w =>
            w.PlayerUserId == player && w.CharacterSlot == member.CharacterSlot);
        var previousRole = member.RoleId; // Forge-Change: company ranks
        member.RoleId = roleId;
        _companies[company].Add(member);
        // Forge-Change-Start: company ranks
        SendJobAccess(player);
        _entitySystems.GetEntitySystem<Content.Server._Forge.Company.CompanyRankSystem>()
            .ApplyRankInRound(player, company, member.CharacterSlot, previousRole, roleId);
        // Forge-Change-End

        var roleName = roles.First(r => r.Id == roleId).Name;
        var label = string.IsNullOrWhiteSpace(member.CharacterName)
            ? member.LastSeenUserName
            : member.CharacterName;
        await AddLog(company, CompanyLogType.RoleAssigned, $"{label} assigned role '{roleName}'", actor);
        return true;
    }
}
