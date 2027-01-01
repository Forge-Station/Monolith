using System.IO;
using System.Linq;
using System.Text.Json;
using Content.Shared._Forge.ShipWorkshop;
using Robust.Shared.ContentPack;
using Robust.Shared.Network;
using Robust.Shared.Utility;

namespace Content.Server._Forge.ShipWorkshop;

/// <summary>Player ship designs in server user data: <c>/forge_designs/&lt;user id&gt;.json</c>.</summary>
public sealed partial class ShipDesignStorageSystem : EntitySystem
{
    [Dependency] private IResourceManager _resources = default!;

    private const long MaxFileSize = 4 * 1024 * 1024;

    private static readonly ResPath Root = new("/forge_designs");

    private readonly Dictionary<NetUserId, List<ShipDesign>> _cache = new();

    /// <summary>Accounts whose file could not be read; never written, so a damaged file survives.</summary>
    private readonly HashSet<NetUserId> _readFailures = new();

    public List<ShipDesign> GetDesigns(NetUserId user)
    {
        if (_cache.TryGetValue(user, out var cached))
            return cached;

        var designs = new List<ShipDesign>();
        var path = Root / $"{user.UserId}.json";
        try
        {
            if (_resources.UserData.Exists(path))
            {
                using var stream = _resources.UserData.OpenRead(path);
                if (stream.Length > MaxFileSize)
                    throw new IOException("Design file exceeds its size limit.");

                var stored = JsonSerializer.Deserialize<List<StoredDesign>>(stream) ??
                             throw new IOException("Empty design file.");
                designs = stored.Select(FromStored).ToList();
            }
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            Log.Error($"Failed to read ship designs {path}, they are read-only until fixed: {e}");
            _readFailures.Add(user);
        }

        _cache[user] = designs;
        return designs;
    }

    /// <summary>Adds or replaces a design by name. False when the account is full or the file cannot be written.</summary>
    public bool TrySave(NetUserId user, ShipDesign design, int maxDesigns)
    {
        var designs = GetDesigns(user).ToList();
        var index = designs.FindIndex(d => d.Name == design.Name);
        if (index >= 0)
            designs[index] = design;
        else if (designs.Count < maxDesigns)
            designs.Add(design);
        else
            return false;

        return Write(user, designs);
    }

    public bool TryDelete(NetUserId user, string name)
    {
        var designs = GetDesigns(user).ToList();
        return designs.RemoveAll(d => d.Name == name) > 0 && Write(user, designs);
    }

    /// <summary>The account's one ship on order, kept as a plan, never as a grid.</summary>
    public StoredBuild? GetBuild(NetUserId user)
    {
        var path = BuildPath(user);
        try
        {
            if (!_resources.UserData.Exists(path))
                return null;

            using var stream = _resources.UserData.OpenRead(path);
            if (stream.Length > MaxFileSize)
                throw new IOException("Stored hull exceeds its size limit.");

            return JsonSerializer.Deserialize<StoredBuild>(stream);
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            Log.Error($"Failed to read stored hull {path}: {e}");
            return null;
        }
    }

    /// <summary>False when an order is already stored or the file cannot be written.</summary>
    public bool TryStoreBuild(NetUserId user, StoredBuild build, bool overwrite = false)
    {
        var path = BuildPath(user);
        try
        {
            // Also refuses over a file that cannot be read, so it survives for an admin to mend.
            if (!overwrite && _resources.UserData.Exists(path))
                return false;

            _resources.UserData.CreateDir(Root);
            using var stream = _resources.UserData.Open(path, FileMode.Create, FileAccess.Write, FileShare.None);
            JsonSerializer.Serialize(stream, build);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Log.Error($"Failed to write stored hull {path}: {e}");
            return false;
        }
    }

    /// <summary>False when the file is still there.</summary>
    public bool RemoveBuild(NetUserId user)
    {
        var path = BuildPath(user);
        try
        {
            _resources.UserData.Delete(path);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Log.Error($"Failed to delete stored hull {path}: {e}");
            return false;
        }
    }

    private static ResPath BuildPath(NetUserId user)
    {
        return Root / $"{user.UserId}.build.json";
    }

    private bool Write(NetUserId user, List<ShipDesign> designs)
    {
        if (_readFailures.Contains(user))
            return false;

        var path = Root / $"{user.UserId}.json";
        var temp = Root / $"{user.UserId}.json.tmp";
        try
        {
            _resources.UserData.CreateDir(Root);
            using (var stream = _resources.UserData.Open(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, designs.Select(ToStored).ToList());
            }

            if (_resources.UserData.Exists(path))
                _resources.UserData.Delete(path);
            _resources.UserData.Rename(temp, path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Log.Error($"Failed to write ship designs {path}: {e}");
            return false;
        }

        _cache[user] = designs;
        return true;
    }

    private static StoredDesign ToStored(ShipDesign design)
    {
        return new StoredDesign
        {
            Name = design.Name,
            Cells = design.Cells
                .Select(c => new StoredCell { X = c.X, Y = c.Y, Part = c.Part, Rotation = c.Rotation })
                .ToList(),
        };
    }

    private static ShipDesign FromStored(StoredDesign stored)
    {
        return new ShipDesign
        {
            Name = stored.Name,
            Cells = stored.Cells.Select(c => new ShipDesignCell(c.X, c.Y, c.Part, c.Rotation)).ToList(),
        };
    }

    private sealed class StoredDesign
    {
        public string Name { get; set; } = string.Empty;
        public List<StoredCell> Cells { get; set; } = new();
    }

    private sealed class StoredCell
    {
        public byte X { get; set; }
        public byte Y { get; set; }
        public string Part { get; set; } = string.Empty;
        public byte Rotation { get; set; }
    }
}
