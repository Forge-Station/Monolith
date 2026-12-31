using System.Linq;
using System.Threading.Tasks;
using Content.Server.Administration;
using Content.Shared._Forge.Company;
using Content.Shared._Mono.Company;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server._Mono.Company;

/// <summary>
/// The lobby's company tab: invites and the leader's public word, without a body in the round.
/// Works on the selected character, like the company PDA.
/// </summary>
public sealed partial class CompanyManager
{
    [Dependency] private IPlayerLocator _locator = default!;
    [Dependency] private IEntitySystemManager _entitySystems = default!;

    private readonly Dictionary<string, string> _publicTexts = new();

    public void InitializeLobby()
    {
        _net.RegisterNetMessage<MsgCompanyLobbyRequest>(OnLobbyRequest);
        _net.RegisterNetMessage<MsgCompanyLobbyState>();
        _net.RegisterNetMessage<MsgCompanyPublicTexts>();
    }

    public string GetPublicText(string companyId)
    {
        return _publicTexts.GetValueOrDefault(companyId) ?? string.Empty;
    }

    private async Task LoadPublicTexts()
    {
        _publicTexts.Clear();
        foreach (var (id, text) in await _db.GetCompanyPublicTexts())
            _publicTexts[id] = text;
    }

    private MsgCompanyPublicTexts BuildPublicTexts()
    {
        var msg = new MsgCompanyPublicTexts();
        foreach (var (id, text) in _publicTexts)
            msg.Texts[id] = text;
        foreach (var (id, members) in _companies)
            msg.MemberCounts[id.Id] = members.Count;
        return msg;
    }

    public void SendPublicTexts(INetChannel channel)
    {
        _net.ServerSendMessage(BuildPublicTexts(), channel);
    }

    private void BroadcastPublicTexts()
    {
        foreach (var session in _player.Sessions)
            _net.ServerSendMessage(BuildPublicTexts(), session.Channel);
    }

    private async void OnLobbyRequest(MsgCompanyLobbyRequest msg)
    {
        // async void: an exception here would otherwise vanish without a log line.
        try
        {
            if (!_player.TryGetSessionByChannel(msg.MsgChannel, out var session))
                return;

            var notice = await HandleLobbyRequest(session, msg);
            await SendLobbyState(session, notice);
        }
        catch (Exception e)
        {
            _sawmill.Error($"Company lobby request failed: {e}");
        }
    }

    private ProtoId<CompanyPrototype>? LobbyCompany(ICommonSession session)
    {
        if (!TryGetCharacterContext(session.UserId, out var slot, out _))
            return null;

        if (GetMemberForCharacter(session.UserId, slot) is not { } member || member.Company == "None")
            return null;

        return member.Company;
    }

