namespace Content.Server.Database;

/// <summary>When a war between two companies was declared. The pair is stored in ordinal order.</summary>
public sealed class CompanyWarStartRecord
{
    public string CompanyA = string.Empty;
    public string CompanyB = string.Empty;
    public long StartedUnix;
}
