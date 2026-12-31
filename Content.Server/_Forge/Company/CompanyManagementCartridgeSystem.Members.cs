using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Content.Server.Chat.Systems;
using Content.Server._Mono.Company;
using Content.Server._NF.Bank;
using Content.Server.Administration;
using Content.Server.CartridgeLoader;
using Content.Shared._Forge.Company;
using Content.Shared._Mono.Company;
using Content.Shared._NF.Bank.Components;
using Content.Shared.CartridgeLoader;
using Content.Shared.IdentityManagement;
using Content.Shared.PDA;
using Content.Shared.UserInterface;
using Robust.Server.Player;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server._Forge.Company;

public sealed partial class CompanyManagementCartridgeSystem
{
    /// <summary>Bulletin, invites, kicks, leaving.</summary>
    private async Task HandleMembers(EntityUid actor, ICommonSession session, ProtoId<CompanyPrototype>? company, CompanyManagementUiMessageEvent msg)
    {
        switch (msg.Action)
        {
            case CompanyManagementUiAction.SetBulletin:
                if (company != null && msg.Text != null &&
                    _company.HasPermission(session, company.Value, CompanyPermission.EditBulletin))
                {
                    await _company.SetBulletin(company.Value, msg.Text, session.UserId);
                }
                break;

            case CompanyManagementUiAction.InvitePlayer:
                if (company != null && msg.Text != null &&
                    _company.HasPermission(session, company.Value, CompanyPermission.Invite))
                {
                    var lookup = await _locator.LookupIdByNameAsync(msg.Text);
                    if (lookup == null)
                        Deny(actor, "company-invite-not-found");
                    else if (await _company.InvitePlayer(company.Value, lookup.UserId, session.UserId) == null)
                        Deny(actor, "company-invite-failed");
                    else
                        _popup.PopupEntity(Loc.GetString("company-invite-sent"), actor, actor);
                }
                break;

            case CompanyManagementUiAction.AcceptInvite:
                if (await _company.AcceptInvite(msg.GuidValue, session.UserId) &&
                    session.AttachedEntity is { } joinedMob)
                {
                    var joinedCompany = _company.GetMemberForCharacter(session.UserId,
                        _company.TryGetCharacterContext(session.UserId, out var slot, out _) ? slot : 0);
                    if (joinedCompany != null)
                        _companySystem.ApplyCompanyToMob(joinedMob, joinedCompany.Value.Company, session);
                }
                break;

            case CompanyManagementUiAction.DeclineInvite:
            case CompanyManagementUiAction.CancelInvite:
                await _company.DeclineInvite(msg.GuidValue, session.UserId);
                break;

            case CompanyManagementUiAction.KickMember:
                if (company != null &&
                    _company.HasPermission(session, company.Value, CompanyPermission.Kick))
                {
                    var kicked = new NetUserId(msg.GuidValue);
                    if (await _company.KickMember(company.Value, kicked, session.UserId, msg.CharacterSlot) &&
                        _player.TryGetSessionById(kicked, out var kickedSession) &&
                        kickedSession.AttachedEntity is { } kickedMob)
                    {
                        _companySystem.ClearCompanyFromMob(kickedMob, company.Value, kickedSession);
                    }
                }
                break;

            case CompanyManagementUiAction.SetRecruitingOpen:
                if (company != null && _company.IsOwnerSession(session, company.Value))
                    await _company.SetRecruitingOpen(company.Value, msg.BoolValue, session.UserId);
                break;

            case CompanyManagementUiAction.LeaveCompany:
                if (company == null)
                    break;

                if (_company.IsOwnerSession(session, company.Value))
                {
                    Deny(actor, "company-leave-owner");
                    break;
                }

                if (await _company.LeaveMember(company.Value, session.UserId))
                {
                    _companySystem.ClearCompanyFromMob(actor, company.Value, session);
                    _popup.PopupEntity(Loc.GetString("company-leave-done"), actor, actor);
                }
                break;
        }
    }
}
