#nullable enable
using System.Linq;
using Content.Server._Forge.Contracts;
using Content.Server._WF.Contracts;
using Content.Server.Station.Systems;
using Content.Shared.Maps;
using Robust.Shared.ContentPack;
using Robust.Shared.EntitySerialization;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Utility;

namespace Content.IntegrationTests.Tests._Forge.Contracts;

/// <summary>Outposts without a cargo pickup terminal on their map get one by the docks.</summary>
[TestFixture]
[TestOf(typeof(DockPickupConsoleSystem))]
public sealed class DockPickupConsoleTest
{
    [TestCase("/Maps/_Forge/POI/EmpireOutpost.yml")]
    [TestCase("/Maps/_Forge/POI/RenegateFortress.yml")]
    [TestCase("/Maps/_Forge/POI/TSFChalcyonForge.yml")]
    [TestCase("/Maps/_Forge/POI/hokkaido.yml")]
    [TestCase("/Maps/_Forge/Outpost/CentralOutpost.yml")]
    [TestCase("/Maps/_Forge/MonolithSecrets/Outpost/CentralStation.yml")]
    public async Task OutpostGetsTerminalByTheDocks(string path)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        if (!server.ResolveDependency<IResourceManager>().ContentFileExists(path))
            Assert.Ignore("This map ships separately.");

        EntityUid grid = default, station = default;
        await server.WaitAssertion(() =>
        {
            entMan.System<SharedMapSystem>().CreateMap(out var mapId);
            var loader = entMan.System<MapLoaderSystem>();
            // Outposts are saved as whole maps, points of interest as grids.
            if (path.Contains("/Outpost/"))
            {
                Assert.That(loader.TryLoadMap(new ResPath(path), out _, out var grids, DeserializationOptions.Default with { InitializeMaps = true }), Is.True);
                grid = grids!.MaxBy(entry => entry.Comp.LocalAABB.Width * entry.Comp.LocalAABB.Height).Owner;
            }
            else
            {
                Assert.That(loader.TryLoadGrid(mapId, new ResPath(path), out var loaded), Is.True);
                grid = loaded!.Value.Owner;
            }

            var config = server.ProtoMan.Index<GameMapPrototype>("Frontier").Stations.Values.First();
            station = entMan.System<ServerStationSystem>().InitializeNewStation(config, new[] { grid }, "Test outpost");
        });
        await server.WaitRunTicks(5);

        await server.WaitAssertion(() =>
        {
            var contracts = entMan.System<WFContractSystem>();
            var had = contracts.HasPickupConsole(station);
            var place = entMan.System<DockPickupConsoleSystem>().FindPlace(station);
            TestContext.Out.WriteLine($"{path}: had one {had}, place {place?.Coordinates.Position}, facing {place?.Rotation.GetCardinalDir()}");
            Assert.That(entMan.System<DockPickupConsoleSystem>().EnsureConsole(station), Is.True, "No room for a terminal by any dock.");
            Assert.That(contracts.HasPickupConsole(station), Is.True);
        });

        await pair.CleanReturnAsync();
    }
}
