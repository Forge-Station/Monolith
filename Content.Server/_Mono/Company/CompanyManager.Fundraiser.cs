using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Content.Server.Database;
using Content.Shared._Forge.Company;
using Content.Shared._Mono.Company;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;

namespace Content.Server._Mono.Company;

/// <summary>
/// A fundraiser for one company goal: members chip in from their own accounts, and the goal is bought the moment
/// the pool covers it. The pool is kept apart from the treasury, so the war freeze does not lock it.
/// </summary>
public sealed partial class CompanyManager
{
    private readonly Dictionary<string, CompanyFundraiserRecord> _fundraisers = new();
    private readonly Dictionary<string, List<CompanyPledgeRecord>> _pledges = new();
    private readonly SemaphoreSlim _fundGate = new(1, 1);

    public bool TryGetFundraiser(ProtoId<CompanyPrototype> company, out string projectId, out long pool, out IReadOnlyList<CompanyPledgeRecord> pledges)
    {
        if (_fundraisers.TryGetValue(company.Id, out var fund))
        {
            projectId = fund.ProjectId;
            pool = fund.Pool;
            pledges = _pledges.GetValueOrDefault(company.Id) ?? new List<CompanyPledgeRecord>();
            return true;
        }

        projectId = string.Empty;
        pool = 0;
        pledges = Array.Empty<CompanyPledgeRecord>();
        return false;
    }

    /// <summary>How much the running fundraiser still needs, or 0 when there is none.</summary>
    public long FundraiserRemaining(ProtoId<CompanyPrototype> company)
    {
        if (!_fundraisers.TryGetValue(company.Id, out var fund) ||
            !_proto.TryIndex<CompanyProjectPrototype>(fund.ProjectId, out var project))
            return 0;

        return Math.Max(0, project.Cost - fund.Pool);
    }

    public async Task<string?> TryStartFundraiser(ProtoId<CompanyPrototype> company, string? projectId, NetUserId actor)
    {
        if (projectId == null || !_proto.TryIndex<CompanyProjectPrototype>(projectId, out var offered) ||
            offered.FactionOnly && !CompanyRanks.HasRanks(_proto, company)) // Forge-Change
            return "company-fund-gone";
        if (HasProject(company, projectId))
            return "company-spend-owned";

        await _fundGate.WaitAsync();
        try
        {
            if (_fundraisers.ContainsKey(company.Id))
                return "company-fund-busy";

            var fund = new CompanyFundraiserRecord { CompanyId = company.Id, ProjectId = projectId };
            _fundraisers[company.Id] = fund;
            _pledges[company.Id] = new List<CompanyPledgeRecord>();
            await _db.SetCompanyFundraiser(company.Id, fund, _pledges[company.Id]);
            await AddLog(company, CompanyLogType.ProjectUnlocked, $"Started a fundraiser for {projectId}", actor);
            return null;
        }
        finally
        {
            _fundGate.Release();
        }
    }

    /// <summary>Ends the fundraiser. What was raised goes into the treasury.</summary>
    public async Task<string?> TryCancelFundraiser(ProtoId<CompanyPrototype> company, NetUserId actor)
    {
        await _fundGate.WaitAsync();
        try
        {
            if (!_fundraisers.TryGetValue(company.Id, out var fund))
                return "company-fund-none";

            await DropFundraiser(company);
            if (fund.Pool > 0)
                await TryDepositBank(company, (int) Math.Min(fund.Pool, CompanyOrgLimits.MaxBankTransaction), actor);
            await AddLog(company, CompanyLogType.ProjectUnlocked, $"Cancelled the fundraiser for {fund.ProjectId}, {fund.Pool} to the treasury", actor);
            return null;
        }
        finally
        {
            _fundGate.Release();
        }
    }

