using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Content.Server._Forge.Database;
using Content.Server.Database;
using Content.Shared.Preferences;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Robust.Shared.Configuration;
using Robust.Shared.Log;
using Robust.Shared.Network;

namespace Content.IntegrationTests.Tests._Forge.Preferences;

[TestFixture]
public sealed class ForgeConcurrentSaveTest
{
    [Test]
    public async Task ConcurrentSavesOfOneSlot()
    {
        var pair = await PoolManager.GetServerClient();
        var cfg = pair.Server.ResolveDependency<IConfigurationManager>();
        var opsLog = pair.Server.ResolveDependency<ILogManager>().GetSawmill("db.ops");

        // A file database: the in-memory one shares a single connection and cannot run two saves at once.
        var path = Path.Combine(Path.GetTempPath(), $"forge-save-{Guid.NewGuid():N}.db");
        var builder = new DbContextOptionsBuilder<SqliteServerDbContext>();
        builder.UseSqlite($"Data Source={path};Pooling=False");
        var db = new ServerDbSqlite(() => builder.Options, false, cfg, false, opsLog);

        var user = new NetUserId(Guid.NewGuid());
        await db.InitPrefsAsync(user, new HumanoidCharacterProfile());

        // Queued the way ServerDbManager queues its saves; without the queue this throws DbUpdateConcurrencyException.
        var queue = new ForgeSerialQueue<NetUserId>();

        Task Save(int age)
        {
            var profile = new HumanoidCharacterProfile { Age = age };
            return queue.Run(user, () => Task.Run(() => db.SaveCharacterSlotAsync(user, profile, 0)));
        }

        for (var round = 0; round < 30; round++)
        {
            await Task.WhenAll(Enumerable.Range(20, 6).Select(Save));
        }

        // Asked for together: the last one asked for has to be the one that stays.
        await Task.WhenAll(Save(21), Save(22), Save(42));
        var prefs = await db.GetPlayerPreferencesAsync(user);
        Assert.That(((HumanoidCharacterProfile) prefs!.Characters[0]).Age, Is.EqualTo(42));

        File.Delete(path);
        await pair.CleanReturnAsync();
    }
}
