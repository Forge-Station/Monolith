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

public sealed partial class CompanyManagementCartridgeSystem : EntitySystem
{
    [Dependency] private CartridgeLoaderSystem _cartridgeLoader = default!;
    [Dependency] private CompanyManager _company = default!;
    [Dependency] private BankSystem _bank = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private IPlayerLocator _locator = default!;
    [Dependency] private CompanySystem _companySystem = default!;
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private ChatSystem _chat = default!;
    [Dependency] private CompanyVaultSystem _vault = default!;
    [Dependency] private Content.Server._Forge.Shipyard.Demand.ShipDemandSystem _demand = default!;

    /// <summary>
    /// Serializes personal↔company bank transfers per player to prevent double-spend races.
    /// </summary>
    private readonly ConcurrentDictionary<Guid, SemaphoreSlim> _actorBankLocks = new();

    private SemaphoreSlim GetActorBankLock(Guid userId) =>
        _actorBankLocks.GetOrAdd(userId, static _ => new SemaphoreSlim(1, 1));

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<CompanyManagementCartridgeComponent, CartridgeMessageEvent>(OnUiMessage);
        SubscribeLocalEvent<CompanyManagementCartridgeComponent, CartridgeUiReadyEvent>(OnUiReady);
    }

    private void OnUiReady(EntityUid uid, CompanyManagementCartridgeComponent component, CartridgeUiReadyEvent args)
    {
        if (!TryGetLoaderActor(args.Loader, out var actor))
            return;

        if (TryGetActorSession(actor, out var session))
            _companySystem.TryApplyMembershipToSession(session);

        UpdateUi(uid, args.Loader, actor);
    }

    private async void OnUiMessage(EntityUid uid, CompanyManagementCartridgeComponent component, CartridgeMessageEvent args)
    {
        // async void: an exception here would otherwise vanish without a log line.
        try
        {
            await HandleUiMessage(uid, args);
        }
        catch (Exception e)
        {
            Log.Error($"Company PDA action failed: {e}");
        }
    }

    private async Task HandleUiMessage(EntityUid uid, CartridgeMessageEvent args)
    {
        if (args is not CompanyManagementUiMessageEvent msg)
            return;

        if (!TryGetActorSession(args.Actor, out var session))
            return;

        var company = ResolveActorCompany(args.Actor);

        switch (msg.Action)
        {
            case CompanyManagementUiAction.Refresh:
            case CompanyManagementUiAction.FoundOutpost:
                break;

            case CompanyManagementUiAction.BankDeposit:
            case CompanyManagementUiAction.BankWithdraw:
                await HandleBank(args.Actor, session, company, msg);
                break;

            case CompanyManagementUiAction.SetRelation:
            case CompanyManagementUiAction.SetAutoJoinAllyWars:
            case CompanyManagementUiAction.OfferAlliance:
            case CompanyManagementUiAction.WithdrawAlliance:
            case CompanyManagementUiAction.ClearRelation:
            case CompanyManagementUiAction.OfferFreePeace:
            case CompanyManagementUiAction.SetPeaceRansom:
            case CompanyManagementUiAction.AcceptPeaceRansom:
            case CompanyManagementUiAction.DeclineAlliance:
            case CompanyManagementUiAction.DeclinePeace:
                await HandleDiplomacy(args.Actor, session, company, msg);
                break;

            case CompanyManagementUiAction.SetBulletin:
            case CompanyManagementUiAction.InvitePlayer:
            case CompanyManagementUiAction.AcceptInvite:
            case CompanyManagementUiAction.DeclineInvite:
            case CompanyManagementUiAction.CancelInvite:
            case CompanyManagementUiAction.KickMember:
            case CompanyManagementUiAction.SetRecruitingOpen:
            case CompanyManagementUiAction.LeaveCompany:
                await HandleMembers(args.Actor, session, company, msg);
                break;

            case CompanyManagementUiAction.CreateRole:
            case CompanyManagementUiAction.UpdateRole:
            case CompanyManagementUiAction.DeleteRole:
            case CompanyManagementUiAction.AssignRole:
                await HandleRoles(args.Actor, session, company, msg);
                break;

            case CompanyManagementUiAction.OpenVault:
            case CompanyManagementUiAction.BuyProject:
            case CompanyManagementUiAction.BuySupply:
            case CompanyManagementUiAction.BuyShip:
            case CompanyManagementUiAction.AcceptContract:
            case CompanyManagementUiAction.FundContract:
            case CompanyManagementUiAction.TurnInContract:
            case CompanyManagementUiAction.PostCreditJob:
            case CompanyManagementUiAction.PostItemJob:
            case CompanyManagementUiAction.AcceptJob:
            case CompanyManagementUiAction.AbandonJob:
            case CompanyManagementUiAction.CancelJob:
            case CompanyManagementUiAction.CancelContract:
            case CompanyManagementUiAction.ReportJobDone:
            case CompanyManagementUiAction.ApproveJob:
            case CompanyManagementUiAction.RejectJob:
                await HandleOperations(args.Actor, session, company, msg);
                break;

            case CompanyManagementUiAction.StartFundraiser:
            case CompanyManagementUiAction.CancelFundraiser:
            case CompanyManagementUiAction.PledgeFundraiser:
            case CompanyManagementUiAction.FinishFundraiser:
                await HandleFundraiser(args.Actor, session, company, msg);
                break;
        }

        UpdateUi(uid, GetEntity(args.LoaderUid), args.Actor);
    }

    private async void UpdateUi(EntityUid cartridge, EntityUid loader, EntityUid actor)
    {
        try
        {
            await UpdateUiAsync(cartridge, loader, actor);
        }
        catch (Exception e)
        {
            Log.Error($"Company PDA state update failed: {e}");
        }
    }

    private async Task UpdateUiAsync(EntityUid cartridge, EntityUid loader, EntityUid actor)
    {
        if (!TryGetActorSession(actor, out var session))
            return;

        var company = ResolveActorCompany(actor);
        var state = new CompanyManagementUiState();

        // Always show incoming invites
        state.Invitations = await _company.GetInvitationDatas(session.UserId, company);

        if (company == null || !_proto.TryIndex(company.Value, out var companyProto))
        {
            state.HasCompany = false;
            _cartridgeLoader.UpdateCartridgeUiState(loader, state);
            return;
        }

        // For non-whitelisted companies, auto-treat profile affiliation as enough for read-only if not member
        var isMember = false;
        var isOwner = false;
        if (_company.TryGetCharacterContext(session.UserId, out var charSlot, out _))
        {
            var charMember = _company.GetCompanyMember(company.Value, session.UserId, charSlot);
            isMember = charMember != null;
            isOwner = charMember is { Owner: true };
        }
        else
        {
            // No selected character context — deny membership/owner for UI.
            isMember = false;
            isOwner = false;
        }

        // Whitelisted companies require membership for the selected character.
        if (!isMember && companyProto.Whitelisted)
        {
            state.HasCompany = false;
            _cartridgeLoader.UpdateCartridgeUiState(loader, state);
            return;
        }

        state.HasCompany = true;
        state.CompanyId = company.Value;
        state.CompanyName = companyProto.Name;
        state.IsOwner = isOwner;
        state.LeaderName = _company.GetLeaderCharacterName(company.Value)
            ?? Loc.GetString("company-pda-leader-none");
        state.RecruitingOpen = _company.IsRecruitingOpen(company.Value);
        state.Permissions = isMember
            ? _company.GetPermissions(session, company.Value)
            : CompanyPermission.None;
        state.AccessTier = isMember
            ? _company.GetAccessTier(session.UserId, company.Value)
            : CompanyAccessTier.None;
        state.Bulletin = _company.GetBulletin(company.Value);
        state.BankBalance = _company.GetBankBalance(company.Value);
        state.VaultSlots = _vault.GetSlots(company.Value.Id);
        state.AtWar = _company.IsAtWar(company.Value);
        state.SpendableBalance = _company.GetSpendableBalance(company.Value);
        state.WarReserve = CompanyOrgLimits.WarTreasuryReserve;
        state.PersonalBalance = TryComp<BankAccountComponent>(actor, out var bank) ? bank.Balance : 0;
        state.MemberCount = _company.GetCompanyMembers(company.Value).Count;
        state.Relations = _company.GetRelationDatas(company.Value);
        state.AutoJoinAllyWars = _company.AutoJoinsAllyWars(company.Value);
        state.Roles = _company.GetRoleDatas(company.Value);
        state.Logs = (state.Permissions & CompanyPermission.ViewLogs) != 0 || isOwner
            ? await _company.GetLogDatas(company.Value)
            : new();
        state.Roster = BuildRoster(company.Value);
        state.InviteableCompanies = _proto.EnumeratePrototypes<CompanyPrototype>()
            .Where(c => c.ID != "None" && c.ID != company.Value.Id && !c.Hidden)
            .OrderBy(c => c.Name)
            .Select(c => new CompanyPickerEntry
            {
                Id = c.ID,
                Name = c.Name,
                Description = c.Description,
                Note = c.Note,
                Color = c.Color,
                IconId = c.Icon?.Id,
                MemberCount = _company.GetCompanyMembers(c.ID).Count,
                JobsDone = _company.GetJobRecord(c.ID).Done,
                JobsFailed = _company.GetJobRecord(c.ID).Failed,
            })
            .ToList();

        state.CompanyIconId = companyProto.Icon?.Id;
        state.CompanyColor = companyProto.Color;
        state.OnlineCount = state.Roster.Count(member => member.Online);
        var visible = state.InviteableCompanies.Select(c => c.Id).ToHashSet();
        visible.Add(company.Value.Id);
        state.WorldRelations = _company.GetWorldRelations()
            .Where(rel => visible.Contains(rel.CompanyA) && visible.Contains(rel.CompanyB))
            .ToList();

        FillDevelopment(state, company.Value, isOwner);
        state.Jobs = _company.VisibleJobs(company.Value.Id).ToList();
        (state.JobsDone, state.JobsFailed) = _company.GetJobRecord(company.Value.Id);
        if (_company.TryGetFundraiser(company.Value, out var fundGoal, out var fundPool, out var pledges))
        {
            state.FundraiserProject = fundGoal;
            state.FundraiserPool = (int) Math.Min(fundPool, int.MaxValue);
            state.FundraiserPledges = pledges
                .OrderByDescending(p => p.Amount)
                .Select(p => new CompanyPledgeData { Name = p.Name, Amount = (int) Math.Min(p.Amount, int.MaxValue) })
                .ToList();
        }

        _cartridgeLoader.UpdateCartridgeUiState(loader, state);
    }

    private List<CompanyMemberData> BuildRoster(ProtoId<CompanyPrototype> company)
    {
        var roster = new List<CompanyMemberData>();
        var onlineByUser = new Dictionary<Guid, (string CharName, bool Online)>();

        var query = EntityQueryEnumerator<CompanyComponent, ActorComponent, MetaDataComponent>();
        while (query.MoveNext(out var uid, out var companyComp, out var actor, out var meta))
        {
            if (companyComp.CompanyName != company)
                continue;

            onlineByUser[actor.PlayerSession.UserId.UserId] = (
                Identity.Name(uid, EntityManager),
                true);
        }

        foreach (var member in _company.GetCompanyMembers(company))
        {
            var role = _company.ResolveRole(company, member.RoleId);
            onlineByUser.TryGetValue(member.PlayerUserId, out var online);
            roster.Add(new CompanyMemberData
            {
                PlayerUserId = member.PlayerUserId,
                CharacterSlot = member.CharacterSlot,
                PlayerName = member.LastSeenUserName,
                Owner = member.Owner,
                RoleId = member.RoleId ?? role?.Id,
                RoleName = role?.Name ?? "Member",
                AccessTier = member.Owner
                    ? CompanyAccessTier.High
                    : (CompanyAccessTier)(role?.AccessTier ?? (int)CompanyAccessTier.Low),
                Online = online.Online,
                CharacterName = string.IsNullOrWhiteSpace(online.CharName)
                    ? member.CharacterName
                    : online.CharName,
            });
        }

        // Also include online affiliated players who may not be in whitelist (open companies)
        foreach (var (userId, info) in onlineByUser)
        {
            if (roster.Any(r => r.PlayerUserId == userId))
                continue;

            roster.Add(new CompanyMemberData
            {
                PlayerUserId = userId,
                PlayerName = info.CharName,
                Owner = false,
                RoleName = "Affiliate",
                AccessTier = CompanyAccessTier.Low,
                Online = true,
                CharacterName = info.CharName,
            });
        }

        return roster;
    }

    private ProtoId<CompanyPrototype>? ResolveActorCompany(EntityUid actor)
    {
        // Prefer character-bound membership so PDA works even before the doll was synced.
        if (TryComp<ActorComponent>(actor, out var actorComp) &&
            _company.TryGetCharacterContext(actorComp.PlayerSession.UserId, out var slot, out _))
        {
            var membership = _company.GetMemberForCharacter(actorComp.PlayerSession.UserId, slot);
            if (membership != null && membership.Value.Company != "None")
                return membership.Value.Company;
        }

        if (!TryComp<CompanyComponent>(actor, out var company) || company.CompanyName == "None")
            return null;
        return company.CompanyName;
    }

    private bool TryGetActorSession(EntityUid actor, out ICommonSession session)
    {
        session = default!;
        if (!TryComp<ActorComponent>(actor, out var actorComp))
            return false;
        session = actorComp.PlayerSession;
        return true;
    }

    private bool TryGetLoaderActor(EntityUid loader, out EntityUid actor)
    {
        actor = default;
        if (TryComp<PdaComponent>(loader, out var pda) && pda.PdaOwner is { } owner && Exists(owner))
        {
            actor = owner;
            return true;
        }

        if (TryComp<ActivatableUIComponent>(loader, out var ui) && ui.CurrentSingleUser is { } user)
        {
            actor = user;
            return true;
        }

        return false;
    }

    private (string, object) CompanyLabelOf(ProtoId<CompanyPrototype> company)
    {
        return ("other", _proto.TryIndex(company, out var proto) ? CompanyLabel(proto.Name) : company.Id);
    }

    private string CompanyLabel(string name)
    {
        return Loc.TryGetString(name, out var localized) && !string.IsNullOrWhiteSpace(localized)
            ? localized
            : name;
    }
}
