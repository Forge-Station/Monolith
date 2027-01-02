#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Content.Server._WG.Contracts;
using Content.Shared._WG.Contracts;
using Content.Shared.Mind;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;
using Robust.Shared.Network;
using Robust.UnitTesting;

namespace Content.IntegrationTests.Tests._WG.Contracts;

/// <summary>
/// Pickup console flow for remote courier contracts: deferred spawn, crew-only claiming onto pads or clear floor,
/// atomic rollback on blocked floor, fallback/void when the last console is removed, and Anchor fallback on stations
/// without a pickup console.
/// </summary>
[TestFixture]
[TestOf(typeof(WGContractSystem))]
public sealed class ContractPickupConsoleTest
{
    private const string Board = "WGContractBoard";
    private const string PickupConsole = "WGContractPickupConsole";
    private const string CargoPad = "WGContractCargoPad";
    private const string Mob = "MobHuman";

    [Test]
    public async Task RemoteCourierUsesPickupConsoleWithFallback()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true });
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var contracts = entMan.System<WGContractSystem>();
        var xforms = entMan.System<SharedTransformSystem>();
        var maps = entMan.System<SharedMapSystem>();

        EntityUid central = default, sevastopol = default, lab = default;
        EntityUid board = default, console = default, pad = default;
        EntityUid mob = default;
        WGContractHolder holder = default;

        await server.WaitAssertion(() =>
        {
            central = ContractFlowTest.Station(server, map, Vector2.Zero, "Frontier");
            sevastopol = ContractFlowTest.Station(server, map, new Vector2(4000f, 0f), "Sevastopol");
            lab = ContractFlowTest.Station(server, map, new Vector2(0f, -4000f), "AnomalousLab");

            var centralGrid = ContractFlowTest.Largest(server, central);
            var sevGrid = ContractFlowTest.Largest(server, sevastopol);

            board = entMan.SpawnEntity(Board, new EntityCoordinates(centralGrid, 4.5f, 4.5f));
            console = entMan.SpawnEntity(PickupConsole, new EntityCoordinates(sevGrid, 2.5f, 2.5f));
            pad = entMan.SpawnEntity(CargoPad, new EntityCoordinates(sevGrid, 3.5f, 2.5f));

            mob = entMan.SpawnEntity(Mob, new EntityCoordinates(centralGrid, 2.5f, 2.5f));

            var minds = entMan.System<SharedMindSystem>();
            var mind = minds.CreateMind(pair.Player!.UserId, "Test Courier");
            minds.TransferTo(mind.Owner, mob);
            holder = contracts.HolderOf(mob)!.Value;

            Assert.That(contracts.HasPickupConsole(sevastopol), Is.True);
            Assert.That(contracts.HasPickupConsole(lab), Is.False);
        });

        // 1. Deferred spawn, navigation to console, crew access restriction, claiming onto pad, and delivery.
        WGContract courier = default!;
        await server.WaitAssertion(() =>
        {
            courier = contracts.PostOffer("WGContractSevDataCourier")!;
            Assert.That(courier.Origin, Is.EqualTo(sevastopol));
            Assert.That(contracts.TryAccept(mob, courier.Id, board), Is.Null);

            Assert.That(courier.PendingPickup, Is.True, "Cargo should wait at the pickup console instead of spawning immediately.");
            Assert.That(courier.UsedPickupConsole, Is.True);
            Assert.That(courier.Items, Is.Empty);

            var viewBefore = contracts.View(courier);
            Assert.That(viewBefore.Objectives, Has.Count.EqualTo(2));
            Assert.That(viewBefore.Objectives[0].Done, Is.False);
            Assert.That(viewBefore.Coordinates, Is.Not.Null);
            var consoleWorld = xforms.GetWorldPosition(console);
            Assert.That((viewBefore.Coordinates!.Value - consoleWorld).Length(), Is.LessThan(0.1f));

            // A player outside the contract holder's crew cannot see or claim the cargo.
            var realHolder = courier.User;
            courier.User = new NetUserId(Guid.NewGuid());
            var outsiderState = contracts.PickupState(console, mob);
            Assert.That(outsiderState.CanHold, Is.True);
            Assert.That(outsiderState.Contracts, Is.Empty);
            Assert.That(contracts.TryClaimPickup(mob, courier.Id, console), Is.Not.Null);
            courier.User = realHolder;

            // Holder sees the contract at the console and claims all packages onto the nearby pad.
            var holderState = contracts.PickupState(console, mob);
            Assert.That(holderState.Contracts, Has.Count.EqualTo(1));
            Assert.That(holderState.Contracts[0].Id, Is.EqualTo(courier.Id));
            Assert.That(holderState.Contracts[0].Count, Is.EqualTo(courier.Count));

            Assert.That(contracts.TryClaimPickup(mob, courier.Id, console), Is.Null);
            Assert.That(courier.PendingPickup, Is.False);
            Assert.That(courier.Items, Has.Count.EqualTo(courier.Count));
            Assert.That(contracts.TryClaimPickup(mob, courier.Id, console), Is.Not.Null, "Already claimed cargo must not dispense twice.");

            var sevGrid = ContractFlowTest.Largest(server, sevastopol);
            var sevGridComp = entMan.GetComponent<MapGridComponent>(sevGrid);
            var padTile = maps.TileIndicesFor(sevGrid, sevGridComp, entMan.GetComponent<TransformComponent>(pad).Coordinates);
            foreach (var item in courier.Items)
            {
                var itemTile = maps.TileIndicesFor(sevGrid, sevGridComp, entMan.GetComponent<TransformComponent>(item).Coordinates);
                Assert.That(itemTile, Is.EqualTo(padTile), "Claimed cargo should spawn on the nearest pickup pad.");
            }

            var viewAfter = contracts.View(courier);
            Assert.That(viewAfter.Objectives, Has.Count.EqualTo(2));
            Assert.That(viewAfter.Objectives[0].Done, Is.True);

            var destGrid = ContractFlowTest.Largest(server, courier.Destination!.Value);
            foreach (var item in courier.Items)
            {
                xforms.SetCoordinates(item, new EntityCoordinates(destGrid, 1.5f, 1.5f));
            }
        });
        await pair.RunTicksSync(90);
        await server.WaitAssertion(() =>
        {
            Assert.That(contracts.ActiveFor(holder), Is.Empty, "Delivering claimed cargo did not complete the contract.");
            Assert.That(contracts.State(mob).History.First().Status, Is.EqualTo(WGContractStatus.Completed));
        });

        // 2. Atomic rollback when every floor tile around the console is blocked.
        var tables = new List<EntityUid>();
        WGContract blocked = default!;
        await server.WaitAssertion(() =>
        {
            var sevGrid = ContractFlowTest.Largest(server, sevastopol);
            entMan.DeleteEntity(pad);
            for (var x = 0; x < 6; x++)
            {
                for (var y = 0; y < 6; y++)
                {
                    if (x == 2 && y == 2)
                        continue;

                    tables.Add(entMan.SpawnEntity("Table", new EntityCoordinates(sevGrid, x + 0.5f, y + 0.5f)));
                }
            }

            blocked = contracts.PostOffer("WGContractSevDataCourier")!;
            Assert.That(contracts.ForceAccept(mob, blocked.Id, board), Is.True);
            Assert.That(blocked.PendingPickup, Is.True);

            var beforeCount = entMan.Count<WGContractItemComponent>();
            Assert.That(contracts.TryClaimPickup(mob, blocked.Id, console), Is.Not.Null, "Claiming onto a fully blocked floor must fail.");
            Assert.That(blocked.PendingPickup, Is.True, "Failed claim must keep cargo pending.");
            Assert.That(blocked.Status, Is.EqualTo(WGContractStatus.Active), "Failed claim must not fail the contract.");
            Assert.That(blocked.Items, Is.Empty);
            Assert.That(entMan.Count<WGContractItemComponent>(), Is.EqualTo(beforeCount));

            // Clear one tile: claiming succeeds now.
            entMan.DeleteEntity(tables[0]);
            tables.RemoveAt(0);
            Assert.That(contracts.TryClaimPickup(mob, blocked.Id, console), Is.Null);
            Assert.That(blocked.PendingPickup, Is.False);
            Assert.That(blocked.Items, Has.Count.EqualTo(blocked.Count));
            Assert.That(contracts.TryAbandon(holder, blocked.Id), Is.True);
        });

        // 3. Destroying the last pickup console falls back to Anchor(origin) when floor is clear, or voids when no floor exists.
        await server.WaitAssertion(() =>
        {
            var sevGrid = ContractFlowTest.Largest(server, sevastopol);
            foreach (var table in tables)
            {
                entMan.DeleteEntity(table);
            }

            tables.Clear();

            var fallbackContract = contracts.PostOffer("WGContractSevDataCourier")!;
            Assert.That(contracts.ForceAccept(mob, fallbackContract.Id, board), Is.True);
            Assert.That(fallbackContract.PendingPickup, Is.True);

            entMan.DeleteEntity(console);
            Assert.That(fallbackContract.Status, Is.EqualTo(WGContractStatus.Active));
            Assert.That(fallbackContract.PendingPickup, Is.False, "Losing the last console should spawn cargo via Anchor(origin).");
            Assert.That(fallbackContract.Items, Has.Count.EqualTo(fallbackContract.Count));
            Assert.That(contracts.TryAbandon(holder, fallbackContract.Id), Is.True);

            // Spawn a fresh console, block every tile on the station, then delete the console -> contract must void.
            console = entMan.SpawnEntity(PickupConsole, new EntityCoordinates(sevGrid, 2.5f, 2.5f));
            var voidContract = contracts.PostOffer("WGContractSevDataCourier")!;
            Assert.That(contracts.ForceAccept(mob, voidContract.Id, board), Is.True);
            Assert.That(voidContract.PendingPickup, Is.True);

            for (var x = 0; x < 6; x++)
            {
                for (var y = 0; y < 6; y++)
                {
                    tables.Add(entMan.SpawnEntity("Table", new EntityCoordinates(sevGrid, x + 0.5f, y + 0.5f)));
                }
            }

            entMan.DeleteEntity(console);
            Assert.That(voidContract.Status, Is.EqualTo(WGContractStatus.Void), "Unspawnable cargo after losing the last console should void the contract.");
            Assert.That(contracts.ActiveFor(holder), Is.Empty);
        });

        // 4. Station without a pickup console still uses immediate Anchor(origin) spawn.
        await server.WaitAssertion(() =>
        {
            var anchorOnly = contracts.PostOffer("WGContractLabSamples")!;
            Assert.That(anchorOnly.Origin, Is.EqualTo(lab));
            Assert.That(contracts.ForceAccept(mob, anchorOnly.Id, board), Is.True);
            Assert.That(anchorOnly.PendingPickup, Is.False);
            Assert.That(anchorOnly.UsedPickupConsole, Is.False);
            Assert.That(anchorOnly.Items, Has.Count.EqualTo(anchorOnly.Count));
            Assert.That(contracts.View(anchorOnly).Objectives, Has.Count.EqualTo(1));
            Assert.That(contracts.TryAbandon(holder, anchorOnly.Id), Is.True);
        });

        await pair.CleanReturnAsync();
    }
}