    /// <returns>A locale id to show the player, or empty.</returns>
    private async Task<string> HandleLobbyRequest(ICommonSession session, MsgCompanyLobbyRequest msg)
    {
        var company = LobbyCompany(session);
        switch (msg.Action)
        {
            case CompanyLobbyAction.SetPublicText:
            {
                if (company == null || !HasPermission(session, company.Value, CompanyPermission.EditBulletin))
                    return "company-lobby-no-right";

                var text = (msg.Text ?? string.Empty).Replace("\r", string.Empty).Trim();
                if (text.Length > CompanyOrgLimits.MaxPublicTextLength)
                    text = text[..CompanyOrgLimits.MaxPublicTextLength].TrimEnd();

                if (text.Length == 0)
                    _publicTexts.Remove(company.Value.Id);
                else
                    _publicTexts[company.Value.Id] = text;

                await _db.SetCompanyPublicText(company.Value.Id, text);
                await AddLog(company.Value, CompanyLogType.BulletinUpdated, "Public text updated", session.UserId);
                BroadcastPublicTexts();
                return "company-lobby-text-saved";
            }

            case CompanyLobbyAction.SetRecruiting:
                if (company == null || !IsOwnerSession(session, company.Value))
                    return "company-lobby-no-right";

                await SetRecruitingOpen(company.Value, msg.Flag, session.UserId);
                return string.Empty;

            case CompanyLobbyAction.Invite:
            {
                if (company == null || !HasPermission(session, company.Value, CompanyPermission.Invite))
                    return "company-lobby-no-right";

                var lookup = await _locator.LookupIdByNameAsync(msg.Text.Trim());
                if (lookup == null)
                    return "company-invite-not-found";
                if (await InvitePlayer(company.Value, lookup.UserId, session.UserId) == null)
                    return "company-invite-failed";

                // The invited player sees it at once if they are in the lobby.
                if (_player.TryGetSessionById(lookup.UserId, out var target))
                    await SendLobbyState(target, string.Empty);
                return "company-invite-sent";
            }

            // Forge-Change-Start: open companies are joined and left without a body
            case CompanyLobbyAction.Join:
            {
                if (company != null)
                    return "company-lobby-already-member";
                if (!_proto.TryIndex<CompanyPrototype>(msg.Text, out var joined) || joined.Hidden ||
                    !IsRecruitingOpen(joined.ID) ||
                    !TryGetCharacterContext(session.UserId, out var joinSlot, out var joinName) ||
                    !await AddMember(session.UserId, joined.ID, joinSlot, joinName))
                {
                    return "company-lobby-accept-failed";
                }

                await AddLog(joined.ID, CompanyLogType.Joined, $"{joinName} joined the company", session.UserId);
                BroadcastPublicTexts();
                return "company-lobby-joined";
            }

            case CompanyLobbyAction.Leave:
                if (company == null)
                    return "company-lobby-no-right";
                if (!await LeaveMember(company.Value, session.UserId))
                    return "company-leave-owner";

                if (session.AttachedEntity is { } leaver)
                    _entitySystems.GetEntitySystem<CompanySystem>().ClearCompanyFromMob(leaver, company.Value, session);
                BroadcastPublicTexts();
                return "company-lobby-left";
            // Forge-Change-End

            case CompanyLobbyAction.AcceptInvite:
                if (company != null)
                    return "company-lobby-already-member";
                if (!await AcceptInvite(msg.InviteId, session.UserId))
                    return "company-lobby-accept-failed";

                SendCompanyWhitelist(session.Channel);
                BroadcastPublicTexts();
                return "company-lobby-joined";

            case CompanyLobbyAction.DeclineInvite:
            case CompanyLobbyAction.CancelInvite:
                await DeclineInvite(msg.InviteId, session.UserId);
                return string.Empty;

            case CompanyLobbyAction.AssignRole:
            case CompanyLobbyAction.CreateRole:
            case CompanyLobbyAction.UpdateRole:
            case CompanyLobbyAction.DeleteRole:
            case CompanyLobbyAction.Kick:
                if (company == null)
                    return "company-lobby-no-right";
                return await HandleLobbyRoles(session, company.Value, msg);
        }

        return string.Empty;
    }

    /// <summary>The same checks as the PDA's roster and roles tabs.</summary>
    private async Task<string> HandleLobbyRoles(ICommonSession session, ProtoId<CompanyPrototype> company, MsgCompanyLobbyRequest msg)
    {
        var companies = _entitySystems.GetEntitySystem<CompanySystem>();
        switch (msg.Action)
        {
            case CompanyLobbyAction.AssignRole:
            {
                if (!HasPermission(session, company, CompanyPermission.AssignAccess) &&
                    !HasPermission(session, company, CompanyPermission.ManageRoles) ||
                    !CanAssignRole(session, company, msg.RoleId))
                {
                    return "company-lobby-no-right";
                }

                var target = new NetUserId(msg.TargetId);
                // Forge-Change-Start: company ranks
                if (!CanChangeRank(session, company, target, msg.TargetSlot, msg.RoleId))
                    return "company-rank-denied";
                // Forge-Change-End

                if (!await AssignRole(company, target, msg.RoleId, session.UserId, msg.TargetSlot))
                    return "company-lobby-role-failed";

                if (_player.TryGetSessionById(target, out var targetSession) && targetSession.AttachedEntity is { } mob)
                    companies.ApplyCompanyAccessTags(mob, company, targetSession);
                if (targetSession != null)
                    await SendLobbyState(targetSession, string.Empty);
                return "company-lobby-role-assigned";
            }

            case CompanyLobbyAction.CreateRole:
            case CompanyLobbyAction.UpdateRole:
            {
                if (!HasPermission(session, company, CompanyPermission.ManageRoles))
                    return "company-lobby-no-right";

                var name = msg.Text.Trim();
                if (name.Length is < 1 or > CompanyOrgLimits.MaxRoleNameLength)
                    return "company-lobby-role-bad-name";

                var grantable = IsOwnerSession(session, company) ? CompanyPermission.All : GetPermissions(session, company);
                var perms = msg.Permissions & grantable;
                var tier = ClampGrantableAccessTier(session, company, msg.Tier);
                if (msg.Action == CompanyLobbyAction.CreateRole)
                    return await CreateRole(company, name, perms, tier) != null ? "company-lobby-role-saved" : "company-lobby-role-failed";

                if (!await UpdateRole(company, msg.RoleId, name, perms, tier))
                    return "company-lobby-role-failed";

                companies.RefreshAccessForMembers(company, GetMembersWithRole(company, msg.RoleId));
                return "company-lobby-role-saved";
            }

            case CompanyLobbyAction.DeleteRole:
            {
                if (!HasPermission(session, company, CompanyPermission.ManageRoles))
                    return "company-lobby-no-right";

                var affected = GetMembersWithRole(company, msg.RoleId).ToList();
                if (!await DeleteRole(company, msg.RoleId))
                    return "company-lobby-role-failed";

                companies.RefreshAccessForMembers(company, affected);
                return "company-lobby-role-deleted";
            }

            case CompanyLobbyAction.Kick:
            {
                if (!HasPermission(session, company, CompanyPermission.Kick))
                    return "company-lobby-no-right";

                var target = new NetUserId(msg.TargetId);
                if (!await KickMember(company, target, session.UserId, msg.TargetSlot))
                    return "company-lobby-kick-failed";

                if (_player.TryGetSessionById(target, out var kicked))
                {
                    if (kicked.AttachedEntity is { } mob)
                        companies.ClearCompanyFromMob(mob, company, kicked);
                    SendCompanyWhitelist(kicked.Channel);
                    await SendLobbyState(kicked, string.Empty);
                }

                BroadcastPublicTexts();
                return "company-lobby-kicked";
            }
        }

        return string.Empty;
    }