    /// <summary>
    /// Adds a member's money to the pool. The caller has already taken <paramref name="amount"/> from them and gives
    /// it back when this fails. Returns whether the goal got bought by this pledge.
    /// </summary>
    public async Task<(string? Error, bool Completed)> TryPledge(ProtoId<CompanyPrototype> company, NetUserId user, string name, int amount)
    {
        if (amount <= 0)
            return ("company-fund-amount", false);

        await _fundGate.WaitAsync();
        try
        {
            if (!_fundraisers.TryGetValue(company.Id, out var fund) ||
                !_proto.TryIndex<CompanyProjectPrototype>(fund.ProjectId, out var project))
                return ("company-fund-none", false);
            if (fund.Pool + amount > project.Cost)
                return ("company-fund-too-much", false);

            fund.Pool += amount;
            var pledges = _pledges.GetValueOrDefault(company.Id) ?? new List<CompanyPledgeRecord>();
            _pledges[company.Id] = pledges;
            var pledge = pledges.Find(p => p.UserId == user.UserId);
            if (pledge == null)
            {
                pledge = new CompanyPledgeRecord { CompanyId = company.Id, UserId = user.UserId };
                pledges.Add(pledge);
            }

            pledge.Name = name;
            pledge.Amount += amount;
            await AddLog(company, CompanyLogType.BankDeposit, $"Chipped in {amount} for {fund.ProjectId}", user);

            if (fund.Pool >= project.Cost)
            {
                await CompleteFundraiser(company, fund, user);
                return (null, true);
            }

            await _db.SetCompanyFundraiser(company.Id, fund, pledges);
            return (null, false);
        }
        finally
        {
            _fundGate.Release();
        }
    }

    /// <summary>Buys the goal now: the pool pays first, the treasury the rest.</summary>
    public async Task<string?> TryFinishFundraiser(ProtoId<CompanyPrototype> company, NetUserId actor)
    {
        await _fundGate.WaitAsync();
        try
        {
            if (!_fundraisers.TryGetValue(company.Id, out var fund) ||
                !_proto.TryIndex<CompanyProjectPrototype>(fund.ProjectId, out var project))
                return "company-fund-none";

            var rest = (int) Math.Max(0, project.Cost - fund.Pool);
            if (rest > 0 && !await TryWithdrawBank(company, rest, actor))
                return IsAtWar(company) ? "company-war-frozen-generic" : "company-spend-no-funds-generic";

            fund.Pool += rest;
            await CompleteFundraiser(company, fund, actor);
            return null;
        }
        finally
        {
            _fundGate.Release();
        }
    }

    /// <summary>Called when a goal gets bought some other way: a fundraiser for it has nothing left to do.</summary>
    private async Task SettleFundraiserFor(ProtoId<CompanyPrototype> company, string projectId, NetUserId? actor)
    {
        if (!_fundraisers.TryGetValue(company.Id, out var fund) || fund.ProjectId != projectId)
            return;

        await DropFundraiser(company);
        if (fund.Pool > 0)
            await TryDepositBank(company, (int) Math.Min(fund.Pool, CompanyOrgLimits.MaxBankTransaction), actor);
    }

    private async Task CompleteFundraiser(ProtoId<CompanyPrototype> company, CompanyFundraiserRecord fund, NetUserId? actor)
    {
        var cost = _proto.TryIndex<CompanyProjectPrototype>(fund.ProjectId, out var project) ? project.Cost : fund.Pool;
        await DropFundraiser(company);

        if (!_projects.TryGetValue(company, out var owned))
        {
            owned = new HashSet<string>();
            _projects[company] = owned;
        }

        owned.Add(fund.ProjectId);
        await SaveDevelopment(company);
        await AddLog(company, CompanyLogType.ProjectUnlocked, $"Unlocked {fund.ProjectId} for {cost} by fundraiser", actor);

        var left = fund.Pool - cost;
        if (left > 0)
            await TryDepositBank(company, (int) Math.Min(left, CompanyOrgLimits.MaxBankTransaction), actor);
    }

    private async Task DropFundraiser(ProtoId<CompanyPrototype> company)
    {
        _fundraisers.Remove(company.Id);
        _pledges.Remove(company.Id);
        await _db.SetCompanyFundraiser(company.Id, null, Array.Empty<CompanyPledgeRecord>());
    }

    private async Task LoadCompanyExtras()
    {
        await _db.EnsureCompanyExtraTables();

        _fundraisers.Clear();
        _pledges.Clear();
        foreach (var fund in await _db.GetCompanyFundraisers())
            _fundraisers[fund.CompanyId] = fund;
        foreach (var pledge in await _db.GetCompanyPledges())
        {
            if (!_pledges.TryGetValue(pledge.CompanyId, out var list))
                _pledges[pledge.CompanyId] = list = new List<CompanyPledgeRecord>();
            list.Add(pledge);
        }

        await LoadJobTerms();
        await LoadPublicTexts();
        await SeedStartingRelations();
    }
}
