using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Content.Server.Database;
using Content.Shared._Forge.Company;
using Content.Shared._Mono.Company;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;

namespace Content.Server._Mono.Company;

public sealed partial class CompanyManager
{
    private readonly List<CompanyJobRecord> _jobs = new();
    private readonly SemaphoreSlim _jobGate = new(1, 1);

    private const int JobWorking = 0;
    private const int JobReported = 1;
    private const int JobApproved = 2;

    public IReadOnlyList<CompanyJobData> VisibleJobs(string companyId)
    {
        var list = new List<CompanyJobData>();
        foreach (var job in _jobs)
        {
            var takenByUs = job.TakerId == companyId;
            // The poster keeps seeing its job after someone else takes it.
            if (job.TakerId != null && !takenByUs && job.PosterId != companyId)
                continue;

            list.Add(ToData(job, companyId));
        }

        return list;
    }

    public async Task<string?> TryPostCreditJob(ProtoId<CompanyPrototype> company, string? description, int amount, NetUserId actor)
    {
        description = CleanJobDescription(description);
        if (description == null)
            return "company-job-desc";
        if (amount < CompanyOrgLimits.MinJobCredit || amount > CompanyOrgLimits.MaxBankTransaction)
            return "company-job-amount";

        await _jobGate.WaitAsync();
        try
        {
            if (OpenJobCount(company) >= CompanyOrgLimits.MaxOpenJobsPerCompany)
                return "company-job-limit";
            if (!await TryWithdrawBank(company, amount, actor))
                return "company-job-funds";

            var job = new CompanyJobRecord
            {
                Id = Guid.NewGuid().ToString("N"),
                PosterId = company.Id,
                Description = description,
                RewardKind = CompanyJobReward.Credits,
                RewardAmount = amount,
            };
            _jobs.Add(job);
            await _db.UpsertCompanyJob(job);
            await AddLog(company, CompanyLogType.ContractPosted, $"Posted credit job {amount}: {description}", actor);
            return null;
        }
        finally
        {
            _jobGate.Release();
        }
    }

    public async Task<string?> TryPostItemJob(
        ProtoId<CompanyPrototype> company,
        string? description,
        string protoId,
        int count,
        NetUserId actor)
    {
        description = CleanJobDescription(description);
        if (description == null)
            return "company-job-desc";
        if (string.IsNullOrWhiteSpace(protoId) || count < 1 || count > CompanyOrgLimits.MaxJobItemCount)
            return "company-job-item";

        await _jobGate.WaitAsync();
        try
        {
            if (OpenJobCount(company) >= CompanyOrgLimits.MaxOpenJobsPerCompany)
                return "company-job-limit";

            var job = new CompanyJobRecord
            {
                Id = Guid.NewGuid().ToString("N"),
                PosterId = company.Id,
                Description = description,
                RewardKind = CompanyJobReward.Items,
                RewardAmount = count,
                RewardProto = protoId,
            };
            _jobs.Add(job);
            await _db.UpsertCompanyJob(job);
            await AddLog(company, CompanyLogType.ContractPosted, $"Posted item job {protoId} x{count}: {description}", actor);
            return null;
        }
        finally
        {
            _jobGate.Release();
        }
    }

    public async Task<string?> TryAcceptJob(ProtoId<CompanyPrototype> company, string? jobId, NetUserId actor)
    {
        if (string.IsNullOrWhiteSpace(jobId))
            return "company-job-gone";

        await _jobGate.WaitAsync();
        try
        {
            var job = FindJob(jobId);
            if (job == null || job.TakerId != null)
                return "company-job-gone";
            if (job.PosterId == company.Id)
                return "company-job-own";
            if (_jobs.Any(other => other.TakerId == company.Id))
                return "company-job-busy";

            job.TakerId = company.Id;
            job.Status = JobWorking;
            await _db.UpsertCompanyJob(job);
            await SetJobDeadline(job.Id, DateTime.UtcNow + TimeSpan.FromMinutes(CompanyOrgLimits.JobDeadlineMinutes));
            await AddLog(company, CompanyLogType.ContractPosted, $"Accepted job {job.Id} from {job.PosterId}", actor);
            return null;
        }
        finally
        {
            _jobGate.Release();
        }
    }

