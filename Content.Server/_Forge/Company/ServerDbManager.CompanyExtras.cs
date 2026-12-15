using System.Threading;
using System.Threading.Tasks;

namespace Content.Server.Database;

public partial interface IServerDbManager
{
    Task EnsureCompanyExtraTables();
    Task<Dictionary<string, long>> GetCompanyJobDeadlines(CancellationToken cancel = default);
    /// <summary>Sets when a taken job runs out, or forgets it when null.</summary>
    Task SetCompanyJobDeadline(string jobId, long? deadlineUnix);
    Task<List<CompanyJobStatsRecord>> GetCompanyJobStats(CancellationToken cancel = default);
    Task SetCompanyJobStats(CompanyJobStatsRecord stats);
    Task<List<CompanyFundraiserRecord>> GetCompanyFundraisers(CancellationToken cancel = default);
    Task<List<CompanyPledgeRecord>> GetCompanyPledges(CancellationToken cancel = default);
    Task SetCompanyFundraiser(string companyId, CompanyFundraiserRecord? fundraiser, IReadOnlyList<CompanyPledgeRecord> pledges);
}

public sealed partial class ServerDbManager
{
    public Task EnsureCompanyExtraTables()
    {
        DbWriteOpsMetric.Inc();
        return RunDbCommand(() => _db.EnsureCompanyExtraTables());
    }

    public Task<Dictionary<string, long>> GetCompanyJobDeadlines(CancellationToken cancel = default)
    {
        DbReadOpsMetric.Inc();
        return RunDbCommand(() => _db.GetCompanyJobDeadlines(cancel));
    }

    public Task SetCompanyJobDeadline(string jobId, long? deadlineUnix)
    {
        DbWriteOpsMetric.Inc();
        return RunDbCommand(() => _db.SetCompanyJobDeadline(jobId, deadlineUnix));
    }

    public Task<List<CompanyJobStatsRecord>> GetCompanyJobStats(CancellationToken cancel = default)
    {
        DbReadOpsMetric.Inc();
        return RunDbCommand(() => _db.GetCompanyJobStats(cancel));
    }

    public Task SetCompanyJobStats(CompanyJobStatsRecord stats)
    {
        DbWriteOpsMetric.Inc();
        return RunDbCommand(() => _db.SetCompanyJobStats(stats));
    }

    public Task<List<CompanyFundraiserRecord>> GetCompanyFundraisers(CancellationToken cancel = default)
    {
        DbReadOpsMetric.Inc();
        return RunDbCommand(() => _db.GetCompanyFundraisers(cancel));
    }

    public Task<List<CompanyPledgeRecord>> GetCompanyPledges(CancellationToken cancel = default)
    {
        DbReadOpsMetric.Inc();
        return RunDbCommand(() => _db.GetCompanyPledges(cancel));
    }

    public Task SetCompanyFundraiser(string companyId, CompanyFundraiserRecord? fundraiser, IReadOnlyList<CompanyPledgeRecord> pledges)
    {
        DbWriteOpsMetric.Inc();
        return RunDbCommand(() => _db.SetCompanyFundraiser(companyId, fundraiser, pledges));
    }
}
