using Content.Server._Forge.Shipyard.Demand;
using Content.Shared._NF.Shipyard;
using Content.Shared._NF.Shipyard.BUI;
using Content.Shared._NF.Shipyard.Components;
using Content.Shared._NF.Shipyard.Prototypes;

namespace Content.Server._NF.Shipyard.Systems;

/// <summary>Forge: demand-driven prices on shipyard consoles, see <see cref="ShipDemandSystem"/>.</summary>
public sealed partial class ShipyardSystem
{
    [Dependency] private ShipDemandSystem _demand = default!;

    private void InitializeDemand()
    {
        SubscribeLocalEvent<ShipPricesChangedEvent>(OnShipPricesChanged);
    }

    /// <summary>
    /// Remembers what the new owner paid for a hull. Call before they board it, or their belongings count as part of it.
    /// </summary>
    /// <returns>The hull's appraisal.</returns>
    public int RecordShipPurchase(EntityUid shuttle, int paid)
    {
        var appraisal = GetShipAppraisal(shuttle);
        _demand.SetPurchase(shuttle, paid, appraisal);
        return appraisal;
    }

    /// <summary>The bill a console books for a ship before it pays its taxes out of it.</summary>
    public int GetSaleBill(EntityUid console, EntityUid shuttle, int appraisal)
    {
        var ignoreRate = TryComp<ShipyardConsoleComponent>(console, out var comp) && comp.IgnoreBaseSaleRate;
        return _demand.GetSaleBill(shuttle, appraisal, ignoreRate ? 1f : _baseSaleRate);
    }

    /// <summary>What a console pays out for a ship after taxes.</summary>
    private int CalculateShipSaleValue(Entity<ShipyardConsoleComponent> console, EntityUid shuttle)
    {
        var bill = GetSaleBill(console, shuttle, GetShipAppraisal(shuttle));
        return bill - CalculateTotalSalesTax(console.Comp, bill);
    }

    /// <summary>The rate shown next to the resale value: the hull's own when its purchase is on record.</summary>
    private float CalculateDisplayedSellRate(EntityUid console, EntityUid? targetId)
    {
        if (!TryComp<ShipyardConsoleComponent>(console, out var comp) ||
            !TryComp<ShuttleDeedComponent>(targetId, out var deed) ||
            deed.ShuttleUid is not { Valid: true } shuttle ||
            _demand.GetSaleLoss(shuttle) is not { } loss)
        {
            return CalculateSellRate(console);
        }

        var rate = 1f;
        foreach (var tax in comp.TaxAccounts.Values)
            rate -= tax;

        return (1f - loss) * rate;
    }

    /// <summary>Current prices of the listed designs that differ from their prototype.</summary>
    private Dictionary<string, int> GetChangedPrices((List<string> available, List<string> unavailable) listed)
    {
        var prices = new Dictionary<string, int>();
        AddChangedPrices(listed.available, prices);
        AddChangedPrices(listed.unavailable, prices);
        return prices;
    }

    private void AddChangedPrices(List<string> ids, Dictionary<string, int> prices)
    {
        foreach (var id in ids)
        {
            if (_prototypeManager.TryIndex<VesselPrototype>(id, out var vessel) &&
                _demand.GetPrice(vessel) is var price && price != vessel.Price)
            {
                prices[id] = price;
            }
        }
    }

    private void OnShipPricesChanged(ref ShipPricesChangedEvent args)
    {
        var consoles = EntityQueryEnumerator<ShipyardConsoleComponent>();
        while (consoles.MoveNext(out var uid, out _))
        {
            if (GetOpenShipyardKey(uid) is { } key &&
                _ui.TryGetUiState<ShipyardConsoleInterfaceState>(uid, key, out var state))
            {
                _ui.SetUiState(uid, key, state.WithPrices(GetChangedPrices(state.ShipyardPrototypes)));
            }
        }
    }
}
