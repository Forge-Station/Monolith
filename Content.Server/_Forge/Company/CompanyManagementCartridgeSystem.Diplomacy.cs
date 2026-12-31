using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Content.Server.Chat.Systems;
using Content.Server._Mono.Company;
using Content.Server._NF.Bank;
using Content.Server.Administration;
using Content.Server.CartridgeLoader;
using Content.Shared._Forge.Company;
using Content.Shared._Mono.Company;
using Content.Shared._NF.Bank.Components;
using Content.Shared.CartridgeLoader;
using Content.Shared.IdentityManagement;
using Content.Shared.PDA;
using Content.Shared.UserInterface;
using Robust.Server.Player;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server._Forge.Company;

public sealed partial class CompanyManagementCartridgeSystem
{
    /// <summary>War, alliance and peace actions, and their announcements.</summary>
    private async Task HandleDiplomacy(EntityUid actor, ICommonSession session, ProtoId<CompanyPrototype>? company, CompanyManagementUiMessageEvent msg)
    {
        switch (msg.Action)
        {
            case CompanyManagementUiAction.SetRelation:
                if (company != null && msg.CompanyId != null &&
                    msg.RelationKind == CompanyRelationKind.War &&
                    _company.HasPermission(session, company.Value, CompanyPermission.DeclareWar))
                {
                    var before = _company.GetRelation(company.Value, msg.CompanyId);
                    if (before == CompanyRelationKind.War)
                        break;

                    var cost = _company.ScaleDiplomacy(company.Value, CompanyOrgLimits.WarCost);
                    if (!await TrySpend(actor, company.Value, cost, session.UserId))
                        break;

                    var declared = await _company.SetRelation(company.Value, msg.CompanyId, CompanyRelationKind.War, session.UserId);
                    if (!declared.Ok)
                    {
                        await _company.TryDepositBank(company.Value, cost, session.UserId);
                        Deny(actor, "company-spend-relation-failed");
                        break;
                    }

                    AnnounceRelation(company.Value, msg.CompanyId, "company-relation-announce-war", msg.Text);
                    if (declared.JoinedAllies.Count > 0)
                        AnnounceAllyWar(msg.CompanyId, company.Value, declared.JoinedAllies);
                }
                break;

            case CompanyManagementUiAction.SetAutoJoinAllyWars:
                if (company != null &&
                    (_company.HasPermission(session, company.Value, CompanyPermission.DeclareWar) ||
                     _company.HasPermission(session, company.Value, CompanyPermission.DeclareAlliance)))
                {
                    await _company.SetAutoJoinAllyWars(company.Value, msg.BoolValue);
                }
                break;

            case CompanyManagementUiAction.OfferAlliance:
                await HandleAlliance(actor, session, company, msg, withdraw: false);
                break;

            case CompanyManagementUiAction.WithdrawAlliance:
                await HandleAlliance(actor, session, company, msg, withdraw: true);
                break;

            case CompanyManagementUiAction.ClearRelation:
                if (company != null && msg.CompanyId != null &&
                    (_company.HasPermission(session, company.Value, CompanyPermission.DeclareWar) ||
                     _company.HasPermission(session, company.Value, CompanyPermission.DeclareAlliance)))
                {
                    var before = _company.GetRelation(company.Value, msg.CompanyId);
                    if (before != CompanyRelationKind.Alliance)
                        break;

                    var cost = _company.ScaleDiplomacy(company.Value, CompanyOrgLimits.BreakAllianceCost);
                    if (!await TrySpend(actor, company.Value, cost, session.UserId))
                        break;

                    if (!await _company.ClearRelation(company.Value, msg.CompanyId, session.UserId))
                    {
                        await _company.TryDepositBank(company.Value, cost, session.UserId);
                        Deny(actor, "company-spend-relation-failed");
                        break;
                    }

                    AnnounceRelation(company.Value, msg.CompanyId, "company-relation-announce-alliance-ended", msg.Text);
                }
                break;

            case CompanyManagementUiAction.OfferFreePeace:
                await HandlePeace(actor, session, company, msg, offer: true);
                break;

            case CompanyManagementUiAction.SetPeaceRansom:
                await HandlePeace(actor, session, company, msg, ransom: true);
                break;

            case CompanyManagementUiAction.AcceptPeaceRansom:
                await HandlePeace(actor, session, company, msg, accept: true);
                break;

            case CompanyManagementUiAction.DeclineAlliance:
                if (company != null && msg.CompanyId != null &&
                    _company.HasPermission(session, company.Value, CompanyPermission.DeclareAlliance) &&
                    await _company.TryDeclineAllianceOffer(company.Value, msg.CompanyId, session.UserId))
                {
                    NotifyCompany(msg.CompanyId, "company-alliance-declined-notify", CompanyLabelOf(company.Value));
                }
                break;

            case CompanyManagementUiAction.DeclinePeace:
                if (company != null && msg.CompanyId != null &&
                    _company.HasPermission(session, company.Value, CompanyPermission.DeclareWar) &&
                    await _company.TryDeclinePeaceTerm(company.Value, msg.CompanyId, session.UserId))
                {
                    NotifyCompany(msg.CompanyId, "company-peace-declined-notify", CompanyLabelOf(company.Value));
                }
                break;
        }
    }

