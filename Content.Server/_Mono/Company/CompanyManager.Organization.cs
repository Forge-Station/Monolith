using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Content.Server.Database;
using Content.Shared._Forge.Company;
using Content.Shared._Mono.Company;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Server._Mono.Company;

public readonly record struct CompanyPeaceOutcome(bool Ok, bool Concluded, int Percent, int Amount);

public enum CompanyAllianceFail : byte
{
    None,
    Invalid,
    AtWar,
    Cooldown,
    NoFunds,
    TheirNoFunds,
}

public readonly record struct CompanyAllianceOutcome(bool Ok, bool Concluded, bool AlreadyOffered, CompanyAllianceFail Fail);

public readonly record struct CompanyRelationResult(bool Ok, IReadOnlyList<string> JoinedAllies);

public sealed partial class CompanyManager
{
    private readonly Dictionary<string, List<CompanyRole>> _roles = new();
    private readonly Dictionary<string, int> _bankBalances = new();
    private readonly Dictionary<string, bool> _recruitingOpen = new();
    private readonly Dictionary<string, string> _bulletins = new();
    private readonly Dictionary<string, List<CompanyRelation>> _relations = new();
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _bankLocks = new();
    private readonly Dictionary<(string Company, Guid Actor), TimeSpan> _inviteCooldowns = new();
    private readonly Dictionary<(string Company, Guid Actor), TimeSpan> _relationCooldowns = new();
    private readonly Dictionary<(string Company, string Other), (bool Free, int Percent)> _peace = new();
    private readonly HashSet<(string From, string To)> _allianceOffers = new();
    // Mirrors company_war_starts. A war declared before that table existed has no row, so peace talks are open.
    private readonly Dictionary<(string A, string B), DateTime> _warStarts = new();
    private readonly HashSet<string> _noAutoJoinAllyWars = new();
    private readonly SemaphoreSlim _diplomacy = new(1, 1);

    [Dependency] private readonly IGameTiming _timing = default!;

    private SemaphoreSlim GetBankLock(string companyId) =>
        _bankLocks.GetOrAdd(companyId, static _ => new SemaphoreSlim(1, 1));

    private bool CheckCooldown(Dictionary<(string Company, Guid Actor), TimeSpan> map, string company, Guid actor, int seconds)
    {
        var key = (company, actor);
        var now = _timing.CurTime;
        if (map.TryGetValue(key, out var next) && now < next)
            return false;

        map[key] = now + TimeSpan.FromSeconds(seconds);
        return true;
    }

    private async Task LoadOrganizationData()
    {
        foreach (var proto in _proto.EnumeratePrototypes<CompanyPrototype>())
        {
            if (proto.ID == "None")
                continue;

            await _db.EnsureDefaultCompanyRole(proto.ID, RedundantPresets(proto.ID)); // Forge-Change: company ranks
            await _db.EnsureCompanyBankAccount(proto.ID);

            _roles[proto.ID] = await _db.GetCompanyRoles(proto.ID);
            await EnsureRankRoles(proto.ID); // Forge-Change: company ranks
            await RemoveRedundantPresets(proto.ID); // Forge-Change
            if (_companies.TryGetValue(proto.ID, out var companyMembers))
            {
                foreach (var member in companyMembers.Where(member => member.Owner).ToList())
                    ApplyPresetRole(proto.ID, member, CompanyRolePresets.Leader);
            }

            _bankBalances[proto.ID] = await _db.GetCompanyBankBalance(proto.ID);
            _recruitingOpen[proto.ID] = false;
            _bulletins[proto.ID] = await _db.GetCompanyBulletin(proto.ID);
            _relations[proto.ID] = await _db.GetCompanyRelations(proto.ID);
        }

        foreach (var (companyId, open) in await _db.GetAllCompanyRecruitingOpen())
            _recruitingOpen[companyId] = open;

        await _db.EnsureCompanyPeaceTable();
        foreach (var term in await _db.GetCompanyPeaceTerms())
            _peace[(term.CompanyId, term.OtherId)] = (term.FreeOffer, term.RansomPercent);

        await _db.EnsureCompanyWarTable();
        foreach (var row in await _db.GetCompanyWarStarts())
            _warStarts[WarKey(row.CompanyA, row.CompanyB)] = DateTimeOffset.FromUnixTimeSeconds(row.StartedUnix).UtcDateTime;

        await _db.EnsureCompanyAllianceTable();
        foreach (var offer in await _db.GetCompanyAllianceOffers())
            _allianceOffers.Add((offer.CompanyId, offer.OtherId));

        await _db.EnsureCompanyAllyWarTable();
        foreach (var row in await _db.GetCompanyAllyWars())
        {
            if (!row.AutoJoin)
                _noAutoJoinAllyWars.Add(row.CompanyId);
        }

        await LoadDevelopment();
        await LoadJobs();
        await LoadCompanyExtras();

        // Clean leftover resolved invite rows from older builds.
        await _db.PurgeResolvedCompanyInvitations();
    }

}
