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
    [Dependency] private PopupSystem _popup = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private StackSystem _stack = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedHandsSystem _hands = default!;

    /// <summary>Same reach cargo uses from a console to a buy pallet.</summary>
    private const float CargoBuyPadRange = 8f;

    private void Deny(EntityUid actor, string message, params (string, object)[] args)
    {
        _popup.PopupEntity(Loc.GetString(message, args), actor, actor);
    }

    /// <summary>Popup for every online member of a company, so an offer does not sit unseen.</summary>
    private void NotifyCompany(string companyId, string message, params (string, object)[] args)
    {
        var query = EntityQueryEnumerator<CompanyComponent, ActorComponent>();
        while (query.MoveNext(out var uid, out var comp, out _))
        {
            if (comp.CompanyName != companyId)
                continue;

            _popup.PopupEntity(Loc.GetString(message, args), uid, uid);
        }
    }

    private async Task<bool> TrySpend(EntityUid actor, ProtoId<CompanyPrototype> company, int amount, NetUserId user)
    {
        if (await _company.TryWithdrawBank(company, amount, user))
            return true;

        DenySpendFailed(actor, company, amount);
        return false;
    }

    private void DenySpendFailed(EntityUid actor, ProtoId<CompanyPrototype> company, int amount)
    {
        if (_company.IsAtWar(company))
        {
            var spendable = _company.GetSpendableBalance(company);
            Deny(actor, spendable <= 0 ? "company-war-frozen-all" : "company-war-frozen",
                ("reserve", CompanyOrgLimits.WarTreasuryReserve),
                ("spendable", spendable));
            return;
        }

        if (amount > 0)
            Deny(actor, "company-spend-no-funds", ("cost", CompanyNumbers.Format(amount)));
        else
            Deny(actor, "company-spend-no-funds-generic");
    }

    private void FillDevelopment(CompanyManagementUiState state, ProtoId<CompanyPrototype> company, bool isOwner)
    {
        state.WarCost = _company.ScaleDiplomacy(company, CompanyOrgLimits.WarCost);
        state.AllianceCost = _company.ScaleDiplomacy(company, CompanyOrgLimits.AllianceCost);
        state.BreakAllianceCost = _company.ScaleDiplomacy(company, CompanyOrgLimits.BreakAllianceCost);
        state.ResearchPoints = _company.GetResearchArchive(company);

        foreach (var tier in CompanyResearch.Tiers)
        {
            state.Spends.Add(new CompanySpendEntry
            {
                Id = tier.Name,
                Kind = CompanySpendKind.Research,
                Title = tier.Name,
                Purpose = tier.Purpose,
                Cost = (int)tier.Threshold,
                Arg1 = tier.Amount,
                Owned = state.ResearchPoints >= tier.Threshold,
            });
        }

        var perms = state.Permissions;
        bool Can(CompanyPermission flag) => isOwner || (perms & flag) != 0;

        foreach (var project in _proto.EnumeratePrototypes<CompanyProjectPrototype>().OrderBy(p => p.Cost))
        {
            if (project.FactionOnly && !CompanyRanks.HasRanks(_proto, company))
                continue;

            var owned = _company.HasProject(company, project.ID);
            var next = project.Effect == CompanyProjectEffect.MemberSlots
                ? _company.MaxMembers(company) + (owned ? 0 : project.Amount)
                : project.Amount;
            state.Spends.Add(new CompanySpendEntry
            {
                Id = project.ID,
                Kind = CompanySpendKind.Project,
                Title = project.Name,
                Purpose = project.Purpose,
                Cost = project.Cost,
                Arg1 = project.Amount,
                Arg2 = next,
                Owned = owned,
                CanBuy = Can(CompanyPermission.FundProjects),
            });
        }

        foreach (var supply in _proto.EnumeratePrototypes<CompanySupplyPrototype>().OrderBy(s => s.Cost))
        {
            var cost = _company.Priced(company, supply.Cost, CompanyProjectEffect.SupplyDiscount);
            state.Spends.Add(new CompanySpendEntry
            {
                Id = supply.ID,
                Kind = CompanySpendKind.Supply,
                Title = supply.Name,
                Purpose = supply.Purpose,
                Cost = cost,
                Owned = false,
                Discounted = cost != supply.Cost,
                CanBuy = Can(CompanyPermission.OrderSupplies),
            });
        }

        foreach (var offer in _proto.EnumeratePrototypes<CompanyShipOfferPrototype>())
        {
            if (!_proto.TryIndex<VesselPrototype>(offer.Vessel, out var vessel) || vessel.Price <= 0)
                continue;

            var price = _demand.GetPrice(vessel);
            var cost = _company.Priced(company, price, CompanyProjectEffect.ShipDiscount);
            state.Spends.Add(new CompanySpendEntry
            {
                Id = offer.ID,
                Kind = CompanySpendKind.Ship,
                Title = vessel.Name,
                Purpose = "company-spend-ship-purpose",
                Cost = cost,
                Arg1 = CompanyOrgLimits.ShipSaleRefundPercent,
                Discounted = cost != price,
                CanBuy = Can(CompanyPermission.OrderShips),
                Detail = vessel.Description,
            });
        }

        foreach (var contract in _proto.EnumeratePrototypes<CompanyContractPrototype>().OrderBy(c => c.Reward))
        {
            state.Spends.Add(new CompanySpendEntry
            {
                Id = contract.ID,
                Kind = CompanySpendKind.Contract,
                Title = contract.Name,
                Purpose = contract.Purpose,
                Cost = contract.Reward,
                Arg1 = contract.Reward * CompanyOrgLimits.MarketMemberPercent / 100,
                Arg2 = contract.Reward * CompanyOrgLimits.FundedMemberPercent / 100,
                CanBuy = true,
                CanFund = Can(CompanyPermission.PostContracts),
                Detail = string.IsNullOrEmpty(contract.StackType) ? contract.Item?.ToString() ?? string.Empty : contract.StackType,
            });
        }

        if (_company.TryGetContract(company, out var activeId, out var funded) &&
            _proto.TryIndex<CompanyContractPrototype>(activeId, out var active))
        {
            var percent = funded ? CompanyOrgLimits.FundedMemberPercent : CompanyOrgLimits.MarketMemberPercent;
            var memberPay = active.Reward * percent / 100;
            state.ActiveContractId = activeId;
            state.ActiveContractTitle = active.Name;
            state.ActiveContractItem = string.IsNullOrEmpty(active.StackType) ? active.Item?.ToString() ?? string.Empty : active.StackType;
            state.ActiveContractCount = active.Count;
            state.ActiveContractMemberPay = memberPay;
            state.ActiveContractTreasuryPay = active.Reward - memberPay;
            state.ActiveContractFunded = funded;
        }
    }

}
