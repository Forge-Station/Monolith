using System.Threading.Tasks;
using Content.Shared._Forge.Company;
using Content.Shared._Mono.Company;
using Robust.Shared.Prototypes;

namespace Content.Server._Mono.Company;

/// <summary>
/// Forge: a company treasury standing in for a station sector account (TSF, the Empire, the Renegades).
/// Station code (ATMs, payroll, taxes, fines) needs an answer right away, so these calls change the
/// in-memory balance at once; the database write and the company log are batched by <see cref="FlushStationAccounts"/>.
/// </summary>
public sealed partial class CompanyManager
{
    private readonly HashSet<string> _stationDirtyBanks = new();
    private readonly Dictionary<string, (long In, long Out)> _stationLogTotals = new();

    /// <summary>Spendable balance of a company acting as a station account.</summary>
    public int GetStationAccountBalance(ProtoId<CompanyPrototype> company, bool ignoreWarFreeze = false)
    {
        return ignoreWarFreeze ? GetBankBalance(company) : GetSpendableBalance(company);
    }

    public bool TryStationAccountDeposit(ProtoId<CompanyPrototype> company, int amount)
    {
        if (amount <= 0)
            return false;

        var next = (long) GetBankBalance(company) + amount;
        if (next > CompanyOrgLimits.MaxBankBalance)
            return false;

        _bankBalances[company.Id] = (int) next;
        MarkStationAccount(company.Id, amount, 0);
        return true;
    }

    public bool TryStationAccountWithdraw(ProtoId<CompanyPrototype> company, int amount, bool ignoreWarFreeze = false)
    {
        if (amount <= 0 || GetStationAccountBalance(company, ignoreWarFreeze) < amount)
            return false;

        _bankBalances[company.Id] = GetBankBalance(company) - amount;
        MarkStationAccount(company.Id, 0, amount);
        return true;
    }

    private void MarkStationAccount(string company, long deposited, long withdrawn)
    {
        _stationDirtyBanks.Add(company);
        var totals = _stationLogTotals.GetValueOrDefault(company);
        _stationLogTotals[company] = (totals.In + deposited, totals.Out + withdrawn);
    }

    /// <summary>Saves balances changed through station accounts; with <paramref name="writeLog"/>, also logs the totals.</summary>
    public void FlushStationAccounts(bool writeLog)
    {
        foreach (var company in _stationDirtyBanks)
            _ = SaveBankBalance(company);
        _stationDirtyBanks.Clear();

        if (!writeLog || _stationLogTotals.Count == 0)
            return;

        foreach (var (company, (deposited, withdrawn)) in _stationLogTotals)
        {
            if (deposited > 0)
                _ = AddLog(company, CompanyLogType.BankDeposit, $"Station account income {deposited}", null);
            if (withdrawn > 0)
                _ = AddLog(company, CompanyLogType.BankWithdraw, $"Station account spending {withdrawn}", null);
        }

        _stationLogTotals.Clear();
    }

    private async Task SaveBankBalance(string company)
    {
        var gate = GetBankLock(company);
        await gate.WaitAsync();
        try
        {
            // Writes the balance as it is now, so a late save never rolls back a newer change.
            await _db.SetCompanyBankBalance(company, GetBankBalance(company));
        }
        finally
        {
            gate.Release();
        }
    }
}
