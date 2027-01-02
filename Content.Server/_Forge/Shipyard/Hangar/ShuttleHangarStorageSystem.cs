using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Text.Json;
using Robust.Shared.ContentPack;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Utility;

namespace Content.Server._Forge.Shipyard.Hangar;

/// <summary>
/// A vessel stored in a player's account hangar. The grid itself lives in its own YAML file.
/// </summary>
public sealed class HangarVesselEntry
{
    public Guid Id { get; set; }

    /// <summary>Full deed name (name + suffix) at the moment of storing.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Vessel prototype the hull was built from, if known.</summary>
    public string? VesselPrototypeId { get; set; }

    /// <summary>Character that stored the vessel. Informational only: the hangar is per account.</summary>
    public string CharacterName { get; set; } = string.Empty;

    public DateTime StoredAt { get; set; }

    // Deed fields that change how the ship is sold, so a hangar round trip cannot launder a voucher ship.
    public bool PurchasedWithVoucher { get; set; }
    public string? PurchaseVoucherUid { get; set; }
    public int SpawnAppraisalValue { get; set; }

    /// <summary>Who besides the deed holder was on the ship's allow list; listed again after retrieval.</summary>
    public List<HangarTrustedPerson> Trusted { get; set; } = new();

    /// <summary>The ship lock as it was stored; null on a ship without ship access, which keeps the default.</summary>
    public bool? Locked { get; set; }
}

/// <summary>A player's character a stored vessel remembers as allowed aboard.</summary>
public sealed class HangarTrustedPerson
{
    public Guid UserId { get; set; }
    public string CharacterName { get; set; } = string.Empty;

    /// <summary>The allow list entry's label and builder flag, restored with it.</summary>
    public string Label { get; set; } = string.Empty;
    public bool Builder { get; set; }

    /// <summary>Doors whose own card list had this person, by their position on the grid.</summary>
    public List<HangarDoorRef> Doors { get; set; } = new();
}

/// <summary>A door on a stored vessel; its position is the same after loading.</summary>
public sealed class HangarDoorRef
{
    public float X { get; set; }
    public float Y { get; set; }
}


/// <summary>
/// File-backed storage of account hangars in server user data. Each account has its own folder named after its
/// ckey, so the files are easy to find by hand:
/// <c>/forge_hangar/players/&lt;ckey&gt;/&lt;user id&gt;.json</c> indexes the account's vessels (the user id file
/// name is what identifies the account, so a later ckey change still finds the folder) and
/// <c>/forge_hangar/players/&lt;ckey&gt;/&lt;vessel id&gt;.yml</c> holds each serialized grid.
/// Files from the earlier flat layout (<c>players/&lt;user&gt;.json</c>, <c>vessels/&lt;id&gt;.yml</c>) move into
/// the account folder the first time the account is loaded.
/// When a vessel leaves the hangar its grid and index card are copied to
/// <c>/forge_hangar/backups/&lt;ckey&gt;/</c>, so a crash after retrieval still leaves a save to give back.
/// Each vessel keeps its two newest copies; older ones of that vessel are deleted.
/// All access is synchronous on the main thread, so there are no store/retrieve races.
/// </summary>
public sealed partial class ShuttleHangarStorageSystem : EntitySystem
{
    [Dependency] private IResourceManager _resources = default!;
    [Dependency] private ISharedPlayerManager _players = default!;

    private const int IndexVersion = 1;
    private const long MaxIndexSize = 256 * 1024;
    private const int BackupCopiesKept = 2;

    private static readonly ResPath Root = new("/forge_hangar");
    private static readonly ResPath PlayersDir = Root / "players";
    private static readonly ResPath BackupsDir = Root / "backups";
    private static readonly ResPath LegacyVesselsDir = Root / "vessels";

    private readonly Dictionary<NetUserId, List<HangarVesselEntry>> _cache = new();
    private readonly Dictionary<NetUserId, ResPath> _folders = new();

