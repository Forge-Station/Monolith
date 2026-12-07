#nullable enable
using System.Collections.Generic;
using System.Linq;
using Content.Server._NF.Shipyard.Systems;
using Content.Shared.Damage.Components;
using Content.Shared._NF.Shipyard.Prototypes;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests._Forge.Shipyard;

/// <summary>
/// Storing a vessel in the hangar serializes its whole grid. A component with a <c>[DataField]</c> the
/// serializer cannot write (such as a runtime <c>StartEndTime</c>) makes every grid carrying it unsavable.
/// </summary>
[TestFixture]
public sealed class HangarSaveVesselsTest
{
    /// <summary>Common designs with a shuttle console, saved after map init like a ship in the round.</summary>
    [Test]
    [TestCase("Druid")]
    [TestCase("Izotop")]
    public async Task VesselCanBeSaved(string vessel)
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Dirty = true });
        var failed = await SaveVessels(pair, new[] { vessel });
        Assert.That(failed, Is.Empty);
        await pair.CleanReturnAsync();
    }

    /// <summary>
    /// A cold reactor part gets a damage-on-touch component with no damage yet; the grid must still save.
    /// </summary>
    [Test]
    public async Task GridWithColdReactorPartCanBeSaved()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Dirty = true });
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        EntityUid part = default;

        await server.WaitPost(() => part = server.EntMan.SpawnEntity("BrassReactorGasChannel", map.GridCoords));
        await pair.RunTicksSync(pair.SecondsToTicks(3));

        await server.WaitAssertion(() =>
        {
            Assert.That(server.EntMan.TryGetComponent<DamageOnInteractComponent>(part, out var burn), Is.True,
                "The reactor part system adds the component on its update.");
            Assert.That(burn!.Damage, Is.Not.Null);
            Assert.That(server.System<ShipyardSystem>().TrySaveShip(map.Grid, out _), Is.True);
        });

        await pair.CleanReturnAsync();
    }

    /// <summary>
    /// Every shipyard design. Explicit because several design maps currently fail to load on their own
    /// (missing prototypes), which logs errors unrelated to saving.
    /// </summary>
    [Test]
    [Explicit]
    public async Task EveryVesselCanBeSaved()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Dirty = true });
        var vessels = pair.Server.ProtoMan.EnumeratePrototypes<VesselPrototype>()
            .Where(v => !v.Abstract)
            .Select(v => v.ID)
            .OrderBy(id => id)
            .ToList();
        var failed = await SaveVessels(pair, vessels);
        Assert.That(failed, Is.Empty, "Vessels that cannot be stored in the hangar: " + string.Join(", ", failed));
        await pair.CleanReturnAsync();
    }

    private static async Task<List<string>> SaveVessels(Pair.TestPair pair, IEnumerable<string> vessels)
    {
        var server = pair.Server;
        var shipyard = server.System<ShipyardSystem>();
        var loader = server.System<MapLoaderSystem>();
        var maps = server.System<SharedMapSystem>();
        var failed = new List<string>();

        foreach (var id in vessels)
        {
            await server.WaitPost(() =>
            {
                var vessel = server.ProtoMan.Index<VesselPrototype>(id);
                maps.CreateMap(out var mapId, runMapInit: true);
                try
                {
                    if (!loader.TryLoadGrid(mapId, vessel.ShuttlePath, out var grid))
                        failed.Add($"{id}: load");
                    else if (!shipyard.TrySaveShip(grid.Value.Owner, out _))
                        failed.Add($"{id}: save");
                }
                finally
                {
                    maps.DeleteMap(mapId);
                }
            });
        }

        return failed;
    }
}
