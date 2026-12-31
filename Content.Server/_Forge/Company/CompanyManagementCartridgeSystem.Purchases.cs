using System.Linq;
using System.Threading.Tasks;
using Content.Server._NF.Shipyard.Components;
using Content.Server.Cargo.Components;
using Content.Shared.Cargo.Components;
using Content.Server.Popups;
using Content.Server.Stack;
using Content.Shared._Forge.Company;
using Content.Shared._Mono.Company;
using Content.Shared._NF.Bank.Components;
using Content.Shared._NF.Shipyard.Prototypes;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Inventory;
using Content.Shared.Mobs.Components;
using Content.Shared.Stacks;
using Content.Shared.Storage;
using Robust.Server.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.GameObjects;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server._Forge.Company;

public sealed partial class CompanyManagementCartridgeSystem
{
    private async Task BuyProject(EntityUid actor, ICommonSession session, ProtoId<CompanyPrototype>? company, string? id)
    {
        if (company == null || id == null ||
            !_company.HasPermission(session, company.Value, CompanyPermission.FundProjects))
            return;

        if (_company.HasProject(company.Value, id))
        {
            Deny(actor, "company-spend-owned");
            return;
        }

        if (!await _company.TryUnlockProject(company.Value, id, session.UserId))
            DenySpendFailed(actor, company.Value, 0);
        else
            _popup.PopupEntity(Loc.GetString("company-spend-bought"), actor, actor);
    }

    private async Task BuySupply(EntityUid actor, ICommonSession session, ProtoId<CompanyPrototype>? company, string? id)
    {
        if (company == null || id == null ||
            !_company.HasPermission(session, company.Value, CompanyPermission.OrderSupplies) ||
            !_proto.TryIndex<CompanySupplyPrototype>(id, out var supply))
            return;

        if (!TryFindCargoBuyPad(actor, out var coords))
        {
            Deny(actor, "company-spend-no-cargo");
            return;
        }

        var cost = _company.Priced(company.Value, supply.Cost, CompanyProjectEffect.SupplyDiscount);
        if (!await TrySpend(actor, company.Value, cost, session.UserId))
            return;

        var crate = Spawn(supply.Crate, coords);
        _transform.Unanchor(crate, Transform(crate));
        await _company.AddLog(company.Value, CompanyLogType.TreasurySpent, $"Ordered {id} for {cost}", session.UserId);
        _popup.PopupEntity(Loc.GetString("company-spend-crate"), actor, actor);
    }

    private async Task BuyShip(EntityUid actor, ICommonSession session, ProtoId<CompanyPrototype>? company, string? id)
    {
        if (company == null || id == null ||
            !_company.HasPermission(session, company.Value, CompanyPermission.OrderShips) ||
            !_proto.TryIndex<CompanyShipOfferPrototype>(id, out var offer) ||
            !_proto.TryIndex<VesselPrototype>(offer.Vessel, out var vessel) ||
            vessel.Price <= 0)
            return;

        if (!TryFindCargoBuyPad(actor, out var coords))
        {
            Deny(actor, "company-spend-no-cargo");
            return;
        }

        var cost = _company.Priced(company.Value, _demand.GetPrice(vessel), CompanyProjectEffect.ShipDiscount);
        if (!await TrySpend(actor, company.Value, cost, session.UserId))
            return;

        _demand.RecordDemand(vessel);
        var voucher = Spawn("CompanyShipVoucher", coords);
        _transform.Unanchor(voucher, Transform(voucher));
        var shipVoucher = EnsureComp<ShipyardVoucherComponent>(voucher);
        shipVoucher.Vessels.Add(offer.Vessel);
        shipVoucher.CompanyName = company.Value.Id;
        var funded = EnsureComp<CompanyTreasuryShipComponent>(voucher);
        funded.CompanyId = company.Value.Id;
        funded.PaidPrice = cost;
        funded.RefundPercent = CompanyOrgLimits.ShipSaleRefundPercent / 100f;

        await _company.AddLog(company.Value, CompanyLogType.TreasurySpent, $"Ship voucher {offer.Vessel} for {cost}", session.UserId);
        _popup.PopupEntity(Loc.GetString("company-spend-ship-bought", ("ship", vessel.Name)), actor, actor);
    }

    /// <summary>
    /// Where a company order appears: a free cargo telepad near the buyer first,
    /// and a free buy pallet only when there is no telepad.
    /// </summary>
    private bool TryFindCargoBuyPad(EntityUid actor, out EntityCoordinates coordinates)
    {
        coordinates = default;
        if (!TryComp<TransformComponent>(actor, out var actorXform) || actorXform.GridUid is not { } grid)
            return false;

        var origin = _transform.GetWorldPosition(actorXform);
        var best = float.MaxValue;
        EntityCoordinates? found = null;

        var telepads = EntityQueryEnumerator<CargoTelepadComponent, TransformComponent>();
        while (telepads.MoveNext(out var uid, out _, out var xform))
            ConsiderPad(uid, xform, grid, origin, ref best, ref found);

        if (found == null)
        {
            var pallets = EntityQueryEnumerator<CargoPalletComponent, TransformComponent>();
            while (pallets.MoveNext(out var uid, out var pallet, out var xform))
            {
                if ((pallet.PalletType & BuySellType.Buy) == 0)
                    continue;

                ConsiderPad(uid, xform, grid, origin, ref best, ref found);
            }
        }

        if (found == null)
            return false;

        coordinates = found.Value;
        return true;
    }

    private void ConsiderPad(
        EntityUid uid,
        TransformComponent xform,
        EntityUid grid,
        System.Numerics.Vector2 origin,
        ref float best,
        ref EntityCoordinates? found)
    {
        if (xform.ParentUid != grid || !xform.Anchored)
            return;

        var distance = (_transform.GetWorldPosition(xform) - origin).Length();
        if (distance > CargoBuyPadRange || distance >= best)
            return;

        var aabb = _lookup.GetAABBNoContainer(uid, xform.LocalPosition, xform.LocalRotation);
        if (_lookup.AnyLocalEntitiesIntersecting(grid, aabb, LookupFlags.Dynamic))
            return;

        best = distance;
        found = new EntityCoordinates(grid, xform.LocalPosition);
    }
}
