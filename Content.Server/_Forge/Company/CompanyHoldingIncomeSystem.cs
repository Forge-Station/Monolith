using Content.Server._Mono.Company;
using Content.Server._WF.SectorControl.Systems;
using Content.Server.GameTicking;
using Content.Shared._Forge.CCVars;
using Content.Shared._Forge.Company;
using Content.Shared._Mono.Company;
using Content.Shared._WF.SectorControl;
using Content.Shared.GameTicking;
using System.Threading.Tasks;
using Robust.Shared.Configuration;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._Forge.Company;

/// <summary>
/// Pays companies for what they hold: cash from captured POIs and a steady income per held sector hex.
/// Payments are pooled and paid into the company bank once a minute, so the company log gets one line per
/// minute instead of one per vending sale.
/// </summary>
public sealed class CompanyHoldingIncomeSystem : EntitySystem
{
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private CompanyManager _companies = default!;
    [Dependency] private ServerGameTicker _ticker = default!;
    [Dependency] private WFSectorTerritorySystem _territory = default!;

    private static readonly TimeSpan FlushInterval = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan StationSaveInterval = TimeSpan.FromSeconds(5);

    private readonly Dictionary<string, long> _pending = new();
    private TimeSpan _nextFlush;
    private TimeSpan _nextSectorPayout;
    private TimeSpan _nextStationSave;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundCleanup);
    }

    private void OnRoundCleanup(RoundRestartCleanupEvent args)
    {
        Flush();
        _companies.FlushStationAccounts(writeLog: true);
        _nextFlush = TimeSpan.Zero;
        _nextStationSave = TimeSpan.Zero;
        _nextSectorPayout = TimeSpan.Zero;
    }

    /// <summary>True when <paramref name="companyId"/> is a real company that can take money into its bank.</summary>
    public bool CanReceive(string? companyId)
    {
        return companyId is { Length: > 0 } && companyId != "None" && _proto.HasIndex<CompanyPrototype>(companyId);
    }

    /// <summary>Queues money for a company bank. Returns false if the company cannot receive it.</summary>
    public bool AddIncome(string companyId, int amount)
    {
        if (amount <= 0 || !CanReceive(companyId))
            return false;

        _pending[companyId] = _pending.GetValueOrDefault(companyId) + amount;
        return true;
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        if (_ticker.RunLevel == GameRunLevel.InRound)
            PaySectors(now);

        // Station accounts linked to a company change its treasury in memory; save it often, log once a minute.
        var logNow = now >= _nextFlush;
        if (logNow || now >= _nextStationSave)
        {
            _nextStationSave = now + StationSaveInterval;
            _companies.FlushStationAccounts(logNow);
        }

        if (!logNow)
            return;

        _nextFlush = now + FlushInterval;
        Flush();
    }

    private void PaySectors(TimeSpan now)
    {
        var interval = TimeSpan.FromMinutes(Math.Max(0.1f, _cfg.GetCVar(ForgeCCVars.SectorHoldIncomeIntervalMinutes)));
        if (_nextSectorPayout == TimeSpan.Zero)
        {
            // The first payout comes one full interval into the round.
            _nextSectorPayout = now + interval;
            return;
        }

        if (now < _nextSectorPayout)
            return;

        _nextSectorPayout = now + interval;

        var perHex = _cfg.GetCVar(ForgeCCVars.SectorHoldIncomePerHex);
        if (perHex <= 0 || !_territory.Enabled)
            return;

        var map = _territory.SectorMap;
        foreach (var faction in _proto.EnumeratePrototypes<WFSectorFactionPrototype>())
        {
            if (faction.Company is not { } company)
                continue;

            var held = _territory.Held(map, faction.ID).Count;
            if (held <= 0)
                continue;

            AddIncome(company.Id, (int) Math.Min((long) held * perHex, int.MaxValue));
        }
    }

    private void Flush()
    {
        if (_pending.Count == 0)
            return;

        var batch = new List<(string Company, long Amount)>();
        foreach (var (company, amount) in _pending)
            batch.Add((company, amount));
        _pending.Clear();

        foreach (var (company, amount) in batch)
            _ = Deposit(company, amount);
    }

    private async Task Deposit(string company, long amount)
    {
        try
        {
            while (amount > 0)
            {
                var chunk = (int) Math.Min(amount, CompanyOrgLimits.MaxBankTransaction);
                if (!await _companies.TryDepositBank(company, chunk))
                {
                    Log.Warning($"Company {company} could not take {chunk} holding income (bank full?).");
                    return;
                }

                amount -= chunk;
            }
        }
        catch (Exception e)
        {
            Log.Error($"Holding income for {company} failed: {e}");
        }
    }
}