    private async Task HandlePeace(EntityUid actor, ICommonSession session, ProtoId<CompanyPrototype>? company, CompanyManagementUiMessageEvent msg, bool offer = false, bool ransom = false, bool accept = false)
    {
        if (company == null || msg.CompanyId == null ||
            !_company.HasPermission(session, company.Value, CompanyPermission.DeclareWar))
            return;

        var lockSeconds = _company.PeaceLockSeconds(company.Value, msg.CompanyId);
        if (lockSeconds > 0)
        {
            Deny(actor, "company-peace-locked", ("minutes", (lockSeconds + 59) / 60));
            return;
        }

        if (ransom && (msg.Amount < 1 || msg.Amount > CompanyOrgLimits.MaxPeaceRansomPercent))
        {
            Deny(actor, "company-peace-percent", ("max", CompanyOrgLimits.MaxPeaceRansomPercent));
            return;
        }

        var outcome = offer
            ? await _company.TryOfferFreePeace(company.Value, msg.CompanyId, session.UserId)
            : ransom
                ? await _company.TrySetPeaceRansom(company.Value, msg.CompanyId, msg.Amount, session.UserId)
                : accept
                    ? await _company.TryAcceptPeaceRansom(company.Value, msg.CompanyId, session.UserId)
                    : default;

        if (!outcome.Ok)
        {
            Deny(actor, "company-peace-failed");
            return;
        }

        if (outcome.Concluded)
        {
            AnnouncePeace(company.Value, msg.CompanyId, msg.Text, outcome.Percent, outcome.Amount);
            _popup.PopupEntity(Loc.GetString("company-peace-done"), actor, actor);
            return;
        }

        if (ransom)
        {
            _popup.PopupEntity(Loc.GetString("company-peace-ransom-set", ("percent", outcome.Percent)), actor, actor);
            NotifyCompany(msg.CompanyId, "company-peace-ransom-notify", CompanyLabelOf(company.Value), ("percent", outcome.Percent));
        }
        else
        {
            _popup.PopupEntity(Loc.GetString("company-peace-offered"), actor, actor);
            NotifyCompany(msg.CompanyId, "company-peace-offer-notify", CompanyLabelOf(company.Value));
        }
    }

