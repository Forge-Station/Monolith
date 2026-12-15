using System.Threading.Tasks;
using Content.Shared._Forge.Company;
using Content.Shared._Mono.Company;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._Forge.Company;

/// <summary>Goal fundraisers, and taken jobs that run out of time.</summary>
public sealed partial class CompanyManagementCartridgeSystem
{
    private static readonly TimeSpan JobExpiryCheck = TimeSpan.FromSeconds(10);
    private TimeSpan _nextJobExpiryCheck;
    private bool _expiringJobs;

    [Dependency] private IGameTiming _timing = default!;

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.RealTime;
        if (now < _nextJobExpiryCheck || _expiringJobs)
            return;

        _nextJobExpiryCheck = now + JobExpiryCheck;
        ExpireJobs();
    }

    private async void ExpireJobs()
    {
        // async void: an exception here would otherwise vanish without a log line.
        _expiringJobs = true;
        try
        {
            foreach (var (poster, taker) in await _company.ExpireJobs())
            {
                NotifyCompany(taker, "company-job-expired-taker", CompanyLabelOf(poster));
                NotifyCompany(poster, "company-job-expired-poster", CompanyLabelOf(taker));
            }
        }
        catch (Exception e)
        {
            Log.Error($"Company job expiry failed: {e}");
        }
        finally
        {
            _expiringJobs = false;
        }
    }

    private async Task HandleFundraiser(EntityUid actor, ICommonSession session, ProtoId<CompanyPrototype>? company, CompanyManagementUiMessageEvent msg)
    {
        if (company == null)
            return;

        switch (msg.Action)
        {
            case CompanyManagementUiAction.StartFundraiser:
            {
                if (!_company.HasPermission(session, company.Value, CompanyPermission.FundProjects))
                    return;

                var error = await _company.TryStartFundraiser(company.Value, msg.Text, session.UserId);
                if (error != null)
                {
                    Deny(actor, error);
                    return;
                }

                _popup.PopupEntity(Loc.GetString("company-fund-started"), actor, actor);
                NotifyCompany(company.Value.Id, "company-fund-started-notify", ("goal", ProjectName(msg.Text)));
                break;
            }

            case CompanyManagementUiAction.CancelFundraiser:
            {
                if (!_company.HasPermission(session, company.Value, CompanyPermission.FundProjects))
                    return;

                var error = await _company.TryCancelFundraiser(company.Value, session.UserId);
                Deny(actor, error ?? "company-fund-cancelled");
                break;
            }

            case CompanyManagementUiAction.FinishFundraiser:
            {
                if (!_company.HasPermission(session, company.Value, CompanyPermission.FundProjects))
                    return;

                _company.TryGetFundraiser(company.Value, out var goal, out _, out _);
                var error = await _company.TryFinishFundraiser(company.Value, session.UserId);
                if (error != null)
                {
                    DenySpendFailed(actor, company.Value, (int) _company.FundraiserRemaining(company.Value));
                    return;
                }

                NotifyCompany(company.Value.Id, "company-fund-completed", ("goal", ProjectName(goal)));
                break;
            }

            case CompanyManagementUiAction.PledgeFundraiser:
                await Pledge(actor, session, company.Value, msg.Amount);
                break;
        }
    }

    /// <summary>Moves money from the member's own account into the pool, never more than the goal still needs.</summary>
    private async Task Pledge(EntityUid actor, ICommonSession session, ProtoId<CompanyPrototype> company, int requested)
    {
        if (_company.GetPermissions(session, company) == CompanyPermission.None)
            return;

        if (!_company.TryGetFundraiser(company, out var goal, out _, out _))
        {
            Deny(actor, "company-fund-none");
            return;
        }

        var amount = (int) Math.Min(requested, _company.FundraiserRemaining(company));
        if (amount <= 0 || requested > CompanyOrgLimits.MaxBankTransaction)
        {
            Deny(actor, "company-fund-amount");
            return;
        }

        var bankLock = GetActorBankLock(session.UserId.UserId);
        await bankLock.WaitAsync();
        try
        {
            if (!_bank.TryBankWithdraw(actor, amount))
            {
                Deny(actor, "company-fund-no-money");
                return;
            }

            var (error, completed) = await _company.TryPledge(company, session.UserId, Name(actor), amount);
            if (error != null)
            {
                _bank.TryBankDeposit(actor, amount, tax: false);
                Deny(actor, error);
                return;
            }

            _popup.PopupEntity(Loc.GetString("company-fund-pledged", ("amount", CompanyNumbers.Format(amount))), actor, actor);
            if (completed)
                NotifyCompany(company.Id, "company-fund-completed", ("goal", ProjectName(goal)));
        }
        finally
        {
            bankLock.Release();
        }
    }

    private string ProjectName(string? projectId)
    {
        return projectId != null && _proto.TryIndex<CompanyProjectPrototype>(projectId, out var project)
            ? Loc.GetString(project.Name)
            : projectId ?? string.Empty;
    }
}
