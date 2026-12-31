using System.Linq;
using System.Threading.Tasks;
using Content.Server._NF.Shipyard.Components;
using Content.Server.Cargo.Components;
using Content.Shared.Cargo.Components;
using Content.Server.Popups;
using Content.Server.Stack;
using Content.Shared._Forge.Company;
using Content.Shared._Mono.Company;
using Content.Shared._NF.Bank.Components;
using Content.Shared._NF.Shipyard.Prototypes;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Inventory;
using Content.Shared.Mobs.Components;
using Content.Shared.Stacks;
using Content.Shared.Storage;
using Robust.Server.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.GameObjects;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server._Forge.Company;

public sealed partial class CompanyManagementCartridgeSystem
{
    private async Task AcceptContract(EntityUid actor, ICommonSession session, ProtoId<CompanyPrototype>? company, string? id, bool funded)
    {
        if (company == null || id == null ||
            _company.GetPermissions(session, company.Value) == CompanyPermission.None ||
            !_proto.TryIndex<CompanyContractPrototype>(id, out var contract))
            return;

        if (funded && !_company.HasPermission(session, company.Value, CompanyPermission.PostContracts))
            return;

        if (_company.TryGetContract(company.Value, out _, out _))
        {
            Deny(actor, "company-spend-contract-busy");
            return;
        }

        if (!await _company.TrySetContract(company.Value, id, funded, funded ? contract.Reward : 0, session.UserId))
            DenySpendFailed(actor, company.Value, funded ? contract.Reward : 0);
        else
            _popup.PopupEntity(Loc.GetString(funded ? "company-spend-contract-reserved" : "company-spend-contract-accepted"), actor, actor);
    }

    private async Task CancelContract(EntityUid actor, ICommonSession session, ProtoId<CompanyPrototype>? company)
    {
        if (company == null || _company.GetPermissions(session, company.Value) == CompanyPermission.None)
            return;

        if (!await _company.TryClearContract(company.Value, refund: true, session.UserId))
            return;

        _popup.PopupEntity(Loc.GetString("company-spend-contract-cancelled"), actor, actor);
    }

    public async Task<bool> TurnInContract(EntityUid actor, ICommonSession session, ProtoId<CompanyPrototype>? company)
    {
        if (company == null ||
            _company.GetPermissions(session, company.Value) == CompanyPermission.None ||
            !_company.TryGetContract(company.Value, out var contractId, out var funded) ||
            !_proto.TryIndex<CompanyContractPrototype>(contractId, out var contract))
            return false;

        if (!TryComp<BankAccountComponent>(actor, out _))
        {
            Deny(actor, "company-spend-no-bank");
            return false;
        }

        var have = CountContractItems(actor, contract);
        if (have < contract.Count)
        {
            Deny(actor, "company-spend-contract-short", ("have", CompanyNumbers.Format(have)), ("need", CompanyNumbers.Format(contract.Count)));
            return false;
        }

        ConsumeContractItems(actor, contract, contract.Count);
        var memberPercent = funded ? CompanyOrgLimits.FundedMemberPercent : CompanyOrgLimits.MarketMemberPercent;
        var memberPay = contract.Reward * memberPercent / 100;
        var treasuryPay = contract.Reward - memberPay;
        _bank.TryBankDeposit(actor, memberPay, tax: false);
        if (treasuryPay > 0)
            await _company.TryDepositBank(company.Value, treasuryPay, session.UserId);

        await _company.TryClearContract(company.Value, refund: false, session.UserId);
        await _company.AddLog(company.Value, CompanyLogType.ContractCompleted, $"Completed {contractId}: member {memberPay}, treasury {treasuryPay}", session.UserId);
        _popup.PopupEntity(Loc.GetString("company-spend-contract-done",
            ("pay", CompanyNumbers.Format(memberPay)),
            ("treasury", CompanyNumbers.Format(treasuryPay))), actor, actor);
        return true;
    }

    private int CountContractItems(EntityUid actor, CompanyContractPrototype contract)
    {
        var total = 0;
        foreach (var item in MatchingItems(actor, contract))
            total += ItemCount(item);
        return total;
    }

    private void ConsumeContractItems(EntityUid actor, CompanyContractPrototype contract, int need)
    {
        var left = need;
        foreach (var item in MatchingItems(actor, contract))
        {
            if (left <= 0)
                return;

            if (TryComp<StackComponent>(item, out var stack))
            {
                var take = Math.Min(stack.Count, left);
                _stack.SetCount(item, stack.Count - take);
                left -= take;
            }
            else
            {
                QueueDel(item);
                left--;
            }
        }
    }

    private List<EntityUid> MatchingItems(EntityUid actor, CompanyContractPrototype contract)
    {
        var list = new List<EntityUid>();
        foreach (var item in _inventory.GetHandOrInventoryEntities(actor))
        {
            if (!string.IsNullOrEmpty(contract.StackType))
            {
                if (TryComp<StackComponent>(item, out var stack) && stack.StackTypeId == contract.StackType)
                    list.Add(item);
            }
            else if (contract.Item is { } wanted && Prototype(item)?.ID == wanted.Id)
            {
                list.Add(item);
            }
        }

        return list;
    }

    private int ItemCount(EntityUid item)
    {
        return TryComp<StackComponent>(item, out var stack) ? stack.Count : 1;
    }
}
