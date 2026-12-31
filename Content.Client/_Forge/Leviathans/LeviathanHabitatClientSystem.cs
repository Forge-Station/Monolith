using System.Numerics;
using Content.Shared._Forge.Leviathans;
using Content.Shared._WF.SectorControl;
using Content.Shared.GameTicking;
using Robust.Shared.Map;

namespace Content.Client._Forge.Leviathans;

/// <summary>
/// Client cache of hexes occupied by living forge leviathans, for sector-map habitat paint.
/// </summary>
public sealed class LeviathanHabitatClientSystem : EntitySystem
{
    public static readonly Color HabitatColor = Color.FromHex("#9b4dff");

    public MapId Map { get; private set; } = MapId.Nullspace;
    public float CellSize { get; private set; } = 3000f;
    public IReadOnlyList<WFSectorCell> Cells => _cells;

    private readonly List<WFSectorCell> _cells = new();
    private readonly List<HabitatPaint> _paint = new();

    public override void Initialize()
    {
        base.Initialize();
        SubscribeNetworkEvent<ForgeLeviathanHabitatEvent>(OnHabitat);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundRestart);
    }

    public List<HabitatPaint> GetPaint(MapId map)
    {
        if (map != Map || _cells.Count == 0)
        {
            _paint.Clear();
            return _paint;
        }

        if (_paint.Count == _cells.Count)
            return _paint;

        _paint.Clear();
        var corners = new Vector2[6];
        foreach (var cell in _cells)
        {
            WFSectorHex.Corners(cell, CellSize, corners);
            var centre = WFSectorHex.Centre(cell, CellSize);
            var triangles = new Vector2[18];
            var outline = new Vector2[12];
            for (var i = 0; i < 6; i++)
            {
                triangles[i * 3] = centre;
                triangles[i * 3 + 1] = corners[i];
                triangles[i * 3 + 2] = corners[(i + 1) % 6];
                outline[i * 2] = corners[i];
                outline[i * 2 + 1] = corners[(i + 1) % 6];
            }

            _paint.Add(new HabitatPaint(cell, centre, triangles, outline));
        }

        return _paint;
    }

    private void OnHabitat(ForgeLeviathanHabitatEvent ev)
    {
        Map = ev.Map;
        CellSize = ev.CellSize;
        _cells.Clear();
        _cells.AddRange(ev.Cells);
        _paint.Clear();
    }

    private void OnRoundRestart(RoundRestartCleanupEvent args)
    {
        Map = MapId.Nullspace;
        _cells.Clear();
        _paint.Clear();
    }

    public readonly struct HabitatPaint
    {
        public readonly WFSectorCell Cell;
        public readonly Vector2 Centre;
        public readonly Vector2[] Fill;
        public readonly Vector2[] Outline;

        public HabitatPaint(WFSectorCell cell, Vector2 centre, Vector2[] fill, Vector2[] outline)
        {
            Cell = cell;
            Centre = centre;
            Fill = fill;
            Outline = outline;
        }
    }
}
