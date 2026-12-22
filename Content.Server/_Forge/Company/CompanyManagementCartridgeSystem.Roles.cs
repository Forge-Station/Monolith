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
    /// <summary>Role editing and assignment.</summary>
    private async Task HandleRoles(EntityUid actor, ICommonSession session, ProtoId<CompanyPrototype>? company, CompanyManagementUiMessageEvent msg)
    {
        switch (msg.Action)
        {
            case CompanyManagementUiAction.CreateRole:
                if (company != null && msg.Text != null &&
                    _company.HasPermission(session, company.Value, CompanyPermission.ManageRoles))
                {
                    var grantable = _company.IsOwnerSession(session, company.Value)
                        ? CompanyPermission.All
                        : _company.GetPermissions(session, company.Value);
                    var perms = msg.Permissions & grantable;
                    var tier = _company.ClampGrantableAccessTier(session, company.Value, msg.AccessTier);
                    await _company.CreateRole(company.Value, msg.Text, perms, tier);
                }
                break;

            case CompanyManagementUiAction.UpdateRole:
                if (company != null && msg.Text != null &&
                    _company.HasPermission(session, company.Value, CompanyPermission.ManageRoles))
                {
                    var grantable = _company.IsOwnerSession(session, company.Value)
                        ? CompanyPermission.All
                        : _company.GetPermissions(session, company.Value);
                    var perms = msg.Permissions & grantable;
                    var tier = _company.ClampGrantableAccessTier(session, company.Value, msg.AccessTier);
                    if (await _company.UpdateRole(company.Value, msg.GuidValue, msg.Text, perms, tier))
                    {
                        _companySystem.RefreshAccessForMembers(
                            company.Value,
                            _company.GetMembersWithRole(company.Value, msg.GuidValue));
                    }
                }
                break;

            case CompanyManagementUiAction.DeleteRole:
                if (company != null &&
                    _company.HasPermission(session, company.Value, CompanyPermission.ManageRoles))
                {
                    var deletedRole = msg.GuidValue;
                    var affected = _company.GetMembersWithRole(company.Value, deletedRole).ToList();
                    if (await _company.DeleteRole(company.Value, deletedRole))
                        _companySystem.RefreshAccessForMembers(company.Value, affected);
                }
                break;

            case CompanyManagementUiAction.AssignRole:
                if (company != null &&
                    (_company.HasPermission(session, company.Value, CompanyPermission.AssignAccess) ||
                     _company.HasPermission(session, company.Value, CompanyPermission.ManageRoles)) &&
                    msg.GuidValue2 is { } roleId &&
                    _company.CanAssignRole(session, company.Value, roleId))
                {
                    var target = new NetUserId(msg.GuidValue);
                    if (!_company.CanChangeRank(session, company.Value, target, msg.CharacterSlot, roleId))
                    {
                        Deny(actor, "company-rank-denied");
                        break;
                    }

                    if (await _company.AssignRole(company.Value, target, roleId, session.UserId, msg.CharacterSlot))
                    {
                        if (_player.TryGetSessionById(target, out var targetSession) &&
                            targetSession.AttachedEntity is { } mob)
                        {
                            _companySystem.ApplyCompanyAccessTags(mob, company.Value, targetSession);
                        }
                    }
                }
                break;
        }
    }
}