    /// <summary>
    /// Accounts whose index could not be read. They are never written, so a damaged file is not overwritten.
    /// </summary>
    private readonly HashSet<NetUserId> _readFailures = new();

    private sealed class IndexDocument
    {
        public int Version { get; set; } = IndexVersion;

        /// <summary>The ckey when the index was last written; for people reading the files, not for lookup.</summary>
        public string? UserName { get; set; }

        public List<HangarVesselEntry> Vessels { get; set; } = new();
    }

    /// <summary>The index card written beside a retrieved grid, enough to put the vessel back by hand.</summary>
    private sealed class BackupDocument
    {
        public DateTime RetrievedAt { get; set; }
        public Guid UserId { get; set; }
        public string? UserName { get; set; }
        public string? Company { get; set; }
        public HangarVesselEntry Vessel { get; set; } = new();
    }

    public IReadOnlyList<HangarVesselEntry> GetVessels(NetUserId user)
    {
        return GetOrLoad(user);
    }

    public bool TryGetVessel(NetUserId user, Guid vesselId, [NotNullWhen(true)] out HangarVesselEntry? entry)
    {
        entry = GetOrLoad(user).FirstOrDefault(vessel => vessel.Id == vesselId);
        return entry != null;
    }

    /// <summary>
    /// Writes the grid file, then adds the entry to the account index.
    /// Nothing is left behind if either step fails.
    /// </summary>
    public bool TryStore(NetUserId user, HangarVesselEntry entry, string gridYaml)
    {
        var vessels = GetOrLoad(user);
        if (_readFailures.Contains(user))
        {
            Log.Error($"Refused to store hangar vessel {entry.Id} of {user}: the account index could not be read earlier and is read-only.");
            return false;
        }

        var folder = Folder(user);
        var gridPath = GridPath(folder, entry.Id);
        try
        {
            _resources.UserData.CreateDir(folder);
            using (var writer = _resources.UserData.OpenWriteText(gridPath))
            {
                writer.Write(gridYaml);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Log.Error($"Failed to write hangar grid {gridPath}: {e}");
            DeleteFile(gridPath);
            return false;
        }

        vessels.Add(entry);
        if (WriteIndex(user, vessels))
            return true;

        vessels.Remove(entry);
        DeleteFile(gridPath);
        return false;
    }

    public bool TryReadGrid(NetUserId user, HangarVesselEntry entry, [NotNullWhen(true)] out string? gridYaml)
    {
        gridYaml = null;
        var path = GridPath(Folder(user), entry.Id);
        try
        {
            if (!_resources.UserData.Exists(path))
            {
                Log.Warning($"Hangar grid {path} of {user} is listed in the index but the file is missing.");
                return false;
            }

            using var reader = _resources.UserData.OpenText(path);
            gridYaml = reader.ReadToEnd();
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Log.Error($"Failed to read hangar grid {path}: {e}");
            return false;
        }
    }

    /// <summary>
    /// Drops a vessel from the account index and deletes its grid file.
    /// </summary>
    public bool Remove(NetUserId user, Guid vesselId)
    {
        var vessels = GetOrLoad(user);
        if (_readFailures.Contains(user))
            return false;

        var index = vessels.FindIndex(vessel => vessel.Id == vesselId);
        if (index < 0)
            return false;

        var entry = vessels[index];
        // Copy first: after the live file is gone a crash would leave nothing to give back.
        BackupVessel(BackupFolder(user), user, company: null, entry, TryReadGrid(user, entry, out var yaml) ? yaml : null);

        vessels.RemoveAt(index);
        if (!WriteIndex(user, vessels))
        {
            vessels.Insert(index, entry);
            return false;
        }

        DeleteFile(GridPath(Folder(user), vesselId));
        return true;
    }

    private List<HangarVesselEntry> GetOrLoad(NetUserId user)
    {
        if (_cache.TryGetValue(user, out var cached))
            return cached;

        var vessels = new List<HangarVesselEntry>();
        var path = IndexPath(Folder(user), user);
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
            Log.Error($"Failed to read hangar index {path}, the account hangar is read-only until fixed: {e}");
            _readFailures.Add(user);
            vessels = new List<HangarVesselEntry>();
        }

        _cache[user] = vessels;
        return vessels;
    }

