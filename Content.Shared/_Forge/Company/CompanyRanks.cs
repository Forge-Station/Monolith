using System.Linq;
using Content.Shared.Roles;
using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Company;

public static class CompanyRanks
{
    /// <summary>
    /// The id of the role that stands for a rank. It is fixed, so renaming the role keeps its jobs
    /// and nothing extra has to be stored.
    /// </summary>
    public static Guid RoleId(string rankId)
    {
        var bytes = new byte[16];
        var low = Hash(rankId, 14695981039346656037UL);
        var high = Hash(rankId, 1099511628211UL);
        for (var i = 0; i < 8; i++)
        {
            bytes[i] = (byte) (low >> (i * 8));
            bytes[i + 8] = (byte) (high >> (i * 8));
        }

        return new Guid(bytes);
    }

    public static bool TryGetRank(IPrototypeManager prototypes, Guid? roleId, out CompanyRankPrototype? rank)
    {
        rank = roleId == null
            ? null
            : prototypes.EnumeratePrototypes<CompanyRankPrototype>()
                .FirstOrDefault(r => !r.Entry && RoleId(r.ID) == roleId);
        return rank != null;
    }

    public static bool HasRanks(IPrototypeManager prototypes, string company)
    {
        return prototypes.EnumeratePrototypes<CompanyRankPrototype>().Any(r => r.Company.Id == company);
    }

    /// <summary>The company whose ranks hand out this job, or null if ranks do not cover it.</summary>
    public static string? JobCompany(IPrototypeManager prototypes, ProtoId<JobPrototype> job)
    {
        foreach (var rank in prototypes.EnumeratePrototypes<CompanyRankPrototype>())
        {
            if (rank.Jobs.Contains(job))
                return rank.Company.Id;
        }

        return null;
    }

    public static bool IsEntryJob(IPrototypeManager prototypes, ProtoId<JobPrototype> job)
    {
        return prototypes.EnumeratePrototypes<CompanyRankPrototype>().Any(r => r.Entry && r.Jobs.Contains(job));
    }

    /// <summary>
    /// Whether a character may take a job that ranks cover.
    /// <paramref name="company"/> is null or "None" for a character in no company.
    /// </summary>
    public static CompanyRankDenial Check(
        IPrototypeManager prototypes,
        ProtoId<JobPrototype> job,
        string? company,
        bool owner,
        Guid? roleId)
    {
        if (JobCompany(prototypes, job) is not { } jobCompany)
            return CompanyRankDenial.None;

        if (string.IsNullOrEmpty(company) || company == "None")
            return IsEntryJob(prototypes, job) ? CompanyRankDenial.None : CompanyRankDenial.NoRank;

        if (company != jobCompany)
        {
            // A private company does not close the entry jobs, only another company with ranks does.
            if (HasRanks(prototypes, company))
                return CompanyRankDenial.OtherCompany;

            return IsEntryJob(prototypes, job) ? CompanyRankDenial.None : CompanyRankDenial.NoRank;
        }

        foreach (var rank in prototypes.EnumeratePrototypes<CompanyRankPrototype>())
        {
            if (rank.Company.Id == company &&
                (owner || rank.Entry || RoleId(rank.ID) == roleId) &&
                rank.Jobs.Contains(job))
            {
                return CompanyRankDenial.None;
            }
        }

        return CompanyRankDenial.NoRank;
    }

    private static ulong Hash(string value, ulong seed)
    {
        var hash = seed;
        foreach (var c in value)
        {
            hash ^= c;
            hash *= 1099511628211UL;
        }

        return hash;
    }
}

public enum CompanyRankDenial : byte
{
    None,
    NoRank,
    OtherCompany,
}
