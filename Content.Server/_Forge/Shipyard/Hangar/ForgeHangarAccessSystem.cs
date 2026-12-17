using System.Linq;
using Content.Server._WF.ShipAccess;
using Content.Server.StationRecords;
using Content.Server.StationRecords.Systems;
using Content.Shared._WF.ShipAccess;
using Content.Shared.GameTicking;
using Content.Shared.StationRecords;
using Robust.Server.Player;
using Robust.Shared.Network;

namespace Content.Server._Forge.Shipyard.Hangar;

/// <summary>
/// Carries a ship's allow list across rounds through the account hangar. ID cards and their record keys only exist
/// for one round, so the hangar remembers people by account and character name, and each of them is listed again
/// once that character is in the round with an ID card.
/// </summary>
public sealed partial class ForgeHangarAccessSystem : EntitySystem
{
    /// <summary>Most people one stored vessel remembers, so the account index stays small.</summary>
    public const int MaxTrusted = 32;

    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private StationRecordsSystem _records = default!;
    [Dependency] private WFShipAccessSystem _access = default!;
    [Dependency] private WFShipAccessServerSystem _shipAccess = default!;

    /// <summary>Which account's character each record key was issued to this round.</summary>
    private readonly Dictionary<WFShipAccessKey, (NetUserId User, string Name)> _issued = new();

    public override void Initialize()
    {
        base.Initialize();

        // After the records system, which is what keys the new character's card.
        SubscribeLocalEvent<PlayerSpawnCompleteEvent>(OnPlayerSpawn, after: new[] { typeof(StationRecordsSystem) });
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ => _issued.Clear());
    }

    private void OnPlayerSpawn(PlayerSpawnCompleteEvent args)
    {
        Arrive(args.Player.UserId, args.Profile.Name, args.Mob);
    }

    /// <summary>A player's character entered the round: note their card and list it on ships that remember them.</summary>
    public void Arrive(NetUserId user, string name, EntityUid body)
    {
        if (!_access.TryGetWornCard(body, out var card) || !_access.TryGetKey(card, out var key))
            return;

        _issued[key] = (user, name);

        var query = EntityQueryEnumerator<ForgeHangarTrustedComponent, WFShipAccessComponent>();
        while (query.MoveNext(out var grid, out var trusted, out var access))
        {
            Admit((grid, access), trusted, user, name, body);
        }
    }

    /// <summary>
    /// The people to remember for a ship being stored: everyone on its allow list who can be traced to a player,
    /// and those restored earlier who have not shown up. Console guests are left out, their access is for one round.
    /// </summary>
    public List<HangarTrustedPerson> Capture(EntityUid grid)
    {
        var result = new List<HangarTrustedPerson>();
        if (TryComp<WFShipAccessComponent>(grid, out var access))
        {
            var guest = Loc.GetString("ship-access-label-guest");
            foreach (var entry in access.AllowList)
            {
                if (entry.Label == guest || !TryIdentify(entry.Key, out var user, out var name))
                    continue;

                Add(result, new HangarTrustedPerson
                {
                    UserId = user.UserId,
                    CharacterName = name,
                    Label = entry.Label,
                    Builder = entry.Builder,
                    Doors = DoorsListing(grid, entry.Key),
                });
            }
        }

        if (TryComp<ForgeHangarTrustedComponent>(grid, out var trusted))
        {
            foreach (var person in trusted.Pending)
            {
                Add(result, person);
            }
        }

        return result;
    }

    /// <summary>The ship lock to store with the vessel.</summary>
    public bool? CaptureLock(EntityUid grid)
    {
        return _shipAccess.TryGetLocked(grid, out var locked) ? locked : null;
    }

    /// <summary>
    /// Sets a retrieved ship's lock and takes its remembered people: those in the round are listed now, the rest on
    /// arrival. Door rules and codes need nothing here, they load with the grid.
    /// </summary>
    public void Restore(EntityUid grid, HangarVesselEntry entry)
    {
        if (entry.Locked is { } locked)
            _shipAccess.TrySetLocked(grid, locked, out _);

        var people = entry.Trusted;
        if (people == null || people.Count == 0)
            return;

        var trusted = EnsureComp<ForgeHangarTrustedComponent>(grid);
        trusted.Pending = people.ToList();

        if (!TryComp<WFShipAccessComponent>(grid, out var access))
            return;

        foreach (var session in _player.Sessions)
        {
            if (session.AttachedEntity is { } body)
                Admit((grid, access), trusted, session.UserId, Name(body), body);
        }
    }

    private void Admit(Entity<WFShipAccessComponent> ship, ForgeHangarTrustedComponent trusted, NetUserId user, string name, EntityUid body)
    {
        var index = trusted.Pending.FindIndex(p => p.UserId == user.UserId && p.CharacterName == name);
        if (index < 0 || !_access.TryGetWornCard(body, out var card) || !_access.TryGetKey(card, out var key))
            return;

        var person = trusted.Pending[index];
        // Refused only for the deed card or one already listed; either way there is nothing left to do.
        if (_shipAccess.TryAddCard(ship, card, name, person.Label) && person.Builder)
            _shipAccess.SetBuilder(ship, key, true);

        var children = Transform(ship.Owner).ChildEnumerator;
        while (children.MoveNext(out var child))
        {
            if (HasComp<WFDoorAccessRuleComponent>(child) && person.Doors.Any(door => IsAt(child, door)))
                _shipAccess.SetDoorPlayer(ship, child, key, true);
        }

        trusted.Pending.RemoveAt(index);
    }

    /// <summary>
    /// Finds the player behind a listed key. A key that moved since spawn, as a ship buyer's does, is matched by
    /// the name on its record.
    /// </summary>
    private bool TryIdentify(WFShipAccessKey key, out NetUserId user, out string name)
    {
        if (_issued.TryGetValue(key, out var issued))
        {
            (user, name) = issued;
            return true;
        }

        user = default;
        name = string.Empty;
        if (!_records.TryGetRecord<GeneralStationRecord>(_access.ToRecordKey(key), out var record))
            return false;

        var matches = _issued.Values.Where(v => v.Name == record.Name).Distinct().ToList();
        if (matches.Count != 1)
            return false;

        (user, name) = matches[0];
        return true;
    }

    private List<HangarDoorRef> DoorsListing(EntityUid grid, WFShipAccessKey key)
    {
        var doors = new List<HangarDoorRef>();
        var children = Transform(grid).ChildEnumerator;
        while (children.MoveNext(out var child))
        {
            if (!TryComp<WFDoorAccessRuleComponent>(child, out var rule) || !rule.Players.Contains(key))
                continue;

            var position = Transform(child).LocalPosition;
            doors.Add(new HangarDoorRef { X = position.X, Y = position.Y });
        }

        return doors;
    }

    private bool IsAt(EntityUid door, HangarDoorRef stored)
    {
        var position = Transform(door).LocalPosition;
        return MathF.Abs(position.X - stored.X) < 0.1f && MathF.Abs(position.Y - stored.Y) < 0.1f;
    }

    private static void Add(List<HangarTrustedPerson> list, HangarTrustedPerson person)
    {
        if (list.Count < MaxTrusted && !list.Any(p => p.UserId == person.UserId && p.CharacterName == person.CharacterName))
            list.Add(person);
    }
}
