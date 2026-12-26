using System.IO;
using System.Text.Json;
using Content.Server.GameTicking;
using Content.Shared._Forge.CCVars;
using Content.Shared._Mono.Ships.Components;
using Content.Shared._NF.Shipyard.Prototypes;
using Content.Shared.GameTicking;
using Robust.Shared.Configuration;
using Robust.Shared.ContentPack;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Server._Forge.Shipyard.Demand;

/// <summary>Raised after a vessel's price moved, so open consoles can show the new one.</summary>
[ByRefEvent]
public readonly record struct ShipPricesChangedEvent;

/// <summary>
/// Shipyard prices that follow demand. Every paid purchase raises the design's price multiplier, every full round
/// lowers all of them. Kept in <c>/forge_shipyard/demand.json</c> in server user data, so demand outlives a round.
/// Also decides what a bought hull sells for: always a set share below what its owner paid.
/// </summary>
public sealed partial class ShipDemandSystem : EntitySystem
{
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private IResourceManager _resources = default!;
    [Dependency] private ServerGameTicker _ticker = default!;

    private const int DocumentVersion = 1;
    private const int PriceStep = 10;

    private static readonly ResPath Folder = new("/forge_shipyard");
    private static readonly ResPath DemandPath = Folder / "demand.json";
    private static readonly ResPath TempPath = Folder / "demand.tmp";

    private Dictionary<string, VesselDemand> _demand = new();

    /// <summary>The file exists but could not be read; it is never overwritten then.</summary>
    private bool _readFailed;

    private sealed class VesselDemand
    {
        public float Multiplier { get; set; } = 1f;

        /// <summary>Appraisal of a fresh hull, learned on purchase. A discount never goes below it.</summary>
        public int Appraisal { get; set; }
    }

    private sealed class DemandDocument
    {
        public int Version { get; set; } = DocumentVersion;
        public Dictionary<string, VesselDemand> Vessels { get; set; } = new();
    }

