using System.Collections;
using System.Linq;
using System.Reflection;

namespace Content.Server._Forge.Performance;

/// <summary>
/// Counts what the server holds: entities by prototype and by map, and the contents of every collection kept by a
/// system, a manager or a component. Two censuses of one round compared show what grows. It counts items, not bytes.
/// </summary>
public sealed class MemoryCensus
{
    /// <summary>Lists longer than this are counted without looking into their items.</summary>
    private const int MaxInspectedList = 100_000;

    private static readonly Dictionary<Type, FieldInfo[]> CollectionFields = new();

    public readonly Dictionary<string, int> Prototypes = new();
    public readonly Dictionary<string, int> Maps = new();
    public readonly Dictionary<string, int> Collections = new();

    /// <param name="collections">Also count collections, which stalls a full server for several seconds.</param>
    public static MemoryCensus Take(IEntityManager entMan, IDependencyCollection dependencies, bool collections)
    {
        var census = new MemoryCensus();
        var query = entMan.AllEntityQueryEnumerator<MetaDataComponent, TransformComponent>();
        while (query.MoveNext(out var meta, out var xform))
        {
            Add(census.Prototypes, meta.EntityPrototype?.ID ?? "(none)", 1);
            var map = xform.MapUid is { } uid && entMan.TryGetComponent(uid, out MetaDataComponent? mapMeta)
                ? $"{mapMeta.EntityName} ({uid})"
                : "nullspace";
            Add(census.Maps, map, 1);
        }

        if (collections)
            census.CountCollections(entMan, dependencies);

        return census;
    }

    /// <summary>What a count gained over an earlier one, largest first.</summary>
    public static string Gained(Dictionary<string, int> now, Dictionary<string, int>? before, int take)
    {
        return string.Join(", ", now
            .Select(p => (p.Key, Gain: p.Value - (before?.GetValueOrDefault(p.Key) ?? 0)))
            .Where(p => p.Gain > 0)
            .OrderByDescending(p => p.Gain)
            .Take(take)
            .Select(p => $"{p.Key} +{p.Gain}"));
    }

    private void CountCollections(IEntityManager entMan, IDependencyCollection dependencies)
    {
        foreach (var type in entMan.EntitySysManager.GetEntitySystemTypes())
        {
            if (entMan.EntitySysManager.TryGetEntitySystem(type, out var system))
                Measure(system, false);
        }

        var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
        foreach (var type in dependencies.GetRegisteredTypes())
        {
            if (dependencies.TryResolveType(type, out var manager) && seen.Add(manager))
                Measure(manager, false);
        }

        foreach (var uid in entMan.GetEntities())
        {
            foreach (var component in entMan.GetComponents(uid))
            {
                Measure(component, true);
            }
        }
    }

    private void Measure(object owner, bool component)
    {
        var ownerType = owner.GetType();
        if (!CollectionFields.TryGetValue(ownerType, out var fields))
            CollectionFields[ownerType] = fields = FindFields(ownerType, component);

        foreach (var field in fields)
        {
            if (field.GetValue(owner) is not { } value || Size(value) is not { } total)
                continue;

            if (value is IDictionary dictionary)
            {
                foreach (var inner in dictionary.Values)
                {
                    total += inner == null ? 0 : Size(inner) ?? 0;
                }
            }
            else if (value is IList { Count: < MaxInspectedList } list and not Array)
            {
                foreach (var inner in list)
                {
                    total += inner == null ? 0 : Size(inner) ?? 0;
                }
            }

            Add(Collections, $"{ownerType.Name}.{field.Name}", total);
        }
    }

    private static FieldInfo[] FindFields(Type owner, bool component)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        var found = new List<FieldInfo>();
        for (var type = owner; type != null && type != typeof(object); type = type.BaseType)
        {
            foreach (var field in type.GetFields(flags))
            {
                if (field.FieldType == typeof(string) || !typeof(IEnumerable).IsAssignableFrom(field.FieldType))
                    continue;

                // Every entity in a lookup tree points at the same tree: it would be counted once per entity.
                if (component && field.Name.Contains("Tree"))
                    continue;

                found.Add(field);
            }
        }

        return found.ToArray();
    }

    private static int? Size(object value)
    {
        return value switch
        {
            string => null,
            ICollection collection => collection.Count,
            // HashSet and the like have a count but are no ICollection.
            IEnumerable => value.GetType().GetProperty("Count", typeof(int))?.GetValue(value) as int?,
            _ => null,
        };
    }

    private static void Add(Dictionary<string, int> counts, string key, int amount)
    {
        counts[key] = counts.GetValueOrDefault(key) + amount;
    }
}