    public async Task<string?> TryAbandonJob(ProtoId<CompanyPrototype> company, NetUserId actor)
    {
        await _jobGate.WaitAsync();
        try
        {
            var job = _jobs.FirstOrDefault(other => other.TakerId == company.Id);
            if (job == null)
                return "company-job-gone";

            job.TakerId = null;
            job.Status = JobWorking;
            await _db.UpsertCompanyJob(job);
            await SetJobDeadline(job.Id, null);
            await CountJob(company.Id, abandoned: true);
            await AddLog(company, CompanyLogType.ContractPosted, $"Abandoned job {job.Id}", actor);
            return null;
        }
        finally
        {
            _jobGate.Release();
        }
    }

    /// <summary>
    /// Cancels an open job posted by this company and returns it so an item reward can be spawned back.
    /// </summary>
    public async Task<(string? Error, CompanyJobRecord? Refund)> TryCancelJob(
        ProtoId<CompanyPrototype> company,
        string? jobId,
        NetUserId actor)
    {
        if (string.IsNullOrWhiteSpace(jobId))
            return ("company-job-gone", null);

        await _jobGate.WaitAsync();
        try
        {
            var job = FindJob(jobId);
            if (job == null || job.PosterId != company.Id)
                return ("company-job-gone", null);
            if (job.TakerId != null)
                return ("company-job-already", null);

            _jobs.Remove(job);
            await _db.DeleteCompanyJob(job.Id);
            if (job.RewardKind == CompanyJobReward.Credits && job.RewardAmount > 0)
                await TryDepositBank(company, job.RewardAmount, actor);

            await AddLog(company, CompanyLogType.ContractPosted, $"Cancelled job {job.Id}", actor);
            return (null, job.RewardKind == CompanyJobReward.Items ? job : null);
        }
        finally
        {
            _jobGate.Release();
        }
    }

    /// <summary>The taker says the job is done. The poster has to confirm it.</summary>
    public async Task<string?> TryReportJob(ProtoId<CompanyPrototype> company, NetUserId actor)
    {
        await _jobGate.WaitAsync();
        try
        {
            var job = _jobs.FirstOrDefault(other => other.TakerId == company.Id);
            if (job == null)
                return "company-job-gone";
            if (job.Status != JobWorking)
                return "company-job-already-reported";

            job.Status = JobReported;
            await _db.UpsertCompanyJob(job);
            await AddLog(company, CompanyLogType.ContractPosted, $"Reported job {job.Id} as done", actor);
            return null;
        }
        finally
        {
            _jobGate.Release();
        }
    }

    /// <summary>Returns the taker so the caller can tell it.</summary>
    public async Task<(string? Error, string? TakerId)> TryApproveJob(ProtoId<CompanyPrototype> company, string? jobId, NetUserId actor)
    {
        if (string.IsNullOrWhiteSpace(jobId))
            return ("company-job-gone", null);

        await _jobGate.WaitAsync();
        try
        {
            var job = FindJob(jobId);
            if (job == null || job.PosterId != company.Id || job.TakerId == null)
                return ("company-job-gone", null);
            if (job.Status != JobReported)
                return ("company-job-not-reported", null);

            job.Status = JobApproved;
            await _db.UpsertCompanyJob(job);
            await AddLog(company, CompanyLogType.ContractPosted, $"Confirmed job {job.Id} for {job.TakerId}", actor);
            return (null, job.TakerId);
        }
        finally
        {
            _jobGate.Release();
        }
    }

    public async Task<(string? Error, string? TakerId)> TryRejectJob(ProtoId<CompanyPrototype> company, string? jobId, NetUserId actor)
    {
        if (string.IsNullOrWhiteSpace(jobId))
            return ("company-job-gone", null);

        await _jobGate.WaitAsync();
        try
        {
            var job = FindJob(jobId);
            if (job == null || job.PosterId != company.Id || job.TakerId == null)
                return ("company-job-gone", null);
            if (job.Status != JobReported)
                return ("company-job-not-reported", null);

            job.Status = JobWorking;
            await _db.UpsertCompanyJob(job);
            // A rejection late in the term must not run the taker out of time on the spot.
            var grace = DateTime.UtcNow + TimeSpan.FromMinutes(CompanyOrgLimits.JobRejectGraceMinutes);
            if (GetJobDeadline(job.Id) is not { } deadline || deadline < grace)
                await SetJobDeadline(job.Id, grace);
            await AddLog(company, CompanyLogType.ContractPosted, $"Rejected the report for job {job.Id}", actor);
            return (null, job.TakerId);
        }
        finally
        {
            _jobGate.Release();
        }
    }

