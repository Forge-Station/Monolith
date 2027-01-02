#nullable enable
using System.Linq;
using System.Numerics;
using Content.IntegrationTests.Pair;
using Content.Server._WG.GroundCover;
using Content.Server.Fluids.EntitySystems;
using Content.Shared._WG.GroundCover;
using Content.Shared.Chemistry.Components;
using Content.Shared.FixedPoint;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;
using ClientGroundCoverSystem = Content.Client._WG.GroundCover.WGGroundCoverSystem;
using ClientSnowPrintsSystem = Content.Client._WG.GroundCover.WGSnowPrintsSystem;
using ClientSnowTracksSystem = Content.Client._WG.GroundCover.WGSnowTracksSystem;
using ClientPrintKind = Content.Client._WG.GroundCover.WGSnowPrintKind;

namespace Content.IntegrationTests.Tests._WG.GroundCover;

/// <summary>Marks drawn in snow cover that follow the snow: footprints and tread marks.</summary>
[TestFixture]
public sealed class SnowMarksTest
{
    private const int Deep = 180;

    /// <summary>A footprint fades as the snow under it thins, and goes when the tile is bare.</summary>
    [Test]
    public async Task FootprintsFadeWithTheSnow()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true });
        var server = pair.Server;
        var client = pair.Client;
        var map = await pair.CreateTestMap();
        var tile = new Vector2i(0, 0);
        await SetUp(pair, map.Grid, tile, Deep);

        await pair.RunTicksSync(pair.SecondsToTicks(2));
        var cGrid = client.EntMan.GetEntity(server.EntMan.GetNetEntity(map.Grid.Owner));
        Content.Client._WG.GroundCover.WGSnowPrint print = default!;
        await client.WaitPost(() =>
        {
            var prints = client.System<ClientSnowPrintsSystem>();
            prints.Clear();
            print = prints.Lay(cGrid, tile, new Vector2(0.5f, 0.5f), Angle.Zero, ClientPrintKind.Shoes, Deep);
        });

        await pair.RunTicksSync(5);
        await client.WaitAssertion(() =>
            Assert.That(client.System<ClientSnowPrintsSystem>().Visibility(print), Is.GreaterThan(0.95f), "A fresh print in deep snow wasn't clear."));

        // Melt down to half of the depth a print needs to show in full: the print fades to about half.
        await server.WaitPost(() => server.System<WGGroundCoverSystem>().SetDepth(map.Grid, tile, ClientSnowPrintsSystem.FullDepth / 2));
        await pair.RunTicksSync(pair.SecondsToTicks(2));
        await client.WaitAssertion(() =>
        {
            var visibility = client.System<ClientSnowPrintsSystem>().Visibility(print);
            Assert.That(visibility, Is.InRange(0.4f, 0.6f), "The print didn't fade with the thinner snow.");
        });

        await server.WaitPost(() => server.System<WGGroundCoverSystem>().SetDepth(map.Grid, tile, 0));
        await pair.RunTicksSync(pair.SecondsToTicks(2));
        await client.WaitAssertion(() =>
            Assert.That(client.System<ClientSnowPrintsSystem>().Prints.TryGetValue(cGrid, out var tiles) && tiles.ContainsKey(tile), Is.False,
                "A print outlived the snow."));

        await server.WaitPost(() => server.PlayerMan.SetAttachedEntity(pair.Player!, null));
        await pair.CleanReturnAsync();
    }

    /// <summary>A tread mark stays when the treads press the snow flat, fills in under new snow, and goes when the tile is bare.</summary>
    [Test]
    public async Task TreadMarksFollowTheSnow()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true });
        var server = pair.Server;
        var client = pair.Client;
        var map = await pair.CreateTestMap();
        var tile = new Vector2i(0, 0);
        await SetUp(pair, map.Grid, tile, Deep);

        await pair.RunTicksSync(pair.SecondsToTicks(2));
        var cGrid = client.EntMan.GetEntity(server.EntMan.GetNetEntity(map.Grid.Owner));
        Content.Client._WG.GroundCover.WGSnowTread mark = default!;
        await client.WaitPost(() =>
        {
            var tracks = client.System<ClientSnowTracksSystem>();
            tracks.Clear();
            mark = tracks.Lay(cGrid, tile, new Vector2(0.5f, 0.5f), Angle.Zero, Deep);
        });

        // The treads press a level out of the snow: the mark is still there, and is not filled in.
        await server.WaitPost(() => server.System<WGGroundCoverSystem>().SetDepth(map.Grid, tile, Deep - WGGroundCoverSystem.TrackCompression));
        await pair.RunTicksSync(pair.SecondsToTicks(2));
        await client.WaitAssertion(() =>
        {
            var tracks = client.System<ClientSnowTracksSystem>();
            Assert.That(mark.Gone, Is.False, "The mark went when the treads pressed the snow.");
            Assert.That(tracks.Visibility(mark), Is.GreaterThan(0.95f), "Pressing the snow faded its own mark.");
        });

        // Ten units of fresh snow fill it halfway; a third of a level fills it in.
        var pressed = Deep - WGGroundCoverSystem.TrackCompression;
        await server.WaitPost(() => server.System<WGGroundCoverSystem>().SetDepth(map.Grid, tile, pressed + ClientSnowPrintsSystem.FillUnits / 2));
        await pair.RunTicksSync(pair.SecondsToTicks(2));
        await client.WaitAssertion(() =>
            Assert.That(client.System<ClientSnowTracksSystem>().Visibility(mark), Is.InRange(0.4f, 0.6f), "Fresh snow didn't half fill the mark."));

        await server.WaitPost(() => server.System<WGGroundCoverSystem>().SetDepth(map.Grid, tile, Deep));
        await pair.RunTicksSync(pair.SecondsToTicks(2));
        await client.WaitAssertion(() => Assert.That(mark.Gone, Is.True, "Fresh snow didn't fill the mark in."));

        await server.WaitPost(() => server.System<WGGroundCoverSystem>().SetDepth(map.Grid, tile, 0));
        await pair.RunTicksSync(pair.SecondsToTicks(2));
        await client.WaitAssertion(() =>
            Assert.That(client.System<ClientSnowTracksSystem>().Marks.TryGetValue(cGrid, out var tiles) && tiles.ContainsKey(tile), Is.False,
                "A mark outlived the snow."));

        await server.WaitPost(() => server.PlayerMan.SetAttachedEntity(pair.Player!, null));
        await pair.CleanReturnAsync();
    }

    private static async Task SetUp(TestPair pair, Entity<Robust.Shared.Map.Components.MapGridComponent> grid, Vector2i tile, int depth)
    {
        var server = pair.Server;
        await server.WaitPost(() =>
        {
            GroundCoverTest.LayOpenGround(pair, grid);
            var gravity = server.EntMan.EnsureComponent<Content.Shared.Gravity.GravityComponent>(grid);
            gravity.Enabled = true;
            server.EntMan.Dirty(grid, gravity);
            var mapUid = server.EntMan.GetComponent<TransformComponent>(grid).MapUid!.Value;
            server.EntMan.EnsureComponent<WGGroundWeatherComponent>(mapUid);
            server.System<WGGroundCoverSystem>().SetDepth(grid, tile, depth);

            // Snow is sent to the players near it, so the player needs a body on the ground.
            if (pair.Player!.AttachedEntity != null)
                return;

            var mob = server.EntMan.SpawnEntity("MobHuman", new EntityCoordinates(grid, new Vector2(0.5f, 6.5f)));
            server.PlayerMan.SetAttachedEntity(pair.Player!, mob);
        });
    }
}
