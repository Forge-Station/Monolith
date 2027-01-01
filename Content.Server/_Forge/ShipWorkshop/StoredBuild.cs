namespace Content.Server._Forge.ShipWorkshop;

/// <summary>A ship the workshop is building for an account. Tiles are kept by prototype id: tile numbers change between builds.</summary>
public sealed class StoredBuild
{
    public string Name { get; set; } = string.Empty;
    public string CharacterName { get; set; } = string.Empty;

    /// <summary>When the ship is done, in UTC: orders go on between rounds. Null on a hull stored before orders had a timer.</summary>
    public DateTime? ReadyAt { get; set; }

    public float BuildSeconds { get; set; }

    /// <summary>What was paid, returned if the order is cancelled.</summary>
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
}

public sealed class StoredBuildEntity
{
    public string Proto { get; set; } = string.Empty;
    public float X { get; set; }
    public float Y { get; set; }
    public double Rotation { get; set; }
}
