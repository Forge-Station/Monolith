namespace Content.Server.Database;

public sealed class CompanyVaultRecord
{
    /// <summary>Number of slots. The column is still called grid_width from when the safe was a grid.</summary>
    public int Width = Content.Shared._Forge.Company.CompanyOrgLimits.VaultSlots;

    /// <summary>Unused since the safe became a list; always written as 1.</summary>
    public int Height = 1;

    public List<string> Items = new();
}