    /// <summary>
    /// Removes the job this company has taken, if the poster confirmed it. The caller pays the reward.
    /// </summary>
    public async Task<CompanyJobRecord?> TryFinishJob(ProtoId<CompanyPrototype> company, NetUserId actor)
    {
        await _jobGate.WaitAsync();
        try
        {
            var job = _jobs.FirstOrDefault(other => other.TakerId == company.Id);
            if (job == null || job.Status != JobApproved)
                return null;

            _jobs.Remove(job);
            await _db.DeleteCompanyJob(job.Id);
            await SetJobDeadline(job.Id, null);
            await CountJob(company.Id, completed: true);
            await AddLog(company, CompanyLogType.ContractCompleted, $"Finished job {job.Id} from {job.PosterId}", actor);
            return job;
        }
        finally
        {
            _jobGate.Release();
        }
    }

    private async Task LoadJobs()
    {
        await _db.EnsureCompanyJobTable();
        _jobs.Clear();
        _jobs.AddRange(await _db.GetCompanyJobs());
    }

    /// <summary>The taken job of this company, if any, and whether it is reported / confirmed.</summary>
    public bool TryGetTakenJob(ProtoId<CompanyPrototype> company, out bool reported, out bool approved)
    {
        reported = false;
        approved = false;
        var job = _jobs.FirstOrDefault(other => other.TakerId == company.Id);
        if (job == null)
            return false;

        reported = job.Status == JobReported;
        approved = job.Status == JobApproved;
        return true;
    }

    private CompanyJobRecord? FindJob(string jobId)
    {
        return _jobs.FirstOrDefault(job => job.Id == jobId);
    }

    private int OpenJobCount(ProtoId<CompanyPrototype> company)
    {
        var count = 0;
        foreach (var job in _jobs)
        {
            if (job.PosterId == company.Id && job.TakerId == null)
                count++;
        }

        return count;
    }

    private static string? CleanJobDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
            return null;

        var text = description.Replace('\n', ' ').Replace('\r', ' ').Trim();
        if (text.Length > CompanyOrgLimits.MaxJobDescriptionLength)
            text = text[..CompanyOrgLimits.MaxJobDescriptionLength].Trim();

        return text.Length == 0 ? null : text;
    }

    private CompanyJobData ToData(CompanyJobRecord job, string companyId)
    {
        var name = _proto.TryIndex<CompanyPrototype>(job.PosterId, out var proto) ? proto.Name : job.PosterId;
        var takerName = string.Empty;
        if (job.TakerId != null)
            takerName = _proto.TryIndex<CompanyPrototype>(job.TakerId, out var taker) ? taker.Name : job.TakerId;

        var (takerDone, takerFailed) = job.TakerId != null ? GetJobRecord(job.TakerId) : (0, 0);
        var (posterDone, posterFailed) = GetJobRecord(job.PosterId);
        return new CompanyJobData
        {
            Id = job.Id,
            TakerId = job.TakerId,
            DeadlineUnix = job.TakerId != null && GetJobDeadline(job.Id) is { } deadline
                ? new DateTimeOffset(deadline).ToUnixTimeSeconds()
                : 0,
            TakerDone = takerDone,
            TakerFailed = takerFailed,
            PosterDone = posterDone,
            PosterFailed = posterFailed,
            PosterId = job.PosterId,
            PosterName = name,
            Description = job.Description,
            RewardKind = job.RewardKind,
            RewardAmount = job.RewardAmount,
            RewardProto = job.RewardProto,
            Ours = job.PosterId == companyId,
            TakenByUs = job.TakerId == companyId,
            TakerName = takerName,
            TakenByOther = job.TakerId != null && job.TakerId != companyId,
            Reported = job.Status == JobReported,
            Approved = job.Status == JobApproved,
        };
    }
}