    private bool WriteIndex(NetUserId user, List<HangarVesselEntry> vessels)
    {
        var folder = Folder(user);
        var path = IndexPath(folder, user);
        var temp = IndexPath(folder, user, ".tmp");
        try
        {
            _resources.UserData.CreateDir(folder);
            using (var stream = _resources.UserData.Open(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, new IndexDocument { UserName = UserName(user), Vessels = vessels });
            }

            DeleteFile(path);
            _resources.UserData.Rename(temp, path);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Log.Error($"Failed to write hangar index {path}: {e}");
            DeleteFile(temp);
            return false;
        }
    }

    #region Account folders

    /// <summary>
    /// The account's folder: the one already holding its index (found by user id, whatever the folder is called),
    /// otherwise a new one named after the ckey. Legacy flat files are moved in on the way.
    /// </summary>
    private ResPath Folder(NetUserId user)
    {
        if (_folders.TryGetValue(user, out var known))
            return known;

        var folder = FindExistingFolder(user) ?? NewFolder(user);
        _folders[user] = folder;
        MigrateLegacyFiles(user, folder);
        return folder;
    }

    private ResPath? FindExistingFolder(NetUserId user)
    {
        try
        {
            if (!_resources.UserData.IsDir(PlayersDir))
                return null;

            // The ckey is the likely folder name, check it before walking every folder.
            if (FolderName(UserName(user)) is { } named && _resources.UserData.Exists(IndexPath(PlayersDir / named, user)))
                return PlayersDir / named;

            foreach (var entry in _resources.UserData.DirectoryEntries(PlayersDir).ToList())
            {
                var folder = PlayersDir / entry.TrimEnd('/', '\\');
                if (_resources.UserData.IsDir(folder) && _resources.UserData.Exists(IndexPath(folder, user)))
                    return folder;
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Log.Error($"Failed to look up the hangar folder of {user}: {e}");
        }

        return null;
    }

    private ResPath NewFolder(NetUserId user)
    {
        var id = $"{user.UserId:N}";
        if (FolderName(UserName(user)) is not { } name)
            return PlayersDir / id;

        // A folder of that name can belong to another account (a ckey given up and taken by someone else).
        var folder = PlayersDir / name;
        try
        {
            if (_resources.UserData.IsDir(folder) &&
                _resources.UserData.DirectoryEntries(folder).Any(file => file.EndsWith(".json", StringComparison.Ordinal)))
            {
                return PlayersDir / $"{name}_{id}";
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Log.Warning($"Failed to check hangar folder {folder}: {e}");
        }

        return folder;
    }

    /// <summary>Moves an account's files from the earlier flat layout into its folder.</summary>
    private void MigrateLegacyFiles(NetUserId user, ResPath folder)
    {
        var legacyIndex = PlayersDir / $"{user.UserId:N}.json";
        try
        {
            if (!_resources.UserData.Exists(legacyIndex) || _resources.UserData.IsDir(legacyIndex))
                return;

            _resources.UserData.CreateDir(folder);
            var index = IndexPath(folder, user);
            if (_resources.UserData.Exists(index))
            {
                Log.Warning($"Hangar index {legacyIndex} left in place: {index} already exists.");
                return;
            }

            // Grids first, so an interrupted move still has an index pointing at files that exist.
            using (var stream = _resources.UserData.OpenRead(legacyIndex))
            {
                var document = JsonSerializer.Deserialize<IndexDocument>(stream);
                foreach (var vessel in document?.Vessels ?? new())
                {
                    var legacyGrid = LegacyVesselsDir / $"{vessel.Id:N}.yml";
                    if (_resources.UserData.Exists(legacyGrid))
                        _resources.UserData.Rename(legacyGrid, GridPath(folder, vessel.Id));
                }
            }

            _resources.UserData.Rename(legacyIndex, index);
            Log.Info($"Moved the hangar of {user} into {folder}.");
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            Log.Error($"Failed to move the hangar of {user} from the flat layout into {folder}: {e}");
        }
    }

    private string? UserName(NetUserId user)
    {
        return _players.TryGetPlayerData(user, out var data) ? data.UserName : null;
    }

    /// <summary>A ckey reduced to characters that are safe in a folder name on every OS.</summary>
    private static string? FolderName(string? userName)
    {
        if (string.IsNullOrWhiteSpace(userName))
            return null;

        var chars = userName.Trim().Select(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-' ? c : '_').ToArray();
        return new string(chars);
    }

    #endregion

    private void DeleteFile(ResPath path)
    {
        try
        {
            if (_resources.UserData.Exists(path))
                _resources.UserData.Delete(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Log.Warning($"Failed to delete hangar file {path}: {e}");
        }
    }

    private static ResPath IndexPath(ResPath folder, NetUserId user, string extension = ".json")
    {
        return folder / $"{user.UserId:N}{extension}";
    }

    private static ResPath GridPath(ResPath folder, Guid vesselId)
    {
        return folder / $"{vesselId:N}.yml";
    }

    /// <summary>The backup folder uses the same name as the live hangar folder, so both are found by ckey.</summary>
    private ResPath BackupFolder(NetUserId user)
    {
        return BackupsDir / Folder(user).Filename;
    }

    /// <summary>
    /// Writes the retrieved grid and its index card into <paramref name="folder"/>. A failed backup is logged
    /// and does not keep the vessel in the hangar: the live ship is already in the world.
    /// </summary>
    private void BackupVessel(ResPath folder, NetUserId user, string? company, HangarVesselEntry entry, string? gridYaml)
    {
        var stem = $"{entry.Id:N}_{DateTime.UtcNow.Ticks:D19}";
        var gridPath = folder / $"{stem}.yml";
        var cardPath = folder / $"{stem}.json";
        try
        {
            _resources.UserData.CreateDir(folder);
            if (gridYaml != null)
            {
                using var writer = _resources.UserData.OpenWriteText(gridPath);
                writer.Write(gridYaml);
            }

            using var stream = _resources.UserData.Open(cardPath, FileMode.Create, FileAccess.Write, FileShare.None);
            JsonSerializer.Serialize(stream, new BackupDocument
            {
                RetrievedAt = DateTime.UtcNow,
                UserId = user.UserId,
                UserName = UserName(user),
                Company = company,
                Vessel = entry,
            });

            PruneBackups(folder, entry.Id);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Log.Error($"Failed to back up hangar vessel {entry.Id} of {user} into {folder}: {e}");
        }
    }

    /// <summary>Keeps the newest <see cref="BackupCopiesKept"/> copies of one vessel and deletes the rest.</summary>
    private void PruneBackups(ResPath folder, Guid vesselId)
    {
        var prefix = $"{vesselId:N}_";
        var stems = _resources.UserData.DirectoryEntries(folder)
            .Select(name => name.TrimEnd('/', '\\'))
            .Where(name => name.StartsWith(prefix, StringComparison.Ordinal) &&
                           (name.EndsWith(".yml", StringComparison.Ordinal) || name.EndsWith(".json", StringComparison.Ordinal)))
            .Select(name => name[..name.LastIndexOf('.')])
            .Distinct()
            .OrderByDescending(stem => stem, StringComparer.Ordinal)
            .ToList();

        foreach (var stem in stems.Skip(BackupCopiesKept))
        {
            DeleteFile(folder / $"{stem}.yml");
            DeleteFile(folder / $"{stem}.json");
        }
    }
}
