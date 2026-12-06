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
    /// <summary>Treasury transfers between a member and the company account.</summary>
    private async Task HandleBank(EntityUid actor, ICommonSession session, ProtoId<CompanyPrototype>? company, CompanyManagementUiMessageEvent msg)
    {
        switch (msg.Action)
        {
            case CompanyManagementUiAction.BankDeposit:
                if (company != null &&
                    _company.HasPermission(session, company.Value, CompanyPermission.BankDeposit) &&
                    msg.Amount > 0 &&
                    msg.Amount <= CompanyOrgLimits.MaxBankTransaction)
                {
                    var bankLock = GetActorBankLock(session.UserId.UserId);
                    await bankLock.WaitAsync();
                    try
                    {
                        if (_bank.TryBankWithdraw(actor, msg.Amount))
                        {
                            if (!await _company.TryDepositBank(company.Value, msg.Amount, session.UserId))
                                _bank.TryBankDeposit(actor, msg.Amount, tax: false);
                        }
                    }
                    finally
                    {
                        bankLock.Release();
                    }
                }
                break;

            case CompanyManagementUiAction.BankWithdraw:
                if (company != null && _company.IsAtWar(company.Value))
                {
                    Deny(actor, "company-war-no-withdraw");
                    break;
                }

                if (company != null &&
                    _company.HasPermission(session, company.Value, CompanyPermission.BankWithdraw) &&
                    msg.Amount > 0 &&
                    msg.Amount <= CompanyOrgLimits.MaxBankTransaction)
                {
                    var bankLock = GetActorBankLock(session.UserId.UserId);
                    await bankLock.WaitAsync();
                    try
                    {
                        if (await _company.TryWithdrawBank(company.Value, msg.Amount, session.UserId))
                        {
                            if (!_bank.TryBankDeposit(actor, msg.Amount, tax: false))
                                await _company.TryDepositBank(company.Value, msg.Amount, session.UserId);
                        }
                    }
                    finally
                    {
                        bankLock.Release();
                    }
                }
                break;
        }
    }
}
