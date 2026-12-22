using System.Linq;
using System.Threading.Tasks;
using Content.Server.Database;
using Content.Shared._Forge.Company;
using Content.Shared._Mono.Company;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server._Mono.Company;

/// <summary>
/// Forge: ranks of large companies. A rank is an ordinary company role with a fixed id;
/// who holds it is stored with the membership, so it lasts between rounds and restarts.
/// </summary>
public sealed partial class CompanyManager
{
    /// <summary>Creates the roles of the company's ranks that are not in the database yet.</summary>
    private async Task EnsureRankRoles(string companyId)
    {
        foreach (var rank in _proto.EnumeratePrototypes<CompanyRankPrototype>().OrderBy(r => r.Order))
        {
            if (rank.Company.Id != companyId)
                continue;

            var id = CompanyRanks.RoleId(rank.ID);
            if (_roles[companyId].Any(role => role.Id == id))
                continue;

            // The entry rank takes the place of the stock "Member" role, rights included.
            var permissions = rank.Entry
                ? CompanyPermission.MemberDefault | CompanyPermission.Warehouse
                : CompanyPermission.None;
            foreach (var permission in rank.Permissions)
                permissions |= permission;

            var role = new CompanyRole
            {
                Id = id,
                CompanyId = companyId,
                Name = rank.Name,
                Permissions = (long) permissions,
                AccessTier = (int) rank.Tier,
                IsDefault = rank.Entry,
            };
            await _db.UpsertCompanyRole(role);
            _roles[companyId].Add(role);
        }
    }

    /// <summary>
    /// The stock roles a company with ranks does without. It keeps "Member" only if it has no entry rank
    /// to put newcomers in.
    /// </summary>
    private HashSet<string> RedundantPresets(string companyId)
    {
        var result = new HashSet<string>();
        if (!CompanyRanks.HasRanks(_proto, companyId))
            return result;

        result.Add(CompanyRolePresets.Officer);
        result.Add(CompanyRolePresets.Treasurer);
        if (_proto.EnumeratePrototypes<CompanyRankPrototype>().Any(r => r.Entry && r.Company.Id == companyId))
            result.Add(CompanyRolePresets.Member);

        return result;
    }

    /// <summary>Drops those roles from an older database. Their holders fall back to the default role.</summary>
    private async Task RemoveRedundantPresets(string companyId)
    {
        var redundant = RedundantPresets(companyId);
        foreach (var role in _roles[companyId].Where(r => redundant.Contains(r.Name)).ToList())
        {
            await _db.DeleteCompanyRole(role.Id);
            _roles[companyId].Remove(role);
        }
    }

    /// <summary>The role of an ordinary member: "Member", or the entry rank where there is none.</summary>
    private Guid? BaseRoleId(ProtoId<CompanyPrototype> company)
    {
        return PresetRoleId(company, CompanyRolePresets.Member) ?? ResolveRole(company, null)?.Id;
    }

    private async void OnCharacterDeleted(NetUserId userId, int slot)
    {
        // async void: an exception here would otherwise vanish without a log line.
        try
        {
            await RemoveCharacter(userId, slot);
        }
        catch (Exception e)
        {
            _sawmill.Error($"Removing a deleted character from its company failed: {e}");
        }
    }

    /// <summary>
    /// Ends the membership of the character in a slot, so the next one there does not inherit its rank.
    /// A deleted leader leaves the company without one until an admin appoints another.
    /// </summary>
    public async Task RemoveCharacter(NetUserId userId, int slot)
    {
        if (GetMemberForCharacter(userId, slot) is not { } member)
            return;

        var label = string.IsNullOrWhiteSpace(member.CharacterName) ? member.LastSeenUserName : member.CharacterName;
        await RemoveMember(userId, member.Company, slot);
        await AddLog(member.Company, CompanyLogType.Left, $"{label} left: the character was deleted", userId);
        BroadcastPublicTexts();
    }

    private int RankOrder(Guid? roleId)
    {
        return CompanyRanks.TryGetRank(_proto, roleId, out var rank) ? rank!.Order : 0;
    }

    /// <summary>
    /// The limits ranks add on top of <see cref="CanAssignRole"/>: only so many may hold a rank, and nobody
    /// but the leader changes the rank of an equal or a superior, or hands out one that is not below their own.
    /// </summary>
    public bool CanChangeRank(
        ICommonSession session,
        ProtoId<CompanyPrototype> company,
        NetUserId target,
        int characterSlot,
        Guid roleId)
    {
        if (GetCompanyMember(company, target, characterSlot) is not { } member)
            return false;

        var isRank = CompanyRanks.TryGetRank(_proto, roleId, out var newRank);
        var currentOrder = RankOrder(member.RoleId);

        if (isRank && newRank!.MaxHolders > 0 && member.RoleId != roleId &&
            GetCompanyMembers(company).Count(m => m.RoleId == roleId) >= newRank.MaxHolders)
        {
            return false;
        }

        if (IsOwnerSession(session, company))
            return true;

        // Neither the old nor the new role is a rank: the ordinary role checks are enough.
        if (!isRank && currentOrder == 0)
            return true;

        if (!TryGetCharacterContext(session.UserId, out var slot, out _) ||
            GetCompanyMember(company, session.UserId, slot) is not { } actor)
        {
            return false;
        }

        var actorOrder = RankOrder(actor.RoleId);
        return !member.Owner && actorOrder > currentOrder && actorOrder > (isRank ? newRank!.Order : 0);
    }

    /// <summary>Tells the client which company and role each of its character slots has.</summary>
    public void SendJobAccess(INetChannel channel)
    {
        var msg = new MsgCompanyJobAccess();
        foreach (var (company, members) in _companies)
        {
            foreach (var member in members)
            {
                if (member.PlayerUserId == channel.UserId.UserId)
                    msg.Slots[member.CharacterSlot] = (company.Id, member.Owner, member.RoleId ?? Guid.Empty);
            }
        }

        _net.ServerSendMessage(msg, channel);
    }

    private void SendJobAccess(NetUserId userId)
    {
        if (_player.TryGetSessionById(userId, out var session))
            SendJobAccess(session.Channel);
    }
}
