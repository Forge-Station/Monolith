using Content.Server._Forge.Shipyard.Hangar;
using Content.Server._NF.Shipyard.Systems;
using Content.Shared._Forge.CCVars;
using Content.Shared._Forge.RoundSetup;
using Content.Shared._NF.Shipyard.Prototypes;
using Content.Shared._WF.RoundSetup;
using Robust.Shared.Enums;
using Robust.Shared.Network;
using Robust.Shared.Player;

namespace Content.Server._WF.RoundSetup;

/// <summary>
/// Forge: launches a vessel from the player's account hangar as a Crew Setup ship crew. The crew is a WF
/// "hangar" crew (<see cref="Lobby.HangarLicence"/> set), so every existing hangar branch applies: the design is
/// fixed and nobody pays. The ship scenario loads the stored grid instead of the design's map.
/// </summary>
public sealed partial class WFRoundSetupSystem
{
    [Dependency] private ShuttleHangarStorageSystem _forgeHangarStorage = default!;
    [Dependency] private ShipyardSystem _forgeShipyard = default!;

    /// <summary>The compressed grid sent for a preview is capped like the console download.</summary>
    private const int ForgeHangarPreviewMaxBytes = 16 * 1024 * 1024;

    private readonly Dictionary<NetUserId, TimeSpan> _forgeHangarNextPreview = new();

    private void InitializeForgeHangar()
    {
        SubscribeNetworkEvent<ForgeHangarCrewListRequestEvent>(OnForgeHangarList);
        SubscribeNetworkEvent<ForgeHangarCrewCreateEvent>(OnForgeHangarCreate);
        SubscribeNetworkEvent<ForgeHangarPreviewRequestEvent>(OnForgeHangarPreview);
    }

    private bool ForgeHangarEnabled => _demoConfig.GetCVar(ForgeCCVars.HangarEnabled);

    private void OnForgeHangarList(ForgeHangarCrewListRequestEvent msg, EntitySessionEventArgs args)
    {
        var session = args.SenderSession;
        var enabled = ForgeHangarEnabled;
        var vessels = enabled ? _forgeShipyard.GetHangarEntries(session.UserId) : new();
        RaiseNetworkEvent(new ForgeHangarCrewListEvent(vessels, enabled), session.Channel);
    }

    private void OnForgeHangarCreate(ForgeHangarCrewCreateEvent msg, EntitySessionEventArgs args)
    {
        var session = args.SenderSession;
        var user = session.UserId;
        if (_nextRequest.TryGetValue(user, out var next) && next > _timing.CurTime)
            return;
        _nextRequest[user] = _timing.CurTime + TimeSpan.FromMilliseconds(150);
        Watch(user);
        if (session.Status != SessionStatus.InGame || !_userDb.IsLoadComplete(session))
            return;

        if (TryCreateForgeHangarCrew(session, msg, out var error))
        {
            SendState(session);
            Broadcast();
        }
        else
        {
            SendState(session, error);
        }
    }

