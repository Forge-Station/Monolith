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
    /// <summary>Safe, projects, supplies, ships, contracts and jobs.</summary>
    private async Task HandleOperations(EntityUid actor, ICommonSession session, ProtoId<CompanyPrototype>? company, CompanyManagementUiMessageEvent msg)
    {
        switch (msg.Action)
        {
            case CompanyManagementUiAction.OpenVault:
                if (company != null)
                    await _vault.Open(actor, session, company.Value.Id);
                break;

            case CompanyManagementUiAction.BuyProject:
                await BuyProject(actor, session, company, msg.Text);
                break;

            case CompanyManagementUiAction.BuySupply:
                await BuySupply(actor, session, company, msg.Text);
                break;

            case CompanyManagementUiAction.BuyShip:
                await BuyShip(actor, session, company, msg.Text);
                break;

            case CompanyManagementUiAction.AcceptContract:
                await AcceptContract(actor, session, company, msg.Text, funded: false);
                break;

            case CompanyManagementUiAction.FundContract:
                await AcceptContract(actor, session, company, msg.Text, funded: true);
                break;

            case CompanyManagementUiAction.TurnInContract:
                Deny(actor, "company-job-board-where");
                break;

            case CompanyManagementUiAction.PostCreditJob:
                await PostCreditJob(actor, session, company, msg.Text, msg.Amount);
                break;

            case CompanyManagementUiAction.PostItemJob:
                await PostItemJob(actor, session, company, msg.Text);
                break;

            case CompanyManagementUiAction.AcceptJob:
                await AcceptJob(actor, session, company, msg.Text);
                break;

            case CompanyManagementUiAction.AbandonJob:
                await AbandonJob(actor, session, company);
                break;

            case CompanyManagementUiAction.CancelJob:
                await CancelJob(actor, session, company, msg.Text, actor);
                break;

            case CompanyManagementUiAction.CancelContract:
                await CancelContract(actor, session, company);
                break;

            case CompanyManagementUiAction.ReportJobDone:
                await ReportJobDone(actor, session, company);
                break;

            case CompanyManagementUiAction.ApproveJob:
                await ReviewJob(actor, session, company, msg.Text, approve: true);
                break;

            case CompanyManagementUiAction.RejectJob:
                await ReviewJob(actor, session, company, msg.Text, approve: false);
                break;
        }
    }
}
