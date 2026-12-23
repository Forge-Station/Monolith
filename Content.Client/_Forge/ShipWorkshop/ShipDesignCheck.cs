using System.Linq;
using Content.Shared._Forge.ShipWorkshop;
using Content.Shared.Maps;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.Client._Forge.ShipWorkshop;

/// <summary>What is wrong with a drawing. Errors stop construction; warnings tell what the ship will not do.</summary>
public sealed class ShipDesignReport
{
    public readonly List<string> Errors = new();
    public readonly List<string> Warnings = new();

    /// <summary>Cells a warning is about, outlined on the board.</summary>
    public readonly HashSet<(int X, int Y)> Marked = new();
}

public static class ShipDesignCheck
{
    private static readonly (int X, int Y)[] Sides = { (1, 0), (-1, 0), (0, 1), (0, -1) };

    public static ShipDesignReport Check(
        IReadOnlyList<ShipDesignCell> cells,
        int size,
        IPrototypeManager prototype,
        ITileDefinitionManager tiles)
    {
        var report = new ShipDesignReport();
        if (cells.Count == 0)
            return report;

        var floor = new HashSet<(int, int)>();
        var space = new HashSet<(int, int)>();
        var airtight = new HashSet<(int, int)>();
        var parts = new List<(ShipDesignCell Cell, ShipPartPrototype Part)>();

        foreach (var cell in cells)
        {
            if (!prototype.TryIndex<ShipPartPrototype>(cell.Part, out var part))
                continue;

            var at = ((int) cell.X, (int) cell.Y);
            parts.Add((cell, part));

            if (part.Tile != null)
            {
                floor.Add(at);

                // Lattice and the like let the vacuum through.
                if (tiles.TryGetDefinition(part.Tile, out var tile) && tile is ContentTileDefinition { MapAtmosphere: true })
                    space.Add(at);
            }
            else if (part.Layer == ShipPartLayer.Structure &&
                     part.Category is ShipPartCategory.Walls or ShipPartCategory.Windows or ShipPartCategory.Doors)
            {
                airtight.Add(at);
            }
        }

        if (parts.Any(p => !floor.Contains((p.Cell.X, p.Cell.Y))))
            report.Errors.Add(Loc.GetString("ship-workshop-no-floor"));

        if (floor.Count > 0 && !IsConnected(floor))
            report.Errors.Add(Loc.GetString("ship-workshop-disconnected"));

        CheckEquipment(report, parts);
        CheckThrusters(report, parts, floor, space);
        CheckAir(report, parts, size, floor, space, airtight);
        return report;
    }

    private static bool Is(ShipPartPrototype part, params string[] entities)
    {
        return part.Entity is { } entity && entities.Contains(entity.Id);
    }

    private static void CheckEquipment(ShipDesignReport report, List<(ShipDesignCell Cell, ShipPartPrototype Part)> parts)
    {
        void Need(string message, params string[] entities)
        {
            if (!parts.Any(p => Is(p.Part, entities)))
                report.Warnings.Add(Loc.GetString(message));
        }

        Need("ship-workshop-check-no-console", "ComputerShuttle");
        Need("ship-workshop-check-no-gyroscope", "Gyroscope", "SmallGyroscope");
        Need("ship-workshop-check-no-generator", "GeneratorRTG", "PortableGeneratorPacman", "GeneratorWallmountAPU");
        Need("ship-workshop-check-no-apc", "APCBasic");
        Need("ship-workshop-check-no-dock", "AirlockShuttle", "AirlockGlassShuttle");
    }

    private static void CheckThrusters(
        ShipDesignReport report,
        List<(ShipDesignCell Cell, ShipPartPrototype Part)> parts,
        HashSet<(int, int)> floor,
        HashSet<(int, int)> space)
    {
        var working = new HashSet<int>();
        var blocked = 0;
        foreach (var (cell, part) in parts)
        {
            if (!Is(part, "Thruster", "SmallThruster"))
                continue;

            var nozzle = Nozzle(cell.Rotation);
            var behind = (cell.X + nozzle.X, cell.Y + nozzle.Y);
            if (floor.Contains(behind) && !space.Contains(behind))
            {
                blocked++;
                report.Marked.Add((cell.X, cell.Y));
            }
            else
            {
                working.Add(cell.Rotation);
            }
        }

        if (blocked > 0)
            report.Warnings.Add(Loc.GetString("ship-workshop-check-nozzle", ("count", blocked)));

        // Named by where the nozzle looks, matching the orange mark on the board.
        var missing = Enumerable.Range(0, 4)
            .Where(rotation => !working.Contains(rotation))
            .Select(rotation => rotation switch
            {
                0 => "↑",
                1 => "←",
                2 => "↓",
                _ => "→",
            })
            .ToList();

        if (missing.Count > 0)
            report.Warnings.Add(Loc.GetString("ship-workshop-check-thrust", ("sides", string.Join(' ', missing))));
    }

    /// <summary>A thruster throws its exhaust away from the side it faces.</summary>
    public static (int X, int Y) Nozzle(byte rotation)
    {
        return rotation switch
        {
            0 => (0, 1),
            1 => (-1, 0),
            2 => (0, -1),
            _ => (1, 0),
        };
    }

    private static void CheckAir(
        ShipDesignReport report,
        List<(ShipDesignCell Cell, ShipPartPrototype Part)> parts,
        int size,
        HashSet<(int, int)> floor,
        HashSet<(int, int)> space,
        HashSet<(int, int)> airtight)
    {
        // Vacuum spreads in from the margin around the sheet and from every open tile.
        var vacuum = new HashSet<(int, int)>();
        var open = new Stack<(int X, int Y)>(space);
        open.Push((-1, -1));
        while (open.TryPop(out var at))
        {
            if (at.X < -1 || at.Y < -1 || at.X > size || at.Y > size || airtight.Contains(at) || !vacuum.Add(at))
                continue;

            foreach (var side in Sides)
            {
                open.Push((at.X + side.X, at.Y + side.Y));
            }
        }

        if (!floor.Any(at => !vacuum.Contains(at) && !airtight.Contains(at)))
        {
            report.Warnings.Add(Loc.GetString("ship-workshop-check-no-room"));
            return;
        }

        var exposed = false;
        foreach (var (cell, part) in parts)
        {
            if (!Is(part, "ComputerShuttle") || !vacuum.Contains((cell.X, cell.Y)))
                continue;

            exposed = true;
            report.Marked.Add((cell.X, cell.Y));
        }

        if (exposed)
            report.Warnings.Add(Loc.GetString("ship-workshop-check-bridge"));
    }

    private static bool IsConnected(HashSet<(int, int)> floor)
    {
        var seen = new HashSet<(int, int)>();
        var open = new Stack<(int X, int Y)>();
        open.Push(floor.First());
        while (open.TryPop(out var at))
        {
            if (!floor.Contains(at) || !seen.Add(at))
                continue;

            foreach (var side in Sides)
            {
                open.Push((at.X + side.X, at.Y + side.Y));
            }
        }

        return seen.Count == floor.Count;
    }
}
