#nullable enable
using System.Linq;
using Content.Client._Forge.RoundSetup;
using Content.Client._WF.RoundSetup;
using Content.IntegrationTests.Pair;
using Content.Server._Forge.Shipyard.Hangar;
using Content.Server._NF.SectorServices;
using Content.Server._NF.Shipyard.Systems;
using Content.Server._WF.RoundSetup;
using Content.Server._WF.ShipAccess;
using Content.Shared._WF.ShipAccess;
using Content.Server.GameTicking;
using Content.Shared._Mono.Ships.Components;
using Content.Shared._NF.Shipyard.Components;
using Content.Shared._NF.Shipyard.Prototypes;
using Content.Shared._WF.RoundSetup;
using Content.Shared.Access.Systems;
using Content.Shared.CCVar;
using Content.Shared.GameTicking;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Forge.Shipyard;

/// <summary>
/// A vessel stored in the account hangar launches through Crew Setup: the stored grid spawns, the host gets the
/// deed with the stored voucher flags, and the vessel leaves the hangar.
/// </summary>
[TestFixture]
[TestOf(typeof(WFRoundSetupSystem))]
public sealed class HangarCrewLaunchTest
{
    private const string Design = "Druid";

    [Test]
    public async Task LaunchStoredVesselFromCrewSetup()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { InLobby = true });
        var server = pair.Server;
        var player = pair.Player!;
        var storage = server.System<ShuttleHangarStorageSystem>();
        var timers = server.CfgMan.GetCVar(CCVars.GameRoleTimers);
        var vesselId = Guid.NewGuid();

        await server.WaitAssertion(() =>
        {
            server.CfgMan.SetCVar(CCVars.GameRoleTimers, false);
            var ticker = server.System<ServerGameTicker>();
            ticker.StartRound(force: true);
            Assert.That(ticker.RunLevel, Is.EqualTo(GameRunLevel.InRound));
            if (!server.System<SectorServiceSystem>().GetServiceEntity().Valid)
            {
                var host = server.EntMan.SpawnEntity(null, MapCoordinates.Nullspace);
                server.EntMan.AddComponent<StationSectorServiceHostComponent>(host);
            }

            // Save a real design the way the console stores it.
            var design = server.ProtoMan.Index<VesselPrototype>(Design);
            server.System<SharedMapSystem>().CreateMap(out var mapId);
            Assert.That(server.System<MapLoaderSystem>().TryLoadGrid(mapId, design.ShuttlePath, out var grid), Is.True);
            Assert.That(server.System<ShipyardSystem>().TrySaveShip(grid!.Value.Owner, out var yaml), Is.True);
            server.System<SharedMapSystem>().DeleteMap(mapId);

            Assert.That(storage.TryStore(player.UserId, new HangarVesselEntry
            {
                Id = vesselId,
                Name = "Stored Hull",
                VesselPrototypeId = Design,
                CharacterName = "Tester",
                StoredAt = DateTime.UtcNow,
                PurchasedWithVoucher = true,
                SpawnAppraisalValue = 777,
            }, yaml!), Is.True);
        });

        try
        {
            var hangar = pair.Client.System<ForgeHangarCrewClientSystem>();

            // The page lists the vessel and gets its grid for the preview.
            await pair.Client.WaitPost(() => hangar.RequestList());
            await pair.RunTicksSync(pair.SecondsToTicks(0.5f));
            await pair.Client.WaitPost(() => hangar.TryGetGrid(vesselId, out _, out _));
            await pair.RunTicksSync(pair.SecondsToTicks(0.5f));
            await pair.Client.WaitAssertion(() =>
            {
                Assert.That(hangar.Vessels, Is.Not.Null);
                Assert.That(hangar.Vessels!.Single().VesselId, Is.EqualTo(vesselId));
                Assert.That(hangar.TryGetGrid(vesselId, out var name, out var yaml), Is.True);
                Assert.That(name, Is.EqualTo("Stored Hull"));
                Assert.That(yaml, Is.Not.Empty);
            });

            await pair.Client.WaitPost(() => hangar.Create(vesselId, string.Empty, string.Empty));
            await pair.RunTicksSync(pair.SecondsToTicks(0.5f));
            var state = await Request(pair, new WFRoundSetupRequest(WFRoundSetupAction.Refresh));
            var lobby = OwnLobby(state);
            Assert.Multiple(() =>
            {
                Assert.That(lobby.Scenario, Is.EqualTo(WFRoundScenario.Ship));
                Assert.That(lobby.Hangar, Is.True);
                Assert.That(lobby.Vessel, Is.EqualTo(Design));
                Assert.That(lobby.ShipName, Is.EqualTo("Stored Hull"));
                Assert.That(state.Payment, Is.Null, "A hangar launch has nothing to pay.");
            });

            state = await Request(pair, new WFRoundSetupRequest(WFRoundSetupAction.SelectJob) { LobbyId = lobby.Id, Job = "Contractor" });
            state = await Request(pair, new WFRoundSetupRequest(WFRoundSetupAction.ConfirmJoin) { LobbyId = lobby.Id });
            Assert.That(OwnLobby(state).Started, Is.True, state.Message);
            Assert.That(OwnLobby(state).Members.Single().Spawned, Is.True);

            await server.WaitAssertion(() =>
            {
                var em = server.EntMan;
                Assert.That(player.AttachedEntity, Is.Not.Null);
                var body = player.AttachedEntity!.Value;
                var hull = em.GetComponent<TransformComponent>(body).GridUid;
                Assert.That(hull, Is.Not.Null);
                Assert.That(em.GetComponent<WFShipScenarioComponent>(hull!.Value).LobbyId, Is.EqualTo(lobby.Id));
                Assert.That(em.GetComponent<ShipOwnershipComponent>(hull.Value).OwnerUserId, Is.EqualTo(player.UserId));

                Assert.That(server.System<SharedIdCardSystem>().TryFindIdCard(body, out var card), Is.True);
                var cardDeed = em.GetComponent<ShuttleDeedComponent>(card.Owner);
                var hullDeed = em.GetComponent<ShuttleDeedComponent>(hull.Value);
                Assert.Multiple(() =>
                {
                    Assert.That(cardDeed.ShuttleUid, Is.EqualTo(hull));
                    Assert.That(cardDeed.PurchasedWithVoucher, Is.True, "A voucher ship stays unsellable after the hangar.");
                    Assert.That(cardDeed.SpawnAppraisalValue, Is.EqualTo(777));
                    Assert.That(hullDeed.PurchasedWithVoucher, Is.True);
                    Assert.That(storage.GetVessels(player.UserId), Is.Empty, "The launched vessel leaves the hangar.");
                });

                // A real spawn is enough for the hangar to remember whose card is listed on another ship.
                var other = server.System<SharedMapSystem>().CreateMap(out _);
                var ship = new Entity<WFShipAccessComponent>(other, em.EnsureComponent<WFShipAccessComponent>(other));
                Assert.That(server.System<WFShipAccessServerSystem>().TryAddCard(ship, card.Owner, "Tester"), Is.True);
                var remembered = server.System<ForgeHangarAccessSystem>().Capture(other).Single();
                Assert.That(remembered.UserId, Is.EqualTo(player.UserId.UserId));
                server.EntMan.DeleteEntity(other);
            });
        }
        finally
        {
            await server.WaitPost(() =>
            {
                storage.Remove(player.UserId, vesselId);
                server.CfgMan.SetCVar(CCVars.GameRoleTimers, timers);
            });
        }

        await pair.CleanReturnAsync();
    }

    private static async Task<WFRoundSetupState> Request(TestPair pair, WFRoundSetupRequest request)
    {
        var system = pair.Client.System<WFRoundSetupClientSystem>();
        await pair.RunTicksSync(pair.SecondsToTicks(0.25f));
        await pair.Client.WaitPost(() =>
        {
            request.PaymentRevision ??= system.State?.Payment?.Revision;
            system.Send(request);
        });
        await pair.RunTicksSync(pair.SecondsToTicks(0.5f));
        WFRoundSetupState? state = null;
        await pair.Client.WaitAssertion(() =>
        {
            Assert.That(system.State, Is.Not.Null);
            state = system.State;
        });
        return state!;
    }

    private static WFRoundSetupLobby OwnLobby(WFRoundSetupState state)
    {
        Assert.That(state.OwnLobby, Is.Not.Null, state.Message);
        return state.Lobbies.Single(lobby => lobby.Id == state.OwnLobby);
    }
}
