using System.Numerics;
using Content.Server._Mono.NPC.HTN;
using Content.Server._WF.Encounters.Systems;
using Content.Server._WF.SectorControl;
using Content.Server._WF.SectorControl.Components;
using Content.Server._WF.SectorControl.Systems;
using Content.Server.Chat.Managers;
using Content.Server.NPC.HTN;
using Content.Server.GameTicking;
using Content.Shared._Forge.Company;
using Content.Shared._Mono.Company;
using Content.Shared._WF.SectorControl;
using Content.Shared.GameTicking;
using Content.Shared.Shuttles.Components;
using Content.Shared.Shuttles.Systems;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.Map;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Server._Forge.Company;

/// <summary>
/// Far from home, a beacon-held hex is besieged: every few minutes a wave of drones is loaded in a few km out and goes
/// for the grid the beacon stands on (the drones have their own ship AI, and hunt what is marked as a ship target). The defenders have until the deadline to beat the wave. A repelled wave counts towards the company's hex
/// goals; a wave still alive at the deadline overruns the hex, which sends its hold clock back to zero.
/// The beacon itself takes no damage from NPC ships, so the siege is won or lost on the wave, not on the beacon.
/// </summary>
public sealed partial class CompanyHexSiegeSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private ISharedPlayerManager _players = default!;
    [Dependency] private IChatManager _chat = default!;
    [Dependency] private ServerGameTicker _ticker = default!;
    [Dependency] private MapLoaderSystem _loader = default!;
    [Dependency] private WFEncounterSchedulerSystem _scheduler = default!;
    [Dependency] private WFSectorTerritorySystem _territory = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedShuttleSystem _shuttles = default!;

    /// <summary>The drones that make up the waves.</summary>
    private static readonly ProtoId<CompanyHexWavePrototype> WaveProto = "ForgeBeaconDrones";

    private static readonly Color DroneColor = Color.FromHex("#9a2020");

    /// <summary>Time from a hex being besieged, or a wave ending, to the next wave.</summary>
    private static readonly TimeSpan WaveInterval = TimeSpan.FromMinutes(8);

    /// <summary>How long defenders have to beat a wave before it overruns the hex.</summary>
    private static readonly TimeSpan WaveDeadline = TimeSpan.FromMinutes(6);

    private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(5);

    /// <summary>Drones load this far from the beacon's grid: inside the 4 km the ship AI looks for targets in.</summary>
    private const float WaveMin = 2000f;
    private const float WaveMax = 3000f;
    private const float Clearance = 400f;

    private readonly Dictionary<WFSectorCell, Siege> _sieges = new();
    private TimeSpan _nextCheck;

    /// <summary>One drone of a wave: its grid, and whether its AI has been seen yet.</summary>
    private sealed class Drone
    {
        public EntityUid Grid;
        public bool Seen;
    }

    private sealed class Siege
    {
        public ProtoId<CompanyPrototype> Company;
        public List<Drone> Wave = new();
        public bool Active;

        /// <summary>Every wave the company's goals ask for is beaten: no more come, and the hex is left in peace.</summary>
        public bool Pacified;
        public TimeSpan NextWave;
        public TimeSpan Deadline;
        public int Repelled;
    }

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundCleanup);
    }

    private void OnRoundCleanup(RoundRestartCleanupEvent args)
    {
        _sieges.Clear();
        _nextCheck = TimeSpan.Zero;
    }

    /// <summary>Waves beaten on a hex since it was besieged, or since it was last overrun.</summary>
    public int Repelled(WFSectorCell cell)
    {
        return _sieges.TryGetValue(cell, out var siege) ? siege.Repelled : 0;
    }

    /// <summary>Whether a hex is far enough from the origin for a goal's siege.</summary>
    public bool IsFar(WFSectorCell cell, float minDistance)
    {
        return WFSectorHex.Centre(cell, _territory.CellSize).Length() >= minDistance;
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        if (!_territory.Enabled || _ticker.RunLevel != GameRunLevel.InRound || _timing.CurTime < _nextCheck)
            return;

        _nextCheck = _timing.CurTime + CheckInterval;
        Tick();
    }

    private void Tick()
    {
        var map = _territory.SectorMap;
        var now = _timing.CurTime;
        if (_territory.Territory(map) is not { } territory)
            return;

        // Drop sieges on hexes that changed hands or went home.
        var lost = new List<WFSectorCell>();
        foreach (var (cell, siege) in _sieges)
        {
            if (!territory.Claims.TryGetValue(cell, out var claim) || Beacon(claim) == null || FactionCompany(claim) != siege.Company)
                lost.Add(cell);
        }

        foreach (var cell in lost)
        {
            if (_sieges.Remove(cell, out var gone))
                Clear(gone);
        }

        // Besiege far hexes held by a company that has a siege goal.
        foreach (var (cell, claim) in territory.Claims)
        {
            if (_sieges.ContainsKey(cell) || Beacon(claim) == null || FactionCompany(claim) is not { } company)
                continue;
            if (RequiredWaves(company, cell) <= 0)
                continue;

            _sieges[cell] = new Siege { Company = company, NextWave = now + WaveInterval };
        }

        foreach (var (cell, siege) in _sieges)
        {
            if (siege.Pacified)
                continue;

            if (siege.Active)
            {
                if (now >= siege.Deadline)
                    Overrun(cell, siege, territory);
                else if (WaveBeaten(siege))
                    Repel(cell, siege);
            }
            else if (now >= siege.NextWave)
            {
                Launch(map, cell, siege, territory);
            }
        }
    }

    /// <summary>The most waves any siege goal of a company asks for on a hex; 0 when no goal covers it.</summary>
    private int RequiredWaves(ProtoId<CompanyPrototype> company, WFSectorCell cell)
    {
        var required = 0;
        foreach (var objective in _prototypes.EnumeratePrototypes<CompanyHexObjectivePrototype>())
        {
            if (objective.Waves > required && CompanyHexObjectiveSystem.AppliesTo(objective, company) && IsFar(cell, objective.MinDistance))
                required = objective.Waves;
        }

        return required;
    }

    private ProtoId<CompanyPrototype>? FactionCompany(WFSectorClaim claim)
    {
        return _prototypes.TryIndex(claim.Faction, out var faction) ? faction.Company : null;
    }

    /// <summary>The beacon that holds a claim, or null for a home station or an unsourced claim.</summary>
    private EntityUid? Beacon(WFSectorClaim claim)
    {
        foreach (var source in claim.Sources)
        {
            if (HasComp<WFSectorCompanyHomeComponent>(source))
                return null;
        }

        foreach (var source in claim.Sources)
        {
            if (!TerminatingOrDeleted(source) && HasComp<WFSectorBeaconComponent>(source))
                return source;
        }

        return null;
    }

    private void Launch(MapId map, WFSectorCell cell, Siege siege, WFSectorTerritoryComponent territory)
    {
        var now = _timing.CurTime;
        siege.NextWave = now + TimeSpan.FromMinutes(1);

        if (!territory.Claims.TryGetValue(cell, out var claim) || Beacon(claim) is not { } beacon ||
            Transform(beacon).GridUid is not { } grid || !_prototypes.TryIndex(WaveProto, out var wave) ||
            wave.Stages.Count == 0)
            return;

        // The drones hunt what the ship AI is told to, so the beacon is made one of those targets.
        EnsureComp<ShipNpcTargetComponent>(beacon);

        var stage = wave.Stages[Math.Min(siege.Repelled, wave.Stages.Count - 1)];
        var at = _transform.GetWorldPosition(grid);
        var bearing = _random.NextFloat(MathF.Tau);
        var spread = MathF.Tau / Math.Max(1, stage.Drones.Count);
        var loaded = new List<Drone>();
        for (var i = 0; i < stage.Drones.Count; i++)
        {
            if (!TryClearPoint(map, at, bearing + spread * i, out var start) ||
                !_loader.TryLoadGrid(map, stage.Drones[i], out var loadedGrid, offset: start, rot: _random.NextAngle()))
                continue;

            var droneGrid = loadedGrid.Value.Owner;
            EnsureComp<IFFComponent>(droneGrid);
            _shuttles.AddIFFFlag(droneGrid, IFFFlags.AlwaysShowColor);
            _shuttles.SetIFFColor(droneGrid, DroneColor);
            loaded.Add(new Drone { Grid = droneGrid });
        }

        if (loaded.Count == 0)
            return;

        siege.Wave = loaded;
        siege.Active = true;
        siege.Deadline = now + WaveDeadline;
        Notify(siege.Company, Loc.GetString("company-hex-siege-wave", ("callsign", WFSectorHex.Callsign(cell)),
            ("minutes", (int) WaveDeadline.TotalMinutes), ("drones", loaded.Count)));
    }

    /// <summary>A clear point 2 to 3 km from a grid, along a bearing and nearby bearings.</summary>
    private bool TryClearPoint(MapId map, Vector2 around, float bearing, out Vector2 point)
    {
        for (var i = 0; i < 10; i++)
        {
            var angle = bearing + _random.NextFloat(-0.4f, 0.4f);
            point = around + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * _random.NextFloat(WaveMin, WaveMax);
            if (_scheduler.IsClearSpace(map, point, Clearance, 0f))
                return true;
        }

        point = default;
        return false;
    }

    /// <summary>
    /// Whether every drone of the wave is gone: its grid deleted, or its AI seen once and now missing. A drone whose AI
    /// was never seen is not counted dead, so a wave that did not load properly runs out its deadline.
    /// </summary>
    private bool WaveBeaten(Siege siege)
    {
        var alive = new HashSet<EntityUid>();
        var query = EntityQueryEnumerator<HTNComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out var xform))
        {
            if (xform.GridUid is { } grid && !TerminatingOrDeleted(uid))
                alive.Add(grid);
        }

        var beaten = true;
        foreach (var drone in siege.Wave)
        {
            if (TerminatingOrDeleted(drone.Grid))
                continue;

            if (alive.Contains(drone.Grid))
            {
                drone.Seen = true;
                beaten = false;
            }
            else if (!drone.Seen)
            {
                beaten = false;
            }
        }

        return beaten;
    }

    private void Repel(WFSectorCell cell, Siege siege)
    {
        Clear(siege);
        siege.Repelled++;
        siege.NextWave = _timing.CurTime + WaveInterval;
        if (siege.Repelled >= RequiredWaves(siege.Company, cell))
        {
            // The drones stay out of a held hex anyway (WFDroneHeldSpaceSystem), and mining is not touched.
            siege.Pacified = true;
            Notify(siege.Company, Loc.GetString("company-hex-siege-pacified", ("callsign", WFSectorHex.Callsign(cell))));
            return;
        }

        Notify(siege.Company, Loc.GetString("company-hex-siege-repelled", ("callsign", WFSectorHex.Callsign(cell)),
            ("count", siege.Repelled)));
    }

    private void Overrun(WFSectorCell cell, Siege siege, WFSectorTerritoryComponent territory)
    {
        var now = _timing.CurTime;
        Clear(siege);
        siege.Repelled = 0;
        siege.NextWave = now + WaveInterval;
        if (territory.Claims.TryGetValue(cell, out var claim))
            claim.Since = now;

        Notify(siege.Company, Loc.GetString("company-hex-siege-overrun", ("callsign", WFSectorHex.Callsign(cell))));
    }

    /// <summary>Ends a wave: whatever is left of its drones is removed.</summary>
    private void Clear(Siege siege)
    {
        foreach (var drone in siege.Wave)
        {
            if (!TerminatingOrDeleted(drone.Grid))
                QueueDel(drone.Grid);
        }

        siege.Wave = new List<Drone>();
        siege.Active = false;
    }

    /// <summary>Tells every online member of a company a line in chat.</summary>
    private void Notify(ProtoId<CompanyPrototype> company, string text)
    {
        foreach (var session in _players.Sessions)
        {
            if (session.AttachedEntity is not { } mob || !TryComp<CompanyComponent>(mob, out var member) || member.CompanyName != company)
                continue;

            _chat.DispatchServerMessage(session, text);
        }
    }
}