    private bool Enabled => _cfg.GetCVar(ForgeCCVars.ShipDemandEnabled);
    private float MinMultiplier => Math.Clamp(_cfg.GetCVar(ForgeCCVars.ShipDemandMinMultiplier), 0.05f, 1f);
    private float MaxMultiplier => Math.Max(1f, _cfg.GetCVar(ForgeCCVars.ShipDemandMaxMultiplier));

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<GameRunLevelChangedEvent>(OnRunLevelChanged);
        Load();
    }

    #region Buying

    /// <summary>What the design costs right now.</summary>
    public int GetPrice(VesselPrototype vessel)
    {
        if (!Enabled || vessel.Price <= 0 || !_demand.TryGetValue(vessel.ID, out var demand))
            return vessel.Price;

        var multiplier = GetMultiplier(vessel.ID);
        if (MathHelper.CloseTo(multiplier, 1f))
            return vessel.Price;

        var price = Math.Round(vessel.Price * (double) multiplier / PriceStep) * PriceStep;

        // Cheaper than its own parts, a hull would be worth buying just to strip.
        if (multiplier < 1f)
            price = Math.Min(vessel.Price, Math.Max(price, demand.Appraisal));

        return (int) Math.Clamp(price, 1, int.MaxValue);
    }

    public float GetMultiplier(string? vessel)
    {
        return vessel != null && _demand.TryGetValue(vessel, out var demand)
            ? Math.Clamp(demand.Multiplier, MinMultiplier, MaxMultiplier)
            : 1f;
    }

    /// <summary>Counts one paid purchase of a design and raises its price for the next buyer.</summary>
    /// <param name="appraisal">Appraisal of the fresh hull, 0 when it has not been spawned yet.</param>
    public void RecordDemand(VesselPrototype vessel, int appraisal = 0)
    {
        if (!Enabled)
            return;

        Shift(vessel.ID, Math.Max(0f, _cfg.GetCVar(ForgeCCVars.ShipDemandPurchaseStep)));
        if (appraisal > 0)
            _demand[vessel.ID].Appraisal = appraisal;

        Commit();
    }

    /// <summary>Lowers every design's price by one round's worth.</summary>
    public void ApplyRoundDecay()
    {
        if (!Enabled)
            return;

        var step = Math.Max(0f, _cfg.GetCVar(ForgeCCVars.ShipDemandRoundDecay));
        foreach (var vessel in _prototypes.EnumeratePrototypes<VesselPrototype>())
        {
            if (!vessel.Abstract && vessel.Price > 0)
                Shift(vessel.ID, -step);
        }

        Commit();
    }

    private void Shift(string vessel, float delta)
    {
        var multiplier = Math.Clamp(GetMultiplier(vessel) + delta, MinMultiplier, MaxMultiplier);
        _demand.GetOrNew(vessel).Multiplier = multiplier;
    }

    private void Commit()
    {
        Save();
        var ev = new ShipPricesChangedEvent();
        RaiseLocalEvent(ref ev);
    }

    private void OnRunLevelChanged(GameRunLevelChangedEvent args)
    {
        // Aborted and test rounds say nothing about demand.
        if (args.New == GameRunLevel.PostRound &&
            _ticker.RoundDuration().TotalMinutes >= _cfg.GetCVar(ForgeCCVars.ShipDemandMinRoundMinutes))
        {
            ApplyRoundDecay();
        }
    }

    #endregion

    #region Selling

    /// <summary>Remembers what a hull was bought for.</summary>
    public void SetPurchase(EntityUid shuttle, int paid, int appraisal)
    {
        var record = EnsureComp<ShipPurchaseRecordComponent>(shuttle);
        record.PaidPrice = paid;
        record.PurchaseAppraisal = appraisal;
    }

    public int? GetPaidPrice(EntityUid shuttle)
    {
        return TryComp<ShipPurchaseRecordComponent>(shuttle, out var record) && record.PaidPrice > 0
            ? record.PaidPrice
            : null;
    }

    /// <summary>
    /// Share of the purchase price lost on resale: the smallest for the most wanted designs, the largest for the least.
    /// Null when the hull has no purchase on record and sells by appraisal alone.
    /// </summary>
    public float? GetSaleLoss(EntityUid shuttle)
    {
        if (!Enabled || !TryComp<ShipPurchaseRecordComponent>(shuttle, out var record) ||
            record.PaidPrice <= 0 || record.PurchaseAppraisal <= 0)
        {
            return null;
        }

        var least = Math.Clamp(_cfg.GetCVar(ForgeCCVars.ShipDemandMinSaleLoss), 0f, 1f);
        var most = Math.Clamp(_cfg.GetCVar(ForgeCCVars.ShipDemandMaxSaleLoss), least, 1f);
        var range = MaxMultiplier - MinMultiplier;
        var multiplier = GetMultiplier(TryComp<VesselComponent>(shuttle, out var vessel) ? vessel.VesselId.Id : null);
        var popularity = range > 0f ? (multiplier - MinMultiplier) / range : 0f;
        return MathHelper.Lerp(most, least, popularity);
    }

    /// <summary>
    /// The sale bill before taxes. The hull returns its purchase price minus the loss, less whatever was stripped off;
    /// things brought aboard since are paid at the console's own rate on top.
    /// </summary>
    public int GetSaleBill(EntityUid shuttle, int appraisal, float consoleRate)
    {
        if (GetSaleLoss(shuttle) is not { } loss || !TryComp<ShipPurchaseRecordComponent>(shuttle, out var record))
            return (int) (appraisal * consoleRate);

        double hull = record.PaidPrice;
        var added = Math.Max(0, appraisal - record.PurchaseAppraisal);
        var removed = Math.Max(0, record.PurchaseAppraisal - appraisal);
        if (removed > 0)
        {
            // The stricter of the two, so stripping a hull and then selling it never beats selling it whole.
            hull = Math.Min(hull * Math.Max(0, appraisal) / record.PurchaseAppraisal, hull - removed);
            hull = Math.Max(0, hull);
        }

        return (int) Math.Clamp(hull * (1.0 - loss) + added * (double) consoleRate, 0, int.MaxValue);
    }

    #endregion

    #region Storage

    /// <summary>Reads the demand file again, dropping what is in memory.</summary>
    public void Load()
    {
        _demand = new Dictionary<string, VesselDemand>();
        _readFailed = false;
        try
        {
            if (!_resources.UserData.Exists(DemandPath))
                return;

            using var stream = _resources.UserData.OpenRead(DemandPath);
            if (JsonSerializer.Deserialize<DemandDocument>(stream) is not { Version: DocumentVersion, Vessels: not null } document)
                throw new IOException("Unsupported ship demand document.");

            _demand = document.Vessels;
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            _readFailed = true;
            Log.Error($"Failed to read {DemandPath}, demand will not be saved until it is fixed: {e}");
        }
    }

    private void Save()
    {
        if (_readFailed)
            return;

        try
        {
            _resources.UserData.CreateDir(Folder);
            using (var stream = _resources.UserData.Open(TempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, new DemandDocument { Vessels = _demand });
            }

            if (_resources.UserData.Exists(DemandPath))
                _resources.UserData.Delete(DemandPath);
            _resources.UserData.Rename(TempPath, DemandPath);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Log.Error($"Failed to write {DemandPath}: {e}");
        }
    }

    #endregion
}
