#nullable enable
using System.Linq;
using Content.Server._Forge.Shipyard.Hangar;
using Content.Server._Forge.Sponsor;
using Content.Server._NF.Shipyard.Systems;
using Content.Shared._Forge.CCVars;
using Content.Shared._Forge.Sponsor;
using Content.Shared._NF.Shipyard.Prototypes;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.ContentPack;
using Robust.Shared.Network;
using Robust.Shared.Utility;

namespace Content.IntegrationTests.Tests._Forge.Shipyard;

[TestFixture]
[TestOf(typeof(ShuttleHangarStorageSystem))]
public sealed class ShipyardHangarTest
{
    [Test]
    public async Task SlotsFollowSponsorTier()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = false, Dirty = true });
        var server = pair.Server;
        var shipyard = server.EntMan.System<ShipyardSystem>();
        var sponsors = server.ResolveDependency<SponsorManager>();
        var user = new NetUserId(Guid.NewGuid());

        await server.WaitAssertion(() =>
        {
            Assert.That(shipyard.GetHangarMaxSlots(user), Is.EqualTo(1));
            Assert.That(shipyard.CanExportHangarVessels(user), Is.False);

            sponsors.Sponsors[user] = SponsorLevel.Level2;
            Assert.That(shipyard.GetHangarMaxSlots(user), Is.EqualTo(1));

            sponsors.Sponsors[user] = SponsorLevel.Level3;
            Assert.That(shipyard.GetHangarMaxSlots(user), Is.EqualTo(2));
            Assert.That(shipyard.CanExportHangarVessels(user), Is.False);

            sponsors.Sponsors[user] = SponsorLevel.Level5;
            Assert.That(shipyard.GetHangarMaxSlots(user), Is.EqualTo(2));

            sponsors.Sponsors[user] = SponsorLevel.Level6;
            Assert.That(shipyard.GetHangarMaxSlots(user), Is.EqualTo(3));
            Assert.That(shipyard.CanExportHangarVessels(user), Is.True);

            sponsors.Sponsors.Remove(user);
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task StoreFeeIsMultipleOfAppraisal()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = false, Dirty = true });
        var server = pair.Server;
        var shipyard = server.EntMan.System<ShipyardSystem>();
        var multiplier = server.CfgMan.GetCVar(ForgeCCVars.HangarStoreFeeMultiplier);

        await server.WaitAssertion(() =>
        {
            var design = server.ProtoMan.EnumeratePrototypes<VesselPrototype>().OrderBy(v => v.ID).First(v => !v.Abstract);
            server.System<SharedMapSystem>().CreateMap(out var mapId);
            Assert.That(server.System<MapLoaderSystem>().TryLoadGrid(mapId, design.ShuttlePath, out var grid), Is.True);
            var shuttle = grid!.Value.Owner;

            var appraisal = shipyard.GetShipAppraisal(shuttle);
            Assert.That(appraisal, Is.GreaterThan(0));
            Assert.That(multiplier, Is.EqualTo(2.5f), "Storing costs 250% of the appraisal by default.");
            Assert.That(shipyard.GetHangarStoreFee(shuttle), Is.EqualTo((int) Math.Ceiling(appraisal * 2.5)));

            server.CfgMan.SetCVar(ForgeCCVars.HangarStoreFeeMultiplier, 0f);
            Assert.That(shipyard.GetHangarStoreFee(shuttle), Is.Zero);
            server.CfgMan.SetCVar(ForgeCCVars.HangarStoreFeeMultiplier, multiplier);

            server.System<SharedMapSystem>().DeleteMap(mapId);
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task FilesLiveInCkeyFolderAndLegacyFilesMoveIn()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true });
        var server = pair.Server;
        var storage = server.EntMan.System<ShuttleHangarStorageSystem>();
        var data = server.ResolveDependency<IResourceManager>().UserData;
        var player = pair.Player!;
        var legacyUser = new NetUserId(Guid.NewGuid());
        var legacyVessel = Guid.NewGuid();

        await server.WaitAssertion(() =>
        {
            // A connected player gets a folder named after their ckey.
            var entry = new HangarVesselEntry { Id = Guid.NewGuid(), Name = "Named Hull" };
            Assert.That(storage.TryStore(player.UserId, entry, "grid: named"), Is.True);
            var folder = new ResPath("/forge_hangar/players") / player.Name;
            Assert.That(data.Exists(folder / $"{player.UserId.UserId:N}.json"), Is.True);
            Assert.That(data.Exists(folder / $"{entry.Id:N}.yml"), Is.True);
            Assert.That(storage.Remove(player.UserId, entry.Id), Is.True);
            Assert.That(data.Exists(folder / $"{entry.Id:N}.yml"), Is.False);
            AssertBackup(data, player.Name, entry.Id, "grid: named");

            // Files of the earlier flat layout move into the account folder on first use.
            data.CreateDir(new ResPath("/forge_hangar/vessels"));
            using (var writer = data.OpenWriteText(new ResPath($"/forge_hangar/vessels/{legacyVessel:N}.yml")))
                writer.Write("grid: legacy");
            using (var writer = data.OpenWriteText(new ResPath($"/forge_hangar/players/{legacyUser.UserId:N}.json")))
                writer.Write($$"""{"Version":1,"Vessels":[{"Id":"{{legacyVessel}}","Name":"Old Hull"}]}""");

            Assert.That(storage.TryGetVessel(legacyUser, legacyVessel, out var legacy), Is.True);
            Assert.That(storage.TryReadGrid(legacyUser, legacy!, out var yaml), Is.True);
            Assert.That(yaml, Is.EqualTo("grid: legacy"));
            var legacyFolder = new ResPath("/forge_hangar/players") / $"{legacyUser.UserId:N}";
            Assert.That(data.Exists(legacyFolder / $"{legacyUser.UserId:N}.json"), Is.True);
            Assert.That(data.Exists(new ResPath($"/forge_hangar/players/{legacyUser.UserId:N}.json")), Is.False);
            Assert.That(data.Exists(new ResPath($"/forge_hangar/vessels/{legacyVessel:N}.yml")), Is.False);
            storage.Remove(legacyUser, legacyVessel);
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task StorageRoundTrip()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = false, Dirty = true });
        var server = pair.Server;
        var storage = server.EntMan.System<ShuttleHangarStorageSystem>();
        var user = new NetUserId(Guid.NewGuid());
        var other = new NetUserId(Guid.NewGuid());

        await server.WaitAssertion(() =>
        {
            var entry = new HangarVesselEntry
            {
                Id = Guid.NewGuid(),
                Name = "Test Hull TH-001",
                CharacterName = "Tester",
                StoredAt = DateTime.UtcNow,
                PurchasedWithVoucher = true,
                SpawnAppraisalValue = 1234,
            };

            Assert.That(storage.TryStore(user, entry, "grid: data"), Is.True);
            Assert.That(storage.GetVessels(user), Has.Count.EqualTo(1));
            Assert.That(storage.GetVessels(other), Is.Empty, "Hangars are per account.");

            Assert.That(storage.TryGetVessel(user, entry.Id, out var found), Is.True);
            Assert.That(found!.PurchasedWithVoucher, Is.True);
            Assert.That(storage.TryReadGrid(user, found, out var yaml), Is.True);
            Assert.That(yaml, Is.EqualTo("grid: data"));

            Assert.That(storage.TryGetVessel(other, entry.Id, out _), Is.False, "Another account cannot see the vessel.");
            Assert.That(storage.Remove(other, entry.Id), Is.False);

            Assert.That(storage.Remove(user, entry.Id), Is.True);
            Assert.That(storage.GetVessels(user), Is.Empty);
            Assert.That(storage.TryReadGrid(user, entry, out _), Is.False, "The grid file goes with the entry.");
            AssertBackup(server.ResolveDependency<IResourceManager>().UserData, $"{user.UserId:N}", entry.Id, "grid: data");
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task CompanyRetrieveLeavesABackupUnderThePlayerCkey()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true });
        var server = pair.Server;
        var storage = server.EntMan.System<ShuttleHangarStorageSystem>();
        var data = server.ResolveDependency<IResourceManager>().UserData;
        var player = pair.Player!;
        const string company = "BackupCorp";

        await server.WaitAssertion(() =>
        {
            var entry = new HangarVesselEntry { Id = Guid.NewGuid(), Name = "Company Hull" };
            Assert.That(storage.TryStoreCompany(company, entry, "grid: company"), Is.True);
            Assert.That(storage.RemoveCompany(company, entry.Id, player.UserId), Is.True);
            Assert.That(storage.TryReadCompanyGrid(company, entry.Id, out _), Is.False);
            AssertBackup(data, player.Name, entry.Id, "grid: company");
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task BackupKeepsOnlyTheLastTwoCopiesOfAVessel()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = false, Dirty = true });
        var server = pair.Server;
        var storage = server.EntMan.System<ShuttleHangarStorageSystem>();
        var data = server.ResolveDependency<IResourceManager>().UserData;
        var user = new NetUserId(Guid.NewGuid());
        var entry = new HangarVesselEntry { Id = Guid.NewGuid(), Name = "Cycled Hull" };

        await server.WaitAssertion(() =>
        {
            foreach (var yaml in new[] { "grid: first", "grid: second", "grid: third" })
            {
                Assert.That(storage.TryStore(user, entry, yaml), Is.True);
                Assert.That(storage.Remove(user, entry.Id), Is.True);
            }

            var folder = new ResPath("/forge_hangar/backups") / $"{user.UserId:N}";
            var prefix = $"{entry.Id:N}_";
            var files = data.DirectoryEntries(folder).Select(name => name.TrimEnd('/', '\\')).ToList();
            var grids = files.Where(name => name.StartsWith(prefix, StringComparison.Ordinal) && name.EndsWith(".yml", StringComparison.Ordinal)).OrderBy(name => name).ToList();
            var cards = files.Where(name => name.StartsWith(prefix, StringComparison.Ordinal) && name.EndsWith(".json", StringComparison.Ordinal)).ToList();

            Assert.That(grids, Has.Count.EqualTo(2), "Only the two newest grid copies should remain.");
            Assert.That(cards, Has.Count.EqualTo(2), "Only the two newest index cards should remain.");

            var kept = grids.Select(name =>
            {
                using var reader = data.OpenText(folder / name);
                return reader.ReadToEnd();
            }).ToList();
            Assert.That(kept, Is.EquivalentTo(new[] { "grid: second", "grid: third" }));
        });

        await pair.CleanReturnAsync();
    }

    /// <summary>A retrieved vessel leaves its grid and index card in the ckey backup folder.</summary>
    private static void AssertBackup(IWritableDirProvider data, string folderName, Guid vesselId, string yaml)
    {
        var folder = new ResPath("/forge_hangar/backups") / folderName;
        Assert.That(data.IsDir(folder), Is.True, $"Expected a backup folder for {folderName}.");

        var prefix = $"{vesselId:N}_";
        var files = data.DirectoryEntries(folder).Select(name => name.TrimEnd('/', '\\')).ToList();
        var grid = files.SingleOrDefault(name => name.StartsWith(prefix, StringComparison.Ordinal) && name.EndsWith(".yml", StringComparison.Ordinal));
        var card = files.SingleOrDefault(name => name.StartsWith(prefix, StringComparison.Ordinal) && name.EndsWith(".json", StringComparison.Ordinal));
        Assert.That(grid, Is.Not.Null, "The retrieved grid should be backed up.");
        Assert.That(card, Is.Not.Null, "The retrieved index card should be backed up.");

        using (var reader = data.OpenText(folder / grid!))
            Assert.That(reader.ReadToEnd(), Is.EqualTo(yaml));
        using (var reader = data.OpenText(folder / card!))
            Assert.That(reader.ReadToEnd(), Does.Contain(vesselId.ToString()));
    }
}