    private void FillLobbyRoster(MsgCompanyLobbyState state, ICommonSession session, ProtoId<CompanyPrototype> company)
    {
        TryGetCharacterContext(session.UserId, out var slot, out _);
        var holders = new Dictionary<Guid, int>();
        foreach (var member in GetCompanyMembers(company)
                     .OrderByDescending(m => m.Owner)
                     .ThenBy(m => m.CharacterName, StringComparer.CurrentCultureIgnoreCase))
        {
            var role = ResolveRole(company, member.RoleId);
            var roleId = role?.Id ?? Guid.Empty;
            holders[roleId] = holders.GetValueOrDefault(roleId) + 1;
            state.Members.Add(new CompanyLobbyMember
            {
                UserId = member.PlayerUserId,
                Slot = member.CharacterSlot,
                UserName = member.LastSeenUserName,
                CharacterName = member.CharacterName,
                Owner = member.Owner,
                Online = _player.TryGetSessionById(new NetUserId(member.PlayerUserId), out _),
                RoleId = roleId,
                RoleName = role?.Name ?? string.Empty,
            });

            if (member.PlayerUserId == session.UserId.UserId && member.CharacterSlot == slot)
                state.RoleName = role?.Name ?? string.Empty;
        }

        foreach (var role in GetRoleDatas(company))
        {
            state.Roles.Add(new CompanyLobbyRole
            {
                Id = role.RoleId,
                Name = role.Name,
                Permissions = role.Permissions,
                Tier = role.AccessTier,
                IsDefault = role.IsDefault,
                Holders = holders.GetValueOrDefault(role.RoleId),
            });
        }
    }

    // Forge-Change-Start: admin changes reach an open company tab without a reconnect
    public async void RefreshLobby(NetUserId player)
    {
        try
        {
            if (_player.TryGetSessionById(player, out var session))
                await SendLobbyState(session, string.Empty);
        }
        catch (Exception e)
        {
            _sawmill.Error($"Company lobby refresh failed: {e}");
        }
    }
    // Forge-Change-End

    public async Task SendLobbyState(ICommonSession session, string notice)
    {
        var company = LobbyCompany(session);
        TryGetCharacterContext(session.UserId, out _, out var characterName);
        var state = new MsgCompanyLobbyState
        {
            CharacterName = characterName,
            Notice = notice,
        };

        if (company != null)
        {
            state.CompanyId = company.Value.Id;
            state.IsOwner = IsOwnerSession(session, company.Value);
            state.CanEditText = HasPermission(session, company.Value, CompanyPermission.EditBulletin);
            state.CanInvite = HasPermission(session, company.Value, CompanyPermission.Invite);
            state.Permissions = state.IsOwner ? CompanyPermission.All : GetPermissions(session, company.Value);
            state.Tier = state.IsOwner ? CompanyAccessTier.High : GetAccessTier(session.UserId, company.Value);
            FillLobbyRoster(state, session, company.Value);
            state.MemberCount = GetCompanyMembers(company.Value).Count;
            state.MaxMembers = MaxMembers(company.Value);
        }

        foreach (var invite in await GetInvitationDatas(session.UserId, state.CanInvite ? company : null))
        {
            state.Invites.Add(new CompanyLobbyInvite
            {
                Id = invite.InviteId,
                CompanyId = invite.Company,
                CompanyName = invite.CompanyName,
                OtherName = invite.Incoming ? invite.FromUserName : invite.TargetUserName,
                Incoming = invite.Incoming,
            });
        }

        _net.ServerSendMessage(state, session.Channel);
        if (notice.Length > 0 || state.Invites.Count > 0 || company != null)
            _net.ServerSendMessage(BuildPublicTexts(), session.Channel);
    }
}
