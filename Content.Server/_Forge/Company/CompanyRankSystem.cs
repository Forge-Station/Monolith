using System.Linq;
using Content.Server._Forge.Access.Systems;
using Content.Server._Mono.Company;
using Content.Server.Access.Components;
using Content.Server.GameTicking.Events;
using Content.Server.Mind;
using Content.Server.Popups;
using Content.Server.Station.Events;
using Content.Shared._Forge.CCVars;
using Content.Shared._Forge.Company;
using Content.Shared._Mono.Company;
using Content.Shared.Access.Components;
using Content.Shared.Administration.Logs;
using Content.Shared.Database;
using Content.Shared.Ghost;
using Content.Shared.Inventory;
using Content.Shared.PDA;
using Content.Shared.Roles;
using Content.Shared.Roles.Jobs;
using Robust.Server.Player;
using Robust.Shared.Configuration;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Server._Forge.Company;

/// <summary>
/// Keeps jobs that company ranks hand out from characters without the rank.
/// </summary>
public sealed partial class CompanyRankSystem : EntitySystem
{
    [Dependency] private CompanyManager _company = default!;
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private ISharedAdminLogManager _adminLog = default!;
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private SharedJobSystem _jobs = default!;
    [Dependency] private MindSystem _mind = default!;
    [Dependency] private PopupSystem _popup = default!;
    [Dependency] private JobReassignmentSystem _reassignment = default!;
    [Dependency] private CompanySystem _companySystem = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<StationJobsGetCandidatesEvent>(OnStationJobsGetCandidates);
        SubscribeLocalEvent<IsJobAllowedEvent>(OnIsJobAllowed);
        SubscribeLocalEvent<GetDisallowedJobsEvent>(OnGetDisallowedJobs);
    }

    /// <summary>Whether the player's selected character may take the job, as far as ranks go.</summary>
    public bool IsAllowed(NetUserId userId, ProtoId<JobPrototype> job)
    {
        if (!_config.GetCVar(ForgeCCVars.CompanyRanks))
            return true;

        var member = _company.TryGetCharacterContext(userId, out var slot, out _)
            ? _company.GetMemberForCharacter(userId, slot)
            : null;

        return CompanyRanks.Check(
            _prototypes,
            job,
            member?.Company.Id,
            member?.Owner ?? false,
            member?.RoleId) == CompanyRankDenial.None;
    }

    /// <summary>
    /// Moves a member who is on duty in this company to the job of their new rank: job, ID, access, records.
    /// A player on a civilian job, or appointed by admins to one, is left as they are.
    /// </summary>
    public void ApplyRankInRound(
        NetUserId userId,
        ProtoId<CompanyPrototype> company,
        int slot,
        Guid? previousRole,
        Guid roleId)
    {
        if (!_config.GetCVar(ForgeCCVars.CompanyRanks) || previousRole == roleId)
            return;

        if (NewJob(company, previousRole, roleId) is not { } jobId)
            return;

        if (!_player.TryGetSessionById(userId, out var session) ||
            session.AttachedEntity is not { } mob ||
            HasComp<GhostComponent>(mob) ||
            !_company.TryGetCharacterContext(userId, out var selected, out _) ||
            selected != slot)
        {
            return;
        }

        // Whitelisted jobs are handed out by admins, a rank does not take them away.
        if (!_mind.TryGetMind(mob, out var mindId, out _) ||
            !_jobs.MindTryGetJob(mindId, out var current) ||
            current.AssignedCompany != company ||
            current.Whitelisted ||
            current.ID == jobId.Id)
        {
            return;
        }

        // The card in the ID slot only: a card in hand may well be someone else's.
        if (!_reassignment.TryApplyToEntity(mob, jobId, syncCurrentIdCard: false, ignoreDemographicRequirements: true))
            return;

        if (_inventory.TryGetSlotEntity(mob, "id", out var slotItem))
        {
            var card = TryComp<PdaComponent>(slotItem, out var pda) && pda.ContainedId is { } contained
                ? contained
                : slotItem.Value;

            if (TryComp<IdCardComponent>(card, out var idCard) &&
                !HasComp<AgentIDCardComponent>(card) &&
                idCard.FullName == Name(mob))
            {
                _reassignment.TryApplyToIdCard(card, jobId, idCard: idCard);
            }
        }

        // The job replaced the card's access, company doors come back on top.
        _companySystem.ApplyCompanyAccessTags(mob, company, session);

        var name = _prototypes.Index(jobId).LocalizedName;
        _popup.PopupEntity(Loc.GetString("company-rank-applied", ("job", name)), mob, mob);
        _adminLog.Add(LogType.Action, LogImpact.Medium,
            $"{ToPrettyString(mob):player} was moved from job {current.ID} to {jobId} by a company rank change");
    }

    /// <summary>The job a change between these roles leads to, or null when neither is a rank.</summary>
    private ProtoId<JobPrototype>? NewJob(ProtoId<CompanyPrototype> company, Guid? previousRole, Guid roleId)
    {
        if (CompanyRanks.TryGetRank(_prototypes, roleId, out var rank))
            return rank!.Job;

        if (!CompanyRanks.TryGetRank(_prototypes, previousRole, out var previous))
            return null;

        var entry = _prototypes.EnumeratePrototypes<CompanyRankPrototype>()
            .FirstOrDefault(r => r.Entry && r.Company == company);
        return entry?.Job ?? previous!.DemotedJob;
    }

    private void OnStationJobsGetCandidates(ref StationJobsGetCandidatesEvent ev)
    {
        for (var i = ev.Jobs.Count - 1; i >= 0; i--)
        {
            if (!IsAllowed(ev.Player, ev.Jobs[i]))
                ev.Jobs.RemoveSwap(i);
        }
    }

    private void OnIsJobAllowed(ref IsJobAllowedEvent ev)
    {
        if (!IsAllowed(ev.Player.UserId, ev.JobId))
            ev.Cancelled = true;
    }

    private void OnGetDisallowedJobs(ref GetDisallowedJobsEvent ev)
    {
        foreach (var rank in _prototypes.EnumeratePrototypes<CompanyRankPrototype>())
        {
            foreach (var job in rank.Jobs)
            {
                if (!IsAllowed(ev.Player.UserId, job))
                    ev.Jobs.Add(job);
            }
        }
    }
}
