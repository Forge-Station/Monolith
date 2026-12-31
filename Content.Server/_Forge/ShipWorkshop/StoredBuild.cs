namespace Content.Server._Forge.ShipWorkshop;

/// <summary>An unfinished hull in the hangar. Tiles are kept by prototype id: tile numbers change between builds.</summary>
public sealed class StoredBuild
{
    public string Name { get; set; } = string.Empty;
    public int Fee { get; set; }
    public Dictionary<string, int> Bill { get; set; } = new();
    public List<StoredBuildTile> Tiles { get; set; } = new();
    public List<StoredBuildEntity> Entities { get; set; } = new();
}

public sealed class StoredBuildTile
{
    public int X { get; set; }
    public int Y { get; set; }
    public string Tile { get; set; } = string.Empty;
    public bool Built { get; set; }
}

public sealed class StoredBuildEntity
{
    public string Proto { get; set; } = string.Empty;
    public float X { get; set; }
    public float Y { get; set; }
    public double Rotation { get; set; }
    public bool Built { get; set; }
}
