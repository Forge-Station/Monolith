using Content.Server._Mono.Company;
using Content.Server._WG.ShipAccess;
using Content.Server.Shuttles.Components;
using Content.Shared._Forge.Company;
using Content.Shared._Forge.Shuttles.Components;
using Content.Shared._Mono.Company;
using Content.Shared._WG.ShipAccess;
using Robust.Server.Player;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._Forge.Shuttles.Systems;

/// <summary>
/// Gives a captured POI's doors to the company that holds it, through the ship access module: the capture leader
/// and members allowed to configure doors manage them from the capture console, and every member's card opens
/// them in Company mode. When the POI changes hands or falls to nobody, its doors get their own access back.
/// A faction base still held by the company that started the round with it keeps its mapped job access, so a
/// recruit does not open the commanding officer's locker just by belonging to that faction.
/// </summary>
public sealed class PoiDoorAccessSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPlayerManager _players = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private CompanyManager _companies = default!;
    [Dependency] private WGShipAccessSystem _access = default!;
    [Dependency] private WGShipAccessServerSystem _shipAccess = default!;

    private static readonly TimeSpan SyncInterval = TimeSpan.FromSeconds(2);

    /// <summary>The company each POI grid's doors were last handed to.</summary>
    private readonly Dictionary<EntityUid, string> _owners = new();
    private TimeSpan _nextSync;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<PoiCaptureComponent, ComponentShutdown>(OnShutdown);
    }

    private void OnShutdown(Entity<PoiCaptureComponent> ent, ref ComponentShutdown args)
    {
        _owners.Remove(ent);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_timing.CurTime < _nextSync)
            return;
        _nextSync = _timing.CurTime + SyncInterval;

        var members = CollectMembers();
        var query = EntityQueryEnumerator<PoiCaptureComponent>();
        while (query.MoveNext(out var grid, out var capture))
        {
            Sync(grid, capture, members);
        }
    }

    private void Sync(EntityUid grid, PoiCaptureComponent capture, Dictionary<string, List<(ICommonSession Session, EntityUid Mob)>> members)
    {
        var owner = capture.CurrentOwnerCompanyId;
        var owned = owner != "None" && _proto.TryIndex<CompanyPrototype>(owner, out _);
        var previous = _owners.GetValueOrDefault(grid);

        if (previous != null && previous != owner)
        {
            // New hands, or nobody's: the doors forget the last company's people, rules and codes.
            _shipAccess.ClearForResale(grid);
            _owners.Remove(grid);
        }

        if (!owned)
            return;

        // Forge-Change-Start: a faction base held by its own company keeps the access mapped on its doors and lockers.
        // Company mode would write every member's card onto those readers, and a card key opens a reader whatever
        // job access it carries.
        if (KeepsMappedAccess(grid, owner))
        {
            if (_owners.Remove(grid) || HasComp<WFShipAccessComponent>(grid))
                _shipAccess.ClearForResale(grid);
            return;
        }
        // Forge-Change-End

        var editors = new HashSet<NetUserId>();
        if (capture.CaptureLeaderUserId is { } leader)
            editors.Add(leader);

        var keys = new List<WGShipAccessKey>();
        if (members.TryGetValue(owner, out var list))
        {
            foreach (var (session, mob) in list)
            {
                if (_access.TryGetWornCard(mob, out var card) && _access.TryGetKey(card, out var key))
                    keys.Add(key);
                if (_companies.HasPermission(session, owner, CompanyPermission.ConfigureDoors))
                    editors.Add(session.UserId);
            }
        }

        var name = _proto.TryIndex<CompanyPrototype>(owner, out var proto) ? proto.Name : owner;
        _shipAccess.SyncPoiOwner(grid, owner, name, editors, keys);
        _owners[grid] = owner;
    }

    /// <summary>A round-start faction base keeps its mapped access while the company that began with it still holds it.</summary>
    private bool KeepsMappedAccess(EntityUid grid, string owner)
    {
        return TryComp<PoiCaptureRoundstartComponent>(grid, out var roundstart)
            && roundstart.OwnerCompanyId.Id == owner;
    }

    /// <summary>In-game players by the company their character belongs to.</summary>
    private Dictionary<string, List<(ICommonSession Session, EntityUid Mob)>> CollectMembers()
    {
        var result = new Dictionary<string, List<(ICommonSession, EntityUid)>>();
        foreach (var session in _players.Sessions)
        {
            if (session.AttachedEntity is not { } mob || !TryComp<CompanyComponent>(mob, out var company))
                continue;

            var id = company.CompanyName.Id;
            if (string.IsNullOrEmpty(id) || id == "None")
                continue;

            if (!result.TryGetValue(id, out var list))
                result[id] = list = new List<(ICommonSession, EntityUid)>();
            list.Add((session, mob));
        }

        return result;
    }
}
