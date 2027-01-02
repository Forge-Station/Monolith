using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Text.Json;
using Robust.Shared.ContentPack;
using Robust.Shared.Network;
using Robust.Shared.Utility;

namespace Content.Server._Forge.Shipyard.Hangar;

/// <summary>
/// Company hangars, next to the account ones:
/// <c>/forge_hangar/companies/&lt;company&gt;/index.json</c> and <c>&lt;vessel id&gt;.yml</c> beside it.
/// A retrieved company vessel is backed up under the retrieving player's ckey, the same as an account vessel.
/// </summary>
public sealed partial class ShuttleHangarStorageSystem
{
    // Spelled out instead of built from Root: static fields of the other partial file may not be set yet.
    private static readonly ResPath CompaniesDir = new("/forge_hangar/companies");

    private readonly Dictionary<string, List<HangarVesselEntry>> _companyCache = new();

    /// <summary>Companies whose index could not be read; never written, so a damaged file survives.</summary>
    private readonly HashSet<string> _companyReadFailures = new();

    public IReadOnlyList<HangarVesselEntry> GetCompanyVessels(string company)
    {
        return LoadCompany(company);
    }

    public bool TryStoreCompany(string company, HangarVesselEntry entry, string gridYaml)
    {
        var vessels = LoadCompany(company);
        if (_companyReadFailures.Contains(company))
        {
            Log.Error($"Refused to store hangar vessel {entry.Id} of company {company}: the company index could not be read earlier and is read-only.");
            return false;
        }

        var folder = CompaniesDir / company;
        var gridPath = GridPath(folder, entry.Id);
        try
        {
            _resources.UserData.CreateDir(folder);
            using var writer = _resources.UserData.OpenWriteText(gridPath);
            writer.Write(gridYaml);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Log.Error($"Failed to write company hangar grid {gridPath}: {e}");
            DeleteFile(gridPath);
            return false;
        }

        vessels.Add(entry);
        if (WriteCompanyIndex(company, vessels))
            return true;

        vessels.Remove(entry);
        DeleteFile(gridPath);
        return false;
    }

    public bool TryReadCompanyGrid(string company, Guid vesselId, [NotNullWhen(true)] out string? gridYaml)
    {
        gridYaml = null;
        var path = GridPath(CompaniesDir / company, vesselId);
        try
        {
            if (!_resources.UserData.Exists(path))
            {
                Log.Warning($"Company hangar grid {path} is listed in the index but the file is missing.");
                return false;
            }

            using var reader = _resources.UserData.OpenText(path);
            gridYaml = reader.ReadToEnd();
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Log.Error($"Failed to read company hangar grid {path}: {e}");
            return false;
        }
    }

    public bool RemoveCompany(string company, Guid vesselId, NetUserId retrievedBy = default)
    {
        var vessels = LoadCompany(company);
        if (_companyReadFailures.Contains(company))
            return false;

        var index = vessels.FindIndex(vessel => vessel.Id == vesselId);
        if (index < 0)
            return false;

        var entry = vessels[index];
        var folder = retrievedBy.UserId != Guid.Empty
            ? BackupFolder(retrievedBy)
            : BackupsDir / "companies" / company;
        BackupVessel(folder, retrievedBy, company, entry, TryReadCompanyGrid(company, vesselId, out var yaml) ? yaml : null);

        vessels.RemoveAt(index);
        if (!WriteCompanyIndex(company, vessels))
        {
            vessels.Insert(index, entry);
            return false;
        }

        DeleteFile(GridPath(CompaniesDir / company, vesselId));
        return true;
    }

    private List<HangarVesselEntry> LoadCompany(string company)
    {
        if (_companyCache.TryGetValue(company, out var cached))
            return cached;

        var vessels = new List<HangarVesselEntry>();
        var path = CompaniesDir / company / "index.json";
        try
        {
            if (_resources.UserData.Exists(path))
            {
                using var stream = _resources.UserData.OpenRead(path);
                if (stream.Length > MaxIndexSize)
                    throw new IOException("Hangar index exceeds its size limit.");

                var document = JsonSerializer.Deserialize<IndexDocument>(stream);
                if (document is not { Version: IndexVersion, Vessels: not null })
                    throw new IOException("Unsupported hangar index document.");

                vessels = document.Vessels;
            }
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            Log.Error($"Failed to read company hangar index {path}, it is read-only until fixed: {e}");
            _companyReadFailures.Add(company);
            vessels = new List<HangarVesselEntry>();
        }

        _companyCache[company] = vessels;
        return vessels;
    }

    private bool WriteCompanyIndex(string company, List<HangarVesselEntry> vessels)
    {
        var folder = CompaniesDir / company;
        var path = folder / "index.json";
        var temp = folder / "index.json.tmp";
        try
        {
            _resources.UserData.CreateDir(folder);
            using (var stream = _resources.UserData.Open(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, new IndexDocument { UserName = company, Vessels = vessels });
            }

            DeleteFile(path);
            _resources.UserData.Rename(temp, path);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Log.Error($"Failed to write company hangar index {path}: {e}");
            DeleteFile(temp);
            return false;
        }
    }
}
