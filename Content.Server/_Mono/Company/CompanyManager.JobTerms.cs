using System.Linq;
using System.Threading.Tasks;
using Content.Server.Database;
using Content.Shared._Forge.Company;
using Content.Shared._Mono.Company;
using Robust.Shared.Prototypes;

namespace Content.Server._Mono.Company;

/// <summary>
/// Deadlines on taken jobs and each company's record as a job taker: done, dropped and let run out.
/// </summary>
public sealed partial class CompanyManager
{
    private readonly Dictionary<string, DateTime> _jobDeadlines = new();
    private readonly Dictionary<string, CompanyJobStatsRecord> _jobStats = new();

    /// <summary>What a company did with the jobs it took.</summary>
    public (int Done, int Failed) GetJobRecord(string companyId)
    {
        return _jobStats.TryGetValue(companyId, out var stats)
            ? (stats.Completed, stats.Abandoned + stats.Expired)
            : (0, 0);
    }

    public DateTime? GetJobDeadline(string jobId)
    {
        return _jobDeadlines.TryGetValue(jobId, out var deadline) ? deadline : null;
    }

    private async Task SetJobDeadline(string jobId, DateTime? deadline)
    {
        if (deadline is { } at)
            _jobDeadlines[jobId] = at;
        else
            _jobDeadlines.Remove(jobId);

        await _db.SetCompanyJobDeadline(jobId, deadline == null ? null : new DateTimeOffset(deadline.Value).ToUnixTimeSeconds());
    }

    private async Task CountJob(string companyId, bool completed = false, bool abandoned = false, bool expired = false)
    {
        if (!_jobStats.TryGetValue(companyId, out var stats))
            _jobStats[companyId] = stats = new CompanyJobStatsRecord { CompanyId = companyId };

        if (completed)
            stats.Completed++;
        if (abandoned)
            stats.Abandoned++;
        if (expired)
            stats.Expired++;

        await _db.SetCompanyJobStats(stats);
    }

    /// <summary>
    /// Puts every taken job whose time ran out back on the board. A job already reported done waits for the poster
    /// and does not run out.
    /// </summary>
    /// <returns>The poster and the taker of each job that ran out.</returns>
    public async Task<List<(string PosterId, string TakerId)>> ExpireJobs()
    {
        var expired = new List<(string, string)>();
        var now = DateTime.UtcNow;
        if (!_jobDeadlines.Values.Any(deadline => deadline <= now))
            return expired;

        await _jobGate.WaitAsync();
        try
        {
            foreach (var job in _jobs)
            {
                if (job.TakerId is not { } taker || job.Status != JobWorking)
                    continue;
                if (!_jobDeadlines.TryGetValue(job.Id, out var deadline) || deadline > now)
                    continue;

                job.TakerId = null;
                job.Status = JobWorking;
                await _db.UpsertCompanyJob(job);
                await SetJobDeadline(job.Id, null);
                await CountJob(taker, expired: true);
                await AddLog(taker, CompanyLogType.ContractPosted, $"Ran out of time on job {job.Id} from {job.PosterId}", null);
                await AddLog(job.PosterId, CompanyLogType.ContractPosted, $"Job {job.Id} ran out of time and is open again", null);
                expired.Add((job.PosterId, taker));
            }

            // Deadlines of jobs that are gone or no longer taken.
            foreach (var id in _jobDeadlines.Keys.ToList())
            {
                var job = _jobs.Find(j => j.Id == id);
                if (job?.TakerId == null)
                    await SetJobDeadline(id, null);
            }
        }
        finally
        {
            _jobGate.Release();
        }

        return expired;
    }

    private async Task LoadJobTerms()
    {
        _jobDeadlines.Clear();
        foreach (var (id, unix) in await _db.GetCompanyJobDeadlines())
            _jobDeadlines[id] = DateTimeOffset.FromUnixTimeSeconds(unix).UtcDateTime;

        _jobStats.Clear();
        foreach (var stats in await _db.GetCompanyJobStats())
            _jobStats[stats.CompanyId] = stats;

        // Jobs taken before deadlines existed get a full term from now.
        foreach (var job in _jobs)
        {
            if (job.TakerId != null && !_jobDeadlines.ContainsKey(job.Id))
                await SetJobDeadline(job.Id, DateTime.UtcNow + TimeSpan.FromMinutes(CompanyOrgLimits.JobDeadlineMinutes));
        }
    }
}