    private async Task HandleAlliance(EntityUid actor, ICommonSession session, ProtoId<CompanyPrototype>? company, CompanyManagementUiMessageEvent msg, bool withdraw)
    {
        if (company == null || msg.CompanyId == null ||
            !_company.HasPermission(session, company.Value, CompanyPermission.DeclareAlliance))
            return;

        if (withdraw)
        {
            if (await _company.TryWithdrawAllianceOffer(company.Value, msg.CompanyId, session.UserId))
                _popup.PopupEntity(Loc.GetString("company-alliance-withdrawn"), actor, actor);
            else
                Deny(actor, "company-alliance-failed");
            return;
        }

        var outcome = await _company.TryOfferAlliance(company.Value, msg.CompanyId, session.UserId);
        if (!outcome.Ok)
        {
            var otherName = _proto.TryIndex<CompanyPrototype>(msg.CompanyId, out var other)
                ? CompanyLabel(other.Name)
                : msg.CompanyId;
            var cost = CompanyNumbers.Format(_company.ScaleDiplomacy(company.Value, CompanyOrgLimits.AllianceCost));
            switch (outcome.Fail)
            {
                case CompanyAllianceFail.AtWar:
                    Deny(actor, "company-alliance-at-war");
                    break;
                case CompanyAllianceFail.NoFunds:
                    Deny(actor, "company-alliance-no-funds", ("cost", cost));
                    break;
                case CompanyAllianceFail.TheirNoFunds:
                    Deny(actor, "company-alliance-their-no-funds", ("other", otherName));
                    break;
                default:
                    Deny(actor, "company-alliance-failed");
                    break;
            }

            return;
        }

        if (outcome.Concluded)
        {
            AnnounceRelation(company.Value, msg.CompanyId, "company-relation-announce-alliance", msg.Text);
            _popup.PopupEntity(Loc.GetString("company-alliance-done"), actor, actor);
            return;
        }

        _popup.PopupEntity(Loc.GetString(outcome.AlreadyOffered
            ? "company-alliance-waiting-popup"
            : "company-alliance-offered"), actor, actor);
        if (!outcome.AlreadyOffered)
            NotifyCompany(msg.CompanyId, "company-alliance-offer-notify", CompanyLabelOf(company.Value));
    }

    private void AnnouncePeace(ProtoId<CompanyPrototype> company, string otherId, string? statement, int percent, int amount)
    {
        if (!_proto.TryIndex<CompanyPrototype>(company, out var self) ||
            !_proto.TryIndex<CompanyPrototype>(otherId, out var other))
            return;

        var message = percent > 0
            ? Loc.GetString("company-relation-announce-peace-ransom",
                ("other", CompanyLabel(other.Name)),
                ("percent", percent),
                ("amount", amount))
            : Loc.GetString("company-relation-announce-peace-free", ("other", CompanyLabel(other.Name)));
        if (RelationStatement(statement) is { } words)
            message = Loc.GetString("company-relation-announce-statement", ("message", message), ("statement", words));

        _chat.DispatchGlobalAnnouncement(
            message,
            CompanyLabel(self.Name),
            playSound: true,
            colorOverride: Color.FromHex("#f5d76e"));
    }

    private void AnnounceAllyWar(string victimId, ProtoId<CompanyPrototype> aggressor, IReadOnlyList<string> allyIds)
    {
        if (!_proto.TryIndex<CompanyPrototype>(victimId, out var victim) ||
            !_proto.TryIndex(aggressor, out var aggressorProto))
            return;

        var names = new List<string>();
        foreach (var allyId in allyIds)
        {
            if (_proto.TryIndex<CompanyPrototype>(allyId, out var ally))
                names.Add(CompanyLabel(ally.Name));
        }

        if (names.Count == 0)
            return;

        _chat.DispatchGlobalAnnouncement(
            Loc.GetString("company-relation-announce-ally-war",
                ("aggressor", CompanyLabel(aggressorProto.Name)),
                ("allies", string.Join(", ", names))),
            CompanyLabel(victim.Name),
            playSound: true,
            colorOverride: Color.FromHex("#f5d76e"));
    }

    private void AnnounceRelation(ProtoId<CompanyPrototype> company, string otherId, string messageId, string? statement)
    {
        if (!_proto.TryIndex<CompanyPrototype>(company, out var self) ||
            !_proto.TryIndex<CompanyPrototype>(otherId, out var other))
            return;

        var message = Loc.GetString(messageId, ("other", CompanyLabel(other.Name)));
        if (RelationStatement(statement) is { } words)
            message = Loc.GetString("company-relation-announce-statement", ("message", message), ("statement", words));

        _chat.DispatchGlobalAnnouncement(
            message,
            CompanyLabel(self.Name),
            playSound: true,
            colorOverride: Color.FromHex("#f5d76e"));
    }

    private static string? RelationStatement(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        var words = text.Replace('\r', ' ').Replace('\n', ' ').Trim();
        if (words.Length == 0)
            return null;
        if (words.Length > CompanyOrgLimits.MaxRelationStatementLength)
            words = words[..CompanyOrgLimits.MaxRelationStatementLength];
        return words;
    }
}
