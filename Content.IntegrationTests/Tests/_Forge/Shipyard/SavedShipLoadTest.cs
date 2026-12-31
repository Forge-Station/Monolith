#nullable enable
using System.IO;
using Content.Server._NF.Shipyard.Systems;
using Content.Server.Station.Systems;
using Content.Shared._Forge.ShowRoleInformation;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.PDA;
using Content.Shared.Station.Components;
using Content.Shared.Store.Components;
using Robust.Shared.EntitySerialization;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests._Forge.Shipyard;

/// <summary>
/// What a live ship carries into its saved copy, and things that used to break loading it.
/// </summary>
[TestFixture]
public sealed class SavedShipLoadTest
{
    [Test]
    public async Task SavedShipLoadsWithoutPdas()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = false, Dirty = true });
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var shipyard = entMan.System<ShipyardSystem>();
        var slots = entMan.System<ItemSlotsSystem>();
        var stations = entMan.System<StationSystem>();
        var mapLoader = entMan.System<MapLoaderSystem>();

        await server.WaitAssertion(() =>
        {
            // The station is not saved with the grid, so this reference comes back invalid.
            var station = entMan.SpawnEntity(null, MapCoordinates.Nullspace);
            entMan.EnsureComponent<StationMemberComponent>(map.Grid).Station = station;

            var blindfold = entMan.SpawnEntity("ClothingEyesTransparentBlindfold", map.GridCoords);
            entMan.EnsureComponent<ShowRoleInformationComponent>(blindfold);

            shipyard.SetupShipyardIfNeeded();

            // A save made before PDAs were stripped still has them in it.
            var oldPda = entMan.SpawnEntity("PassengerPDA", map.GridCoords);
            // Its uplink remembers the map it was made on, which logs an unrelated error on save.
            entMan.RemoveComponent<StoreComponent>(oldPda);
            var options = SerializationOptions.Default;
            options.MissingEntityBehaviour = MissingEntityBehaviour.Ignore;
            using var writer = new StringWriter();
            Assert.That(mapLoader.TrySaveGrid(map.Grid, writer, options), Is.True, "Old save failed.");

            Assert.That(shipyard.TryAddSavedShip(writer.ToString(), out var oldShip), Is.True, "Old load failed.");
            Assert.That(CountPdas(entMan, oldShip!.Value), Is.Zero, "An old save should lose its PDAs on load.");
            Assert.That(stations.GetOwningStation(oldShip.Value), Is.Null);

            var id = entMan.SpawnEntity("PassengerIDCard", map.GridCoords);
            var pda = entMan.SpawnEntity("PassengerPDA", map.GridCoords);
            var slot = entMan.GetComponent<PdaComponent>(pda).IdSlot;
            slots.TryEject(pda, slot, null, out var spawnedId);
            if (spawnedId != null)
                entMan.DeleteEntity(spawnedId.Value);
            Assert.That(slots.TryInsert(pda, slot, id, null), Is.True);

            Assert.That(shipyard.TrySaveShip(map.Grid, out var data), Is.True, "Save failed.");
            Assert.That(entMan.Deleted(pda), Is.True, "The PDA should be gone.");
            Assert.That(entMan.Deleted(id), Is.True, "Its ID card should go with it.");
            Assert.That(shipyard.TryAddSavedShip(data!, out var ship), Is.True, "Load failed.");
            Assert.That(CountPdas(entMan, ship!.Value), Is.Zero);
        });

        await pair.CleanReturnAsync();
    }

    private static int CountPdas(IEntityManager entMan, EntityUid grid)
    {
        var count = 0;
        var query = entMan.AllEntityQueryEnumerator<PdaComponent, TransformComponent>();
        while (query.MoveNext(out _, out var xform))
        {
            if (xform.GridUid == grid)
                count++;
        }

        return count;
    }
}
