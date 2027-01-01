#nullable enable
using System.Collections.Generic;
using System.Linq;
using Content.Server._Forge.ShipWorkshop;
using Content.Shared.Interaction;
using Robust.Server.Player;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;
using Robust.Shared.Network;

namespace Content.IntegrationTests.Tests._Forge.Shipyard;

/// <summary>The workshop's shared material storage: linked to the console, with an account for every player.</summary>
[TestFixture]
[TestOf(typeof(ShipWorkshopMaterialSystem))]
public sealed class WorkshopStorageTest
{
    [Test]
    public async Task SheetsBelongToWhoeverPutThemIn()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var map = await pair.CreateTestMap();
        var first = pair.Player!;
        var second = (await server.AddDummySession("second"));
        EntityUid used = default;

        await server.WaitAssertion(() =>
        {
            var materials = entMan.System<ShipWorkshopMaterialSystem>();
            var players = server.ResolveDependency<IPlayerManager>();
            var maps = entMan.System<SharedMapSystem>();
            var grid = entMan.GetComponent<MapGridComponent>(map.Grid);
            for (var x = 0; x < 30; x++)
                maps.SetTile(map.Grid, grid, new Vector2i(x, 0), new Tile(1));

            EntityCoordinates At(int x) => new(map.Grid, x + 0.5f, 0.5f);

            var console = entMan.SpawnEntity("ComputerShipWorkshop", At(0));
            var consoleComp = entMan.GetComponent<ShipWorkshopConsoleComponent>(console);
            var bodies = new[] { first, second }.Select(session =>
            {
                var body = entMan.SpawnEntity("MobHuman", At(1));
                players.SetAttachedEntity(session, body, out _, true);
                return body;
            }).ToArray();

            // Out of reach: the console refuses, and the sheets stay.
            var far = entMan.SpawnEntity("ShipWorkshopStorage", At(25));
            Assert.That(materials.GetStorage((console, consoleComp)), Is.Null);
            var refused = Put(entMan, console, bodies[0], At(1));
            Assert.That(entMan.IsQueuedForDeletion(refused), Is.False, "Sheets were taken with nowhere to put them.");
            Assert.That(materials.GetBalance(first.UserId), Is.Empty);

            var near = entMan.SpawnEntity("ShipWorkshopStorage", At(3));
            Assert.That(materials.GetStorage((console, consoleComp)), Is.EqualTo(near));
            Assert.That(far, Is.Not.EqualTo(near));

            // Through the storage and through the console alike.
            Put(entMan, near, bodies[0], At(1));
            used = Put(entMan, console, bodies[0], At(1));
            Put(entMan, near, bodies[1], At(1));
            Assert.That(materials.GetBalance(first.UserId)["Steel"], Is.EqualTo(2000));
            Assert.That(materials.GetBalance(second.UserId)["Steel"], Is.EqualTo(1000));

            // One player can neither spend nor withdraw the other's.
            Assert.That(materials.TryTake(second.UserId, new Dictionary<string, int> { ["Steel"] = 1500 }), Is.False);
            materials.Withdraw(second.UserId, At(3));
            Assert.That(materials.GetBalance(second.UserId).GetValueOrDefault("Steel"), Is.Zero);
            Assert.That(materials.GetBalance(first.UserId)["Steel"], Is.EqualTo(2000));

            // Less than a sheet is kept, not lost.
            materials.Add(second.UserId, new Dictionary<string, int> { ["Steel"] = 150 });
            materials.Withdraw(second.UserId, At(3));
            Assert.That(materials.GetBalance(second.UserId)["Steel"], Is.EqualTo(50));
        });

        await pair.RunTicksSync(2);
        await server.WaitAssertion(() => Assert.That(entMan.Deleted(used), Is.True));
        await pair.CleanReturnAsync();
    }

    private static EntityUid Put(IEntityManager entMan, EntityUid target, EntityUid user, EntityCoordinates at)
    {
        var sheets = entMan.SpawnEntity("SheetSteel10", at);
        entMan.EventBus.RaiseLocalEvent(target, new InteractUsingEvent(user, sheets, target, at));
        return sheets;
    }
}
