#nullable enable
using System.Numerics;
using Content.Shared._Forge.CCVars;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests._Forge.Physics;

/// <summary>Only somebody inside a wall is moved, and only onto free floor; standing against one is not being stuck.</summary>
[TestFixture]
public sealed class AutoUnstuckTest
{
    [TestCase(0.5f, true)]
    [TestCase(1.34f, false)]
    public async Task MovesOnlyWhoIsInsideTheWall(float x, bool moved)
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Dirty = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var map = await pair.CreateTestMap();
        EntityUid mob = default;
        var start = new Vector2(x, 0.5f);

        await server.WaitPost(() =>
        {
            server.CfgMan.SetCVar(ForgeCCVars.AutoUnstuckAfterSeconds, 1f);
            var maps = entMan.System<SharedMapSystem>();
            for (var i = -1; i <= 3; i++)
            for (var j = -1; j <= 1; j++)
                maps.SetTile(map.Grid, new Vector2i(i, j), map.Tile.Tile);

            entMan.SpawnEntity("WallSolid", new EntityCoordinates(map.Grid, 0.5f, 0.5f));
            mob = entMan.SpawnEntity("MobHuman", new EntityCoordinates(map.Grid, start));
            // Held, so the wall itself does not push them out before the system looks.
            entMan.System<Robust.Shared.Physics.Systems.SharedPhysicsSystem>().SetFixedRotation(mob, true);
        });
        await pair.RunSeconds(4);

        await server.WaitAssertion(() =>
        {
            var at = entMan.GetComponent<TransformComponent>(mob).LocalPosition;
            var wall = new Box2(0f, 0f, 1f, 1f);
            Assert.That(wall.Contains(at), Is.False, $"Still in the wall at {at}.");
            if (!moved)
                Assert.That((at - start).Length(), Is.LessThan(0.2f), $"Standing beside a wall threw them to {at}.");
        });

        await pair.CleanReturnAsync();
    }
}
