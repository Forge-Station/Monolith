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
    public async Task TurnInAtBoard(EntityUid actor, EntityUid board)
    {
        if (!TryComp<ActorComponent>(actor, out var actorComp))
            return;

        var session = actorComp.PlayerSession;
        if (!_company.TryGetCharacterContext(session.UserId, out var slot, out _) ||
            _company.GetMemberForCharacter(session.UserId, slot) is not { } member ||
            member.Company == "None")
        {
            Deny(actor, "company-job-board-none");
            return;
        }

        if (member.Company == "None")
        {
            Deny(actor, "company-job-board-none");
            return;
        }

        var company = member.Company;
        var hadContract = _company.TryGetContract(company, out _, out _);
        var hadJob = _company.TryGetTakenJob(company, out var reported, out var approved);
        var turnedContract = await TurnInContract(actor, session, company);
        var turnedJob = await CompletePostedJob(actor, session, company, board);
        if (turnedContract || turnedJob)
            return;

        if (hadJob && !approved)
            Deny(actor, reported ? "company-job-await-approval" : "company-job-not-reported-yet");
        else if (!hadContract && !hadJob)
            Deny(actor, "company-job-board-nothing");
    }

    private async Task PostCreditJob(EntityUid actor, ICommonSession session, ProtoId<CompanyPrototype>? company, string? text, int amount)
    {
        if (!CanPostJob(actor, session, company))
            return;

        var error = await _company.TryPostCreditJob(company!.Value, text, amount, session.UserId);
        if (error != null)
            Deny(actor, error, ("cost", CompanyNumbers.Format(amount)));
        else
            _popup.PopupEntity(Loc.GetString("company-job-posted"), actor, actor);
    }

    private async Task PostItemJob(EntityUid actor, ICommonSession session, ProtoId<CompanyPrototype>? company, string? text)
    {
        if (!CanPostJob(actor, session, company))
            return;

        if (!_hands.TryGetActiveItem(actor, out var held) || held is not { } item ||
            HasComp<MobStateComponent>(item) ||
            HasComp<StorageComponent>(item) ||
            HasComp<CompanyVaultComponent>(item) ||
            Prototype(item) is not { } proto)
        {
            Deny(actor, "company-job-item");
            return;
        }

        var count = TryComp<StackComponent>(item, out var stack) ? stack.Count : 1;
        var take = Math.Min(count, CompanyOrgLimits.MaxJobItemCount);
        var error = await _company.TryPostItemJob(company!.Value, text, proto.ID, take, session.UserId);
        if (error != null)
        {
            Deny(actor, error);
            return;
        }

        if (stack != null)
            _stack.SetCount(item, count - take, stack);
        else
            QueueDel(item);

        _popup.PopupEntity(Loc.GetString("company-job-posted"), actor, actor);
    }

    private async Task AcceptJob(EntityUid actor, ICommonSession session, ProtoId<CompanyPrototype>? company, string? jobId)
    {
        if (company == null || _company.GetPermissions(session, company.Value) == CompanyPermission.None)
            return;

        var error = await _company.TryAcceptJob(company.Value, jobId, session.UserId);
        if (error != null)
            Deny(actor, error);
        else
            _popup.PopupEntity(Loc.GetString("company-job-accepted"), actor, actor);
    }

    private async Task ReportJobDone(EntityUid actor, ICommonSession session, ProtoId<CompanyPrototype>? company)
    {
        if (company == null || _company.GetPermissions(session, company.Value) == CompanyPermission.None)
            return;

        var poster = _company.VisibleJobs(company.Value.Id).FirstOrDefault(job => job.TakenByUs)?.PosterId;
        var error = await _company.TryReportJob(company.Value, session.UserId);
        if (error != null)
        {
            Deny(actor, error);
            return;
        }

        _popup.PopupEntity(Loc.GetString("company-job-reported"), actor, actor);
        if (poster != null)
            NotifyCompany(poster, "company-job-reported-notify", CompanyLabelOf(company.Value));
    }

    private async Task ReviewJob(EntityUid actor, ICommonSession session, ProtoId<CompanyPrototype>? company, string? jobId, bool approve)
    {
        if (!CanPostJob(actor, session, company))
            return;

        var (error, taker) = approve
            ? await _company.TryApproveJob(company!.Value, jobId, session.UserId)
            : await _company.TryRejectJob(company!.Value, jobId, session.UserId);
        if (error != null)
        {
            Deny(actor, error);
            return;
        }

        _popup.PopupEntity(Loc.GetString(approve ? "company-job-approved" : "company-job-rejected"), actor, actor);
        if (taker != null)
        {
            NotifyCompany(taker,
                approve ? "company-job-approved-notify" : "company-job-rejected-notify",
                CompanyLabelOf(company.Value));
        }
    }

    private async Task AbandonJob(EntityUid actor, ICommonSession session, ProtoId<CompanyPrototype>? company)
    {
        if (company == null || _company.GetPermissions(session, company.Value) == CompanyPermission.None)
            return;

        var error = await _company.TryAbandonJob(company.Value, session.UserId);
        if (error != null)
            Deny(actor, error);
        else
            _popup.PopupEntity(Loc.GetString("company-job-abandoned"), actor, actor);
    }

    private async Task CancelJob(EntityUid actor, ICommonSession session, ProtoId<CompanyPrototype>? company, string? jobId, EntityUid spawnAt)
    {
        if (!CanPostJob(actor, session, company))
            return;

        var (error, refund) = await _company.TryCancelJob(company!.Value, jobId, session.UserId);
        if (error != null)
        {
            Deny(actor, error);
            return;
        }

        if (refund != null)
            SpawnReward(refund.RewardProto, refund.RewardAmount, spawnAt);

        _popup.PopupEntity(Loc.GetString("company-job-cancelled"), actor, actor);
    }

    private async Task<bool> CompletePostedJob(EntityUid actor, ICommonSession session, ProtoId<CompanyPrototype> company, EntityUid board)
    {
        var job = await _company.TryFinishJob(company, session.UserId);
        if (job == null)
            return false;

        if (job.RewardKind == CompanyJobReward.Items)
        {
            SpawnReward(job.RewardProto, job.RewardAmount, board);
            _popup.PopupEntity(Loc.GetString("company-job-done-items"), actor, actor);
            return true;
        }

        var memberPay = job.RewardAmount * CompanyOrgLimits.MarketMemberPercent / 100;
        var treasuryPay = job.RewardAmount - memberPay;
        if (!TryComp<BankAccountComponent>(actor, out _))
        {
            memberPay = 0;
            treasuryPay = job.RewardAmount;
        }
        else if (memberPay > 0)
        {
            _bank.TryBankDeposit(actor, memberPay, tax: false);
        }

        if (treasuryPay > 0)
            await _company.TryDepositBank(company, treasuryPay, session.UserId);

        _popup.PopupEntity(Loc.GetString("company-job-done-credits",
            ("pay", CompanyNumbers.Format(memberPay)),
            ("treasury", CompanyNumbers.Format(treasuryPay))), actor, actor);
        return true;
    }

    private bool CanPostJob(EntityUid actor, ICommonSession session, ProtoId<CompanyPrototype>? company)
    {
        if (company == null ||
            !_company.HasPermission(session, company.Value, CompanyPermission.PostContracts))
        {
            if (company != null)
                Deny(actor, "company-spend-no-fund-permission");
            return false;
        }

        return true;
    }

    private void SpawnReward(string protoId, int count, EntityUid at)
    {
        if (string.IsNullOrWhiteSpace(protoId) || count < 1 || !Exists(at))
            return;

        var left = count;
        var coordinates = Transform(at).Coordinates;
        while (left > 0)
        {
            var spawned = Spawn(protoId, coordinates);
            if (!TryComp<StackComponent>(spawned, out var stack))
            {
                left--;
                continue;
            }

            var room = _stack.GetMaxCount(spawned);
            var give = Math.Min(left, Math.Max(1, room));
            _stack.SetCount(spawned, give, stack);
            left -= give;
        }
    }
}