    private bool TryCreateForgeHangarCrew(ICommonSession session, ForgeHangarCrewCreateEvent msg, out string error)
    {
        error = "wf-round-setup-error-denied";
        var user = session.UserId;
        if (!ForgeHangarEnabled || FindLobby(user) != null || !CanEnter(session) ||
            !IsScenarioAvailable(WFRoundScenario.Ship) || _lobbies.Count >= 64)
        {
            return false;
        }

        error = "forge-hangar-crew-not-found";
        if (!_forgeHangarStorage.TryGetVessel(user, msg.Vessel, out var entry))
            return false;

        error = "forge-hangar-crew-no-design";
        if (entry.VesselPrototypeId == null ||
            !_prototypes.TryIndex<VesselPrototype>(entry.VesselPrototypeId, out var design) || design.Abstract)
        {
            return false;
        }

        error = "forge-hangar-crew-claimed";
        if (_ships.IsForgeHangarVesselClaimed(entry.Id))
            return false;

        if (!WFRoundSetupPolicy.TryNormalizeTitle(string.IsNullOrWhiteSpace(msg.Title) ? entry.Name : msg.Title, out var title))
        {
            error = "wf-round-setup-error-title";
            return false;
        }

        if (!WFRoundSetupPolicy.TryNormalizeDescription(msg.Description, out var description))
        {
            error = "wf-round-setup-error-description";
            return false;
        }

        var lobby = new Lobby
        {
            Id = ++_nextId,
            Host = user,
            Scenario = WFRoundScenario.Ship,
            Faction = WFCrewFaction.None,
            Code = NewCode(),
            Title = title,
            Description = description,
            Vessel = design.ID,
            ShipName = entry.Name,
            // Any non-null licence makes this a hangar crew: a fixed design and no payment shares.
            HangarLicence = 0,
        };
        _lobbies.Add(lobby.Id, lobby);
        _ships.RegisterForgeHangarLaunch(lobby.Id, user, entry.Id);
        RegisterMember(lobby, session, new Member { Name = session.Name });
        return true;
    }

    /// <summary>
    /// The launch is free, but the vessel must still be in the host's hangar and the host must be the one who
    /// stored it, since the deed goes to whoever launches.
    /// </summary>
    private bool ChargeForgeHangar(Lobby lobby, ICommonSession host, out string error)
    {
        error = "wf-round-setup-live-unavailable";
        if (!_ships.TryGetForgeHangarLaunch(lobby.Id, out var owner, out var vessel))
            return false;

        error = "forge-hangar-crew-not-owner";
        if (owner != host.UserId)
            return false;

        error = "forge-hangar-crew-not-found";
        if (!ForgeHangarEnabled || !_forgeHangarStorage.TryGetVessel(owner, vessel, out _))
            return false;

        error = "wf-round-setup-ship-gone";
        return _ships.MarkForgeHangarPaid(lobby.Id, host);
    }

    /// <summary>Called once the host has the deed: the vessel leaves the hangar.</summary>
    private void FinishForgeHangarLaunch(Lobby lobby)
    {
        if (!_ships.TryGetForgeHangarLaunch(lobby.Id, out var owner, out var vessel) ||
            !_ships.TryGetScenarioHull(lobby.Id, out var hull))
        {
            return;
        }

        _forgeShipyard.FinishHangarLaunch(owner, vessel, hull);
        _ships.UnregisterForgeHangarLaunch(lobby.Id);
    }

    private void OnForgeHangarPreview(ForgeHangarPreviewRequestEvent msg, EntitySessionEventArgs args)
    {
        var session = args.SenderSession;
        var user = session.UserId;
        if (!ForgeHangarEnabled)
            return;

        if (_forgeHangarNextPreview.TryGetValue(user, out var next) && next > _timing.RealTime)
            return;
        _forgeHangarNextPreview[user] = _timing.RealTime + TimeSpan.FromSeconds(0.5);

        NetUserId owner;
        Guid vessel;
        if (msg.Vessel is { } own)
        {
            owner = user;
            vessel = own;
        }
        else if (!_lobbies.TryGetValue(msg.LobbyId, out var lobby) || !lobby.Members.ContainsKey(user) ||
                 !_ships.TryGetForgeHangarLaunch(lobby.Id, out owner, out vessel))
        {
            return;
        }

        if (!_forgeHangarStorage.TryGetVessel(owner, vessel, out var entry) ||
            !_forgeHangarStorage.TryReadGrid(owner, entry, out var yaml))
        {
            return;
        }

        var compressed = ShipyardSystem.CompressHangarYaml(yaml);
        if (compressed.Length > ForgeHangarPreviewMaxBytes)
            return;

        RaiseNetworkEvent(new ForgeHangarPreviewEvent(entry.Id, msg.Vessel == null ? msg.LobbyId : 0, entry.Name, compressed),
            session.Channel);
    }
}
