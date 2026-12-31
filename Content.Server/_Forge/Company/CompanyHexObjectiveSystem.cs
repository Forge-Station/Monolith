using System.Threading.Tasks;
using Content.Server._Mono.Company;
using Content.Server._WF.SectorControl;
using Content.Server._WF.SectorControl.Components;
using Content.Server._WF.SectorControl.Systems;
using Content.Server.Chat.Systems;
using Content.Server.GameTicking;
using Content.Shared._Forge.Company;
using Content.Shared._Mono.Company;
using Content.Shared._WF.SectorControl;
using Content.Shared.GameTicking;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._Forge.Company;

/// <summary>
/// Pays a company's bank when it has held enough hexes away from home for long enough
/// (<see cref="CompanyHexObjectivePrototype"/>). Each goal is paid once per company per round.
/// </summary>
public sealed partial class CompanyHexObjectiveSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private CompanyManager _companies = default!;
    [Dependency] private ChatSystem _chat = default!;
    [Dependency] private ServerGameTicker _ticker = default!;
    [Dependency] private WFSectorTerritorySystem _territory = default!;
    [Dependency] private CompanyHexSiegeSystem _siege = default!;

    private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(15);

    /// <summary>Goals already paid (or being paid) this round, as company and goal ids.</summary>
    private readonly HashSet<(string Company, string Objective)> _paid = new();

    private TimeSpan _nextCheck;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundCleanup);
    }

    private void OnRoundCleanup(RoundRestartCleanupEvent args)
    {
        _paid.Clear();
        _nextCheck = TimeSpan.Zero;
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        if (!_territory.Enabled || _ticker.RunLevel != GameRunLevel.InRound || _timing.CurTime < _nextCheck)
            return;

        _nextCheck = _timing.CurTime + CheckInterval;
        Check();
    }

    /// <summary>Pays every goal a company has newly met.</summary>
    public void Check()
    {
        var map = _territory.SectorMap;
        foreach (var faction in _prototypes.EnumeratePrototypes<WFSectorFactionPrototype>())
        {
            if (!faction.PlayerBeacons || faction.Company is not { } company)
                continue;

            foreach (var objective in _prototypes.EnumeratePrototypes<CompanyHexObjectivePrototype>())
            {
                if (!AppliesTo(objective, company) || _paid.Contains((company.Id, objective.ID)))
                    continue;

                var cells = SteadyCells(map, faction.ID, objective);
                if (cells.Count < objective.Cells)
                    continue;

                _paid.Add((company.Id, objective.ID));
                _ = Pay(company, objective, cells);
            }
        }
    }

    /// <summary>Whether a goal is meant for a company.</summary>
    public static bool AppliesTo(CompanyHexObjectivePrototype objective, ProtoId<CompanyPrototype> company)
    {
        return objective.Companies.Count == 0 || objective.Companies.Contains(company);
    }

    /// <summary>
    /// The cells a faction has held away from home for a goal's time, far enough out and with the goal's waves beaten,
    /// with no contest or dispute on them.
    /// </summary>
    public List<WFSectorCell> SteadyCells(MapId map, ProtoId<WFSectorFactionPrototype> faction, CompanyHexObjectivePrototype objective)
    {
        var steady = new List<WFSectorCell>();
        if (_territory.Territory(map) is not { } territory)
            return steady;

        var now = _timing.CurTime;
        var need = TimeSpan.FromMinutes(objective.HoldMinutes);
        foreach (var (cell, claim) in territory.Claims)
        {
            if (claim.Faction != faction || now - claim.Since < need)
                continue;
            if (HasHomeSource(claim) || _territory.IsDisputed(map, cell) || _territory.ContestOf(map, cell) != null)
                continue;
            if (!_siege.IsFar(cell, objective.MinDistance) || _siege.Repelled(cell) < objective.Waves)
                continue;

            steady.Add(cell);
        }

        return steady;
    }

    private bool HasHomeSource(WFSectorClaim claim)
    {
        foreach (var source in claim.Sources)
        {
            if (HasComp<WFSectorCompanyHomeComponent>(source))
                return true;
        }

        return false;
    }

    private async Task Pay(ProtoId<CompanyPrototype> company, CompanyHexObjectivePrototype objective, List<WFSectorCell> cells)
    {
        if (!await _companies.TryDepositBank(company, objective.Reward))
        {
            // The treasury is full or the sum is out of range; try again at the next check.
            _paid.Remove((company.Id, objective.ID));
            return;
        }

        var name = _prototypes.TryIndex(company, out var proto) ? proto.Name : company.Id;
        var callsigns = string.Join(", ", cells.ConvertAll(WFSectorHex.Callsign));
        var text = Loc.GetString("company-hex-objective-complete",
            ("company", name),
            ("objective", Loc.GetString(objective.Name)),
            ("cells", callsigns),
            ("reward", objective.Reward));
        _chat.DispatchGlobalAnnouncement(text, Loc.GetString("company-hex-objective-sender"), false, colorOverride: Color.FromHex("#D7D7BE"));
    }
}
