using Content.Shared._WF.Xenonids.Maturing;
using Content.Shared._WF.Xenonids.Rank;
using Content.Shared.Mind;
using Content.Shared.NameModifier.EntitySystems;
using Content.Shared.Roles;
using Content.Shared.Roles.Jobs;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;

namespace Content.IntegrationTests.Tests._Forge.Xenonids;

[TestFixture]
public sealed class XenoRankTest
{
    [Test]
    public async Task PlayerXenoGetsJobAndRankPrefix()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true });
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var mind = server.System<SharedMindSystem>();
        var loc = server.ResolveDependency<ILocalizationManager>();

        EntityUid drone = default;
        await server.WaitPost(() =>
        {
            drone = entMan.SpawnEntity("CMXenoDrone", map.GridCoords);
            var id = mind.CreateMind(pair.Player!.UserId);
            mind.TransferTo(id, drone);
        });
        await pair.RunTicksSync(10);

        await server.WaitAssertion(() =>
        {
            Assert.That(mind.TryGetMind(drone, out var mindId, out var mindComp), Is.True);
            Assert.That(server.System<SharedJobSystem>().MindHasJobWithId(mindId, "CMXenoDrone"), Is.True);
            Assert.That(entMan.GetComponent<XenoRankComponent>(drone).Rank, Is.Zero);
            Assert.That(entMan.GetComponent<MetaDataComponent>(drone).EntityName, Does.StartWith(Prefix(loc, "rmc-xeno-young")));
            Assert.That(mindComp!.CharacterName, Does.StartWith(Prefix(loc, "rmc-xeno-young")));
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task QueenPrefixWaitsForMaturity()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var loc = server.ResolveDependency<ILocalizationManager>();

        await server.WaitAssertion(() =>
        {
            var queen = entMan.SpawnEntity("CMXenoQueen", map.GridCoords);
            entMan.EnsureComponent<XenoRankComponent>(queen).Rank = 9;
            var names = server.System<NameModifierSystem>();

            names.RefreshNameModifiers(queen);
            Assert.That(entMan.GetComponent<MetaDataComponent>(queen).EntityName, Does.Not.StartWith(Prefix(loc, "forge-xeno-rank-queen-apex")));

            entMan.RemoveComponent<XenoMaturingComponent>(queen);
            names.RefreshNameModifiers(queen);
            Assert.That(entMan.GetComponent<MetaDataComponent>(queen).EntityName, Does.StartWith(Prefix(loc, "forge-xeno-rank-queen-apex")));
        });

        await pair.CleanReturnAsync();
    }

    private static string Prefix(ILocalizationManager loc, string id)
    {
        return loc.GetString(id, ("baseName", string.Empty));
    }
}
