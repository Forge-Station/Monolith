#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Content.Server._NF.Shipyard.Systems;
using Content.Shared._WF.SafetyDepositBox.Components;
using Content.Shared.DoAfter;
using Content.Shared.MagicMirror;
using Robust.Shared.EntitySerialization;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.Manager.Attributes;

namespace Content.IntegrationTests.Tests._Forge.Shipyard;

/// <summary>
/// One component the serializer cannot write makes the whole ship carrying it unsavable, so everything that can be
/// aboard is written here.
/// </summary>
[TestFixture]
public sealed class HangarSerializationSweepTest
{
    private const int Slice = 1500;

    /// <summary>Every item and structure, alone among the others on a grid, after running for a few seconds.</summary>
    [Test]
    [Explicit]
    public async Task EveryEntityCanBeSaved()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Dirty = true });
        var server = pair.Server;
        var maps = server.System<SharedMapSystem>();
        var failures = new SortedSet<string>();
        pair.ServerLogHandler.FailureLevel = null; // The serializer logs each failure as an error; they are collected below.

        var ids = server.ProtoMan.EnumeratePrototypes<EntityPrototype>()
            .Where(p => !p.Abstract && p.MapSavable && !pair.IsTestPrototype(p))
            .Where(p => !p.Components.ContainsKey("MapGrid") && !p.Components.ContainsKey("RoomFill"))
            .Where(p => !p.Components.ContainsKey("GridSpawner") && !p.Components.ContainsKey("Meteor"))
            .Where(p => p.Categories.All(c => c.ID != "Spawner"))
            .Select(p => p.ID)
            .ToList();

        for (var first = 0; first < ids.Count; first += Slice)
        {
            var slice = ids.Skip(first).Take(Slice).ToList();
            EntityUid grid = default;
            MapId mapId = default;
            await server.WaitPost(() =>
            {
                maps.CreateMap(out mapId);
                var ent = maps.CreateGridEntity(mapId);
                grid = ent.Owner;
                for (var i = 0; i < slice.Count; i++)
                {
                    var tile = new Vector2i(i % 40 * 3, i / 40 * 3);
                    maps.SetTile(ent.Owner, ent.Comp, tile, new Tile(1));
                    try
                    {
                        server.EntMan.SpawnEntity(slice[i], new EntityCoordinates(grid, tile.X + 0.5f, tile.Y + 0.5f));
                    }
                    catch (Exception e)
                    {
                        TestContext.Progress.WriteLine($"spawn {slice[i]}: {e.Message}");
                    }
                }
            });

            await server.WaitRunTicks(90);
            await server.WaitPost(() =>
            {
                if (!server.EntMan.EntityExists(grid))
                {
                    failures.Add($"slice {first}: the grid is gone");
                    return;
                }

                var options = SerializationOptions.Default;
                options.MissingEntityBehaviour = MissingEntityBehaviour.Ignore;
                options.EntityExceptionBehaviour = EntityExceptionBehaviour.IgnoreEntity;
                options.LogAutoInclude = null;
                var serializer = new EntitySerializer(server.EntMan.EntitySysManager.DependencyCollection, options);
                serializer.SerializeEntityRecursive(grid);
                foreach (var uid in serializer.ErroringEntities)
                    failures.Add(server.EntMan.ToPrettyString(uid).Prototype ?? uid.ToString());
                maps.DeleteMap(mapId);
            });
            TestContext.Progress.WriteLine($"{first}/{ids.Count}, failures {failures.Count}");
        }

        Assert.That(failures, Is.Empty, string.Join("\n", failures.Select(failure => "FOUND " + failure)));
        await pair.CleanReturnAsync();
    }

    /// <summary>
    /// A do-after id or a Guid has no serializer: left in a data field, as a used mirror did, it makes the ship unsavable.
    /// </summary>
    [Test]
    public async Task RuntimeIdsAreNotSaved()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var factory = server.ResolveDependency<IComponentFactory>();
        var failures = new SortedSet<string>();

        await server.WaitPost(() =>
        {
            foreach (var registration in factory.GetAllRegistrations())
            {
                foreach (var member in registration.Type.GetMembers(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    if (member.GetCustomAttribute<DataFieldAttribute>() is not { CustomTypeSerializer: null })
                        continue;

                    var type = (member as FieldInfo)?.FieldType ?? (member as PropertyInfo)?.PropertyType;
                    if (type == null)
                        continue;

                    type = Nullable.GetUnderlyingType(type) ?? type;
                    if (type == typeof(DoAfterId) || type == typeof(Guid))
                        failures.Add($"{registration.Name}.{member.Name}");
                }
            }
        });

        Assert.That(failures, Is.Empty, string.Join("\n", failures));
        await pair.CleanReturnAsync();
    }

    /// <summary>A mirror keeps the id of the last haircut, and a bought deposit box its owner.</summary>
    [Test]
    public async Task ShipWithUsedMirrorAndDepositBoxCanBeSaved()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var thing = server.EntMan.SpawnEntity(null, map.GridCoords);
            server.EntMan.EnsureComponent<MagicMirrorComponent>(thing).DoAfter = new DoAfterId(thing, 1);
            var box = server.EntMan.EnsureComponent<SafetyDepositBoxComponent>(thing);
            box.BoxId = Guid.NewGuid();
            box.OwnerId = Guid.NewGuid();
            Assert.That(server.System<ShipyardSystem>().TrySaveShip(map.Grid, out _), Is.True);
        });

        await pair.CleanReturnAsync();
    }
}
