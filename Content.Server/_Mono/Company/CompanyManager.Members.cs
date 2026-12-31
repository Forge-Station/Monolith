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
    public bool IsRecruitingOpen(ProtoId<CompanyPrototype> company)
    {
        return _recruitingOpen.GetValueOrDefault(company.Id);
    }

    public HashSet<ProtoId<CompanyPrototype>> GetRecruitingOpenCompanies()
    {
        var open = new HashSet<ProtoId<CompanyPrototype>>();
        foreach (var (id, value) in _recruitingOpen)
        {
            if (value)
                open.Add(id);
        }

        return open;
    }

    public List<(string CompanyA, string CompanyB, CompanyRelationKind Kind)> GetPublicRelations()
    {
        var seen = new HashSet<(string, string)>();
        var result = new List<(string, string, CompanyRelationKind)>();
        foreach (var (companyId, relations) in _relations)
        {
            foreach (var rel in relations)
            {
                var a = rel.CompanyAId;
                var b = rel.CompanyBId;
                if (string.CompareOrdinal(a, b) > 0)
                    (a, b) = (b, a);

                if (!seen.Add((a, b)))
                    continue;

                result.Add((a, b, (CompanyRelationKind)rel.RelationType));
            }
        }

        return result;
    }

    public async Task SetRecruitingOpen(ProtoId<CompanyPrototype> company, bool open, NetUserId? actor = null)
    {
        _recruitingOpen[company.Id] = open;
        await _db.SetCompanyRecruitingOpen(company.Id, open);
        await AddLog(company,
            CompanyLogType.BulletinUpdated,
            open ? "Recruiting opened" : "Recruiting closed",
            actor);
        BroadcastCompanyAccess();
    }

    public async Task<CompanyInvitation?> InvitePlayer(ProtoId<CompanyPrototype> company, NetUserId target, NetUserId from)
    {
        if (IsMember(target, company))
            return null;

        if (GetCompanyMembers(company).Count >= MaxMembers(company))
            return null;

        if (!CheckCooldown(_inviteCooldowns, company, from.UserId, CompanyOrgLimits.InviteCooldownSeconds))
            return null;

        if (await _db.HasPendingCompanyInvitation(company, target.UserId))
            return null;

        if (await _db.CountPendingInvitationsForCompany(company) >= CompanyOrgLimits.MaxPendingInvitesPerCompany)
            return null;

        var invite = new CompanyInvitation
        {
            Id = Guid.NewGuid(),
            CompanyId = company,
            TargetUserId = target.UserId,
            FromUserId = from.UserId,
            CreatedAt = DateTime.UtcNow,
            Status = (int)CompanyInvitationStatus.Pending,
        };

        await _db.AddCompanyInvitation(invite);
        var targetName = target.UserId.ToString();
        if (_player.TryGetSessionById(target, out var session))
            targetName = session.Name;

        await AddLog(company, CompanyLogType.Invited, $"Invited {targetName}", from);
        return invite;
    }

    public async Task<bool> AcceptInvite(Guid inviteId, NetUserId acceptor)
    {
        var invite = await _db.GetCompanyInvitation(inviteId);
        if (invite == null || invite.Status != (int)CompanyInvitationStatus.Pending)
            return false;

        if (invite.TargetUserId != acceptor.UserId)
            return false;

        if (!TryGetCharacterContext(acceptor, out var slot, out var characterName))
            return false;

        if (GetMemberForCharacter(acceptor, slot) != null)
            return false;

        // Add membership first so a failed join does not burn the invite.
        if (!await AddMember(acceptor, invite.CompanyId, slot, characterName))
            return false;

        await _db.DeleteCompanyInvitation(inviteId);

        var defaultRole = ResolveRole(invite.CompanyId, null);
        if (defaultRole != null)
            await AssignRole(invite.CompanyId, acceptor, defaultRole.Id, acceptor, slot);

        await AddLog(invite.CompanyId, CompanyLogType.Joined, $"{characterName} joined company", acceptor);
        return true;
    }

    public async Task<bool> DeclineInvite(Guid inviteId, NetUserId user)
    {
        var invite = await _db.GetCompanyInvitation(inviteId);
        if (invite == null || invite.Status != (int)CompanyInvitationStatus.Pending)
            return false;

        if (invite.TargetUserId != user.UserId && invite.FromUserId != user.UserId)
            return false;

        // Drop resolved invites instead of keeping forever-growing history rows.
        await _db.DeleteCompanyInvitation(inviteId);
        return true;
    }

    public async Task<List<CompanyInvitationData>> GetInvitationDatas(NetUserId user, ProtoId<CompanyPrototype>? company)
    {
        var result = new List<CompanyInvitationData>();
        var incoming = await _db.GetPendingInvitationsForPlayer(user.UserId);
        foreach (var inv in incoming)
        {
            result.Add(ToInvitationData(inv, user, incoming: true));
        }

        if (company != null)
        {
            var outgoing = await _db.GetPendingInvitationsForCompany(company.Value);
            foreach (var inv in outgoing)
            {
                if (result.Any(r => r.InviteId == inv.Id))
                    continue;
                result.Add(ToInvitationData(inv, user, incoming: inv.TargetUserId == user.UserId));
            }
        }

        return result;
    }

    private CompanyInvitationData ToInvitationData(CompanyInvitation inv, NetUserId viewer, bool incoming)
    {
        var companyName = _proto.TryIndex<CompanyPrototype>(inv.CompanyId, out var c) ? c.Name : inv.CompanyId;
        return new CompanyInvitationData
        {
            InviteId = inv.Id,
            Company = inv.CompanyId,
            CompanyName = companyName,
            FromUserId = inv.FromUserId,
            FromUserName = inv.FromPlayer?.LastSeenUserName ?? inv.FromUserId.ToString(),
            TargetUserId = inv.TargetUserId,
            TargetUserName = inv.TargetPlayer?.LastSeenUserName ?? inv.TargetUserId.ToString(),
            CreatedAt = TimeSpan.Zero,
            Incoming = incoming,
        };
    }

    public async Task<bool> KickMember(ProtoId<CompanyPrototype> company, NetUserId target, NetUserId actor, int? characterSlot = null)
    {
        var targetMember = characterSlot != null
            ? GetCompanyMember(company, target, characterSlot.Value)
            : GetCompanyMember(company, target);
        if (targetMember is not { } member)
            return false;

        if (member.Owner)
            return false;

        var name = string.IsNullOrWhiteSpace(member.CharacterName)
            ? member.LastSeenUserName
            : member.CharacterName;
        await RemoveMember(target, company, member.CharacterSlot);
        await AddLog(company, CompanyLogType.Kicked, $"Kicked {name}", actor);
        return true;
    }

    /// <summary>A member leaves on their own. The leader cannot leave.</summary>
    public async Task<bool> LeaveMember(ProtoId<CompanyPrototype> company, NetUserId player)
    {
        if (!TryGetCharacterContext(player, out var slot, out _))
            return false;

        if (GetCompanyMember(company, player, slot) is not { } member || member.Owner)
            return false;

        var name = string.IsNullOrWhiteSpace(member.CharacterName)
            ? member.LastSeenUserName
            : member.CharacterName;
        await RemoveMember(player, company, member.CharacterSlot);
        await AddLog(company, CompanyLogType.Left, $"{name} left the company", player);
        return true;
    }

    public IEnumerable<CompanyMemberRecord> GetMembersWithRole(ProtoId<CompanyPrototype> company, Guid roleId)
    {
        if (!_companies.TryGetValue(company, out var members))
            yield break;

        foreach (var member in members)
        {
            if (member.RoleId == roleId)
                yield return member;
        }
    }
}
