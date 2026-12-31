using System.Data;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Content.Server.Database;

public sealed class CompanyJobStatsRecord
{
    public string CompanyId = string.Empty;
    public int Completed;
    public int Abandoned;
    public int Expired;
}

public sealed class CompanyFundraiserRecord
{
    public string CompanyId = string.Empty;
    public string ProjectId = string.Empty;
    public long Pool;
}

public sealed class CompanyPledgeRecord
{
    public string CompanyId = string.Empty;
    public Guid UserId;
    public string Name = string.Empty;
    public long Amount;
}

// Forge: job deadlines, job reliability and goal fundraisers. Plain tables made on demand, like the other company ones.
public abstract partial class ServerDbBase
{
    private static bool _companyExtrasReady;

    private static async Task EnsureCompanyExtras(DbGuard db)
    {
        if (_companyExtrasReady)
            return;

        await db.DbContext.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS company_job_deadlines (
                job_id TEXT PRIMARY KEY NOT NULL,
                deadline_unix BIGINT NOT NULL
            )
            """);
        await db.DbContext.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS company_job_stats (
                company_id TEXT PRIMARY KEY NOT NULL,
                completed INTEGER NOT NULL DEFAULT 0,
                abandoned INTEGER NOT NULL DEFAULT 0,
                expired INTEGER NOT NULL DEFAULT 0
            )
            """);
        await db.DbContext.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS company_fundraisers (
                company_id TEXT PRIMARY KEY NOT NULL,
                project_id TEXT NOT NULL,
                pool BIGINT NOT NULL DEFAULT 0
            )
            """);
        await db.DbContext.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS company_fundraiser_pledges (
                company_id TEXT NOT NULL,
                user_id TEXT NOT NULL,
                name TEXT NOT NULL,
                amount BIGINT NOT NULL,
                PRIMARY KEY (company_id, user_id)
            )
            """);
        await db.DbContext.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS company_public_texts (
                company_id TEXT PRIMARY KEY NOT NULL,
                text TEXT NOT NULL
            )
            """);
        await db.DbContext.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS company_seeded_relations (
                seed_id TEXT PRIMARY KEY NOT NULL
            )
            """);
        _companyExtrasReady = true;
    }

    public async Task<Dictionary<string, string>> GetCompanyPublicTexts(CancellationToken cancel = default)
    {
        await using var db = await GetDb(cancel);
        var conn = await OpenExtras(db, cancel);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT company_id, text FROM company_public_texts";

        var result = new Dictionary<string, string>();
        await using var reader = await cmd.ExecuteReaderAsync(cancel);
        while (await reader.ReadAsync(cancel))
            result[reader.GetString(0)] = reader.GetString(1);
        return result;
    }

    public async Task SetCompanyPublicText(string companyId, string text)
    {
        await using var db = await GetDb();
        var conn = await OpenExtras(db);
        await using var cmd = conn.CreateCommand();
        if (string.IsNullOrEmpty(text))
        {
            cmd.CommandText = "DELETE FROM company_public_texts WHERE company_id = @id";
        }
        else
        {
            cmd.CommandText = """
                INSERT INTO company_public_texts (company_id, text) VALUES (@id, @text)
                ON CONFLICT (company_id) DO UPDATE SET text = EXCLUDED.text
                """;
            AddParam(cmd, "@text", text);
        }

        AddParam(cmd, "@id", companyId);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<HashSet<string>> GetCompanySeededRelations(CancellationToken cancel = default)
    {
        await using var db = await GetDb(cancel);
        var conn = await OpenExtras(db, cancel);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT seed_id FROM company_seeded_relations";

        var result = new HashSet<string>();
        await using var reader = await cmd.ExecuteReaderAsync(cancel);
        while (await reader.ReadAsync(cancel))
            result.Add(reader.GetString(0));
        return result;
    }

    public async Task AddCompanySeededRelation(string seedId)
    {
        await using var db = await GetDb();
        var conn = await OpenExtras(db);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO company_seeded_relations (seed_id) VALUES (@id) ON CONFLICT (seed_id) DO NOTHING";
        AddParam(cmd, "@id", seedId);
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task<DbConnection> OpenExtras(DbGuard db, CancellationToken cancel = default)
    {
        await EnsureCompanyExtras(db);
        var conn = db.DbContext.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
            await conn.OpenAsync(cancel);
        return conn;
    }

    public async Task EnsureCompanyExtraTables()
    {
        await using var db = await GetDb();
        await EnsureCompanyExtras(db);
    }

    public async Task<Dictionary<string, long>> GetCompanyJobDeadlines(CancellationToken cancel = default)
    {
        await using var db = await GetDb(cancel);
        var conn = await OpenExtras(db, cancel);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT job_id, deadline_unix FROM company_job_deadlines";

        var result = new Dictionary<string, long>();
        await using var reader = await cmd.ExecuteReaderAsync(cancel);
        while (await reader.ReadAsync(cancel))
            result[reader.GetString(0)] = Convert.ToInt64(reader.GetValue(1));
        return result;
    }

    public async Task SetCompanyJobDeadline(string jobId, long? deadlineUnix)
    {
        await using var db = await GetDb();
        var conn = await OpenExtras(db);
        await using var cmd = conn.CreateCommand();
        if (deadlineUnix is { } unix)
        {
            cmd.CommandText = """
                INSERT INTO company_job_deadlines (job_id, deadline_unix) VALUES (@id, @unix)
                ON CONFLICT (job_id) DO UPDATE SET deadline_unix = EXCLUDED.deadline_unix
                """;
            AddParam(cmd, "@unix", unix);
        }
        else
        {
            cmd.CommandText = "DELETE FROM company_job_deadlines WHERE job_id = @id";
        }

        AddParam(cmd, "@id", jobId);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<List<CompanyJobStatsRecord>> GetCompanyJobStats(CancellationToken cancel = default)
    {
        await using var db = await GetDb(cancel);
        var conn = await OpenExtras(db, cancel);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT company_id, completed, abandoned, expired FROM company_job_stats";

        var list = new List<CompanyJobStatsRecord>();
        await using var reader = await cmd.ExecuteReaderAsync(cancel);
        while (await reader.ReadAsync(cancel))
        {
            list.Add(new CompanyJobStatsRecord
            {
                CompanyId = reader.GetString(0),
                Completed = Convert.ToInt32(reader.GetValue(1)),
                Abandoned = Convert.ToInt32(reader.GetValue(2)),
                Expired = Convert.ToInt32(reader.GetValue(3)),
            });
        }

        return list;
    }

    public async Task SetCompanyJobStats(CompanyJobStatsRecord stats)
    {
        await using var db = await GetDb();
        var conn = await OpenExtras(db);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO company_job_stats (company_id, completed, abandoned, expired)
            VALUES (@id, @completed, @abandoned, @expired)
            ON CONFLICT (company_id) DO UPDATE SET
                completed = EXCLUDED.completed,
                abandoned = EXCLUDED.abandoned,
                expired = EXCLUDED.expired
            """;
        AddParam(cmd, "@id", stats.CompanyId);
        AddParam(cmd, "@completed", stats.Completed);
        AddParam(cmd, "@abandoned", stats.Abandoned);
        AddParam(cmd, "@expired", stats.Expired);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<List<CompanyFundraiserRecord>> GetCompanyFundraisers(CancellationToken cancel = default)
    {
        await using var db = await GetDb(cancel);
        var conn = await OpenExtras(db, cancel);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT company_id, project_id, pool FROM company_fundraisers";

        var list = new List<CompanyFundraiserRecord>();
        await using var reader = await cmd.ExecuteReaderAsync(cancel);
        while (await reader.ReadAsync(cancel))
        {
            list.Add(new CompanyFundraiserRecord
            {
                CompanyId = reader.GetString(0),
                ProjectId = reader.GetString(1),
                Pool = Convert.ToInt64(reader.GetValue(2)),
            });
        }

        return list;
    }

    public async Task<List<CompanyPledgeRecord>> GetCompanyPledges(CancellationToken cancel = default)
    {
        await using var db = await GetDb(cancel);
        var conn = await OpenExtras(db, cancel);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT company_id, user_id, name, amount FROM company_fundraiser_pledges";

        var list = new List<CompanyPledgeRecord>();
        await using var reader = await cmd.ExecuteReaderAsync(cancel);
        while (await reader.ReadAsync(cancel))
        {
            if (!Guid.TryParse(reader.GetString(1), out var user))
                continue;

            list.Add(new CompanyPledgeRecord
            {
                CompanyId = reader.GetString(0),
                UserId = user,
                Name = reader.GetString(2),
                Amount = Convert.ToInt64(reader.GetValue(3)),
            });
        }

        return list;
    }

    /// <summary>Saves a fundraiser and its pledges, or removes both when <paramref name="fundraiser"/> is null.</summary>
    public async Task SetCompanyFundraiser(string companyId, CompanyFundraiserRecord? fundraiser, IReadOnlyList<CompanyPledgeRecord> pledges)
    {
        await using var db = await GetDb();
        var conn = await OpenExtras(db);
        await using var tx = await conn.BeginTransactionAsync();

        await using (var clear = conn.CreateCommand())
        {
            clear.Transaction = tx;
            clear.CommandText = "DELETE FROM company_fundraiser_pledges WHERE company_id = @id";
            AddParam(clear, "@id", companyId);
            await clear.ExecuteNonQueryAsync();
        }

        await using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            if (fundraiser == null)
            {
                cmd.CommandText = "DELETE FROM company_fundraisers WHERE company_id = @id";
            }
            else
            {
                cmd.CommandText = """
                    INSERT INTO company_fundraisers (company_id, project_id, pool) VALUES (@id, @project, @pool)
                    ON CONFLICT (company_id) DO UPDATE SET project_id = EXCLUDED.project_id, pool = EXCLUDED.pool
                    """;
                AddParam(cmd, "@project", fundraiser.ProjectId);
                AddParam(cmd, "@pool", fundraiser.Pool);
            }

            AddParam(cmd, "@id", companyId);
            await cmd.ExecuteNonQueryAsync();
        }

        if (fundraiser != null)
        {
            foreach (var pledge in pledges)
            {
                await using var add = conn.CreateCommand();
                add.Transaction = tx;
                add.CommandText = """
                    INSERT INTO company_fundraiser_pledges (company_id, user_id, name, amount)
                    VALUES (@id, @user, @name, @amount)
                    """;
                AddParam(add, "@id", companyId);
                AddParam(add, "@user", pledge.UserId.ToString());
                AddParam(add, "@name", pledge.Name);
                AddParam(add, "@amount", pledge.Amount);
                await add.ExecuteNonQueryAsync();
            }
        }

        await tx.CommitAsync();
    }
}
