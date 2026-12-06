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
    public int GetBankBalance(ProtoId<CompanyPrototype> company)
    {
        return _bankBalances.GetValueOrDefault(company.Id, 0);
    }

    public bool IsAtWar(ProtoId<CompanyPrototype> company)
    {
        if (!_relations.TryGetValue(company, out var relations))
            return false;

        foreach (var rel in relations)
        {
            if ((CompanyRelationKind)rel.RelationType == CompanyRelationKind.War)
                return true;
        }

        return false;
    }

    public int GetSpendableBalance(ProtoId<CompanyPrototype> company)
    {
        var balance = GetBankBalance(company);
        if (!IsAtWar(company))
            return balance;

        return Math.Max(0, balance - CompanyOrgLimits.WarTreasuryReserve);
    }

    public async Task<bool> TryDepositBank(ProtoId<CompanyPrototype> company, int amount, NetUserId? actor = null)
    {
        if (amount <= 0 || amount > CompanyOrgLimits.MaxBankTransaction)
            return false;

        var gate = GetBankLock(company);
        await gate.WaitAsync();
        try
        {
            var balance = GetBankBalance(company);
            var next = (long)balance + amount;
            if (next > CompanyOrgLimits.MaxBankBalance)
                return false;

            balance = (int)next;
            _bankBalances[company] = balance;
            await _db.SetCompanyBankBalance(company, balance);
            await AddLog(company, CompanyLogType.BankDeposit, $"Deposited {amount}", actor);
            return true;
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<bool> TryWithdrawBank(ProtoId<CompanyPrototype> company, int amount, NetUserId? actor = null, bool ignoreWarFreeze = false)
    {
        if (amount <= 0 || amount > CompanyOrgLimits.MaxBankTransaction)
            return false;

        var gate = GetBankLock(company);
        await gate.WaitAsync();
        try
        {
            var balance = GetBankBalance(company);
            var available = !ignoreWarFreeze && IsAtWar(company)
                ? Math.Max(0, balance - CompanyOrgLimits.WarTreasuryReserve)
                : balance;
            if (available < amount)
                return false;

            balance -= amount;
            _bankBalances[company] = balance;
            await _db.SetCompanyBankBalance(company, balance);
            await AddLog(company, CompanyLogType.BankWithdraw, $"Withdrew {amount}", actor);
            return true;
        }
        finally
        {
            gate.Release();
        }
    }

    public string GetBulletin(ProtoId<CompanyPrototype> company)
    {
        return _bulletins.GetValueOrDefault(company.Id, string.Empty);
    }

    public async Task SetBulletin(ProtoId<CompanyPrototype> company, string text, NetUserId? actor = null)
    {
        text ??= string.Empty;
        if (text.Length > CompanyOrgLimits.MaxBulletinLength)
            text = text[..CompanyOrgLimits.MaxBulletinLength];

        var previous = GetBulletin(company);
        if (previous == text)
            return;

        _bulletins[company] = text;
        await _db.SetCompanyBulletin(company, text);
        await AddLog(company, CompanyLogType.BulletinUpdated, "Bulletin updated", actor);
    }
}
