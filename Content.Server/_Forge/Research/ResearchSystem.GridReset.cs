using System.Linq;
using Content.Shared.Research.Components;

namespace Content.Server.Research.Systems;

/// <summary>
/// Forge: wipes the research progress kept aboard a grid, used before a shuttle goes into the account hangar
/// so R&amp;D does not carry over between rounds. Lives in the research partial because the databases are
/// access-restricted to it.
/// </summary>
public sealed partial class ResearchSystem
{
    /// <summary>
    /// Research state of a grid captured before <see cref="ResetGridResearch"/>, to undo it if the caller fails.
    /// </summary>
    public sealed class GridResearchSnapshot
    {
        internal readonly List<(EntityUid Uid, string? Main, List<string> Cards, List<string> Disciplines, List<string> Techs, List<string> Recipes)> Databases = new();
        internal readonly List<(EntityUid Uid, int Points)> Servers = new();
        internal readonly List<(EntityUid Uid, List<string> Techs)> Disks = new();
    }

    /// <summary>
    /// Returns every research database, server and disciplines disk on the grid (including ones inside
    /// containers) to its prototype state: unlocked technologies and recipes, technology cards, points.
    /// Disks stay inserted and keep the disciplines they grant, but forget the technologies written to them.
    /// </summary>
    public GridResearchSnapshot ResetGridResearch(EntityUid grid)
    {
        var snapshot = new GridResearchSnapshot();

        var disks = EntityQueryEnumerator<DisciplinesDiskComponent, TransformComponent>();
        while (disks.MoveNext(out var uid, out var disk, out var xform))
        {
            if (xform.GridUid != grid)
                continue;

            snapshot.Disks.Add((uid, disk.UnlockedTechnologies.ToList()));
            disk.UnlockedTechnologies = PrototypeComp<DisciplinesDiskComponent>(uid)?.UnlockedTechnologies.ToList() ?? new();
            Dirty(uid, disk);
        }

        var servers = EntityQueryEnumerator<ResearchServerComponent, TransformComponent>();
        while (servers.MoveNext(out var uid, out var server, out var xform))
        {
            if (xform.GridUid != grid)
                continue;

            snapshot.Servers.Add((uid, server.Points));
            server.Points = PrototypeComp<ResearchServerComponent>(uid)?.Points ?? 0;
            Dirty(uid, server);
        }

        var databases = EntityQueryEnumerator<TechnologyDatabaseComponent, TransformComponent>();
        while (databases.MoveNext(out var uid, out var db, out var xform))
        {
            if (xform.GridUid != grid)
                continue;

            snapshot.Databases.Add((uid,
                db.MainDiscipline,
                db.CurrentTechnologyCards.ToList(),
                db.SupportedDisciplines.ToList(),
                db.UnlockedTechnologies.ToList(),
                db.UnlockedRecipes.ToList()));

            var original = PrototypeComp<TechnologyDatabaseComponent>(uid);
            db.MainDiscipline = original?.MainDiscipline;
            db.UnlockedTechnologies = original?.UnlockedTechnologies.ToList() ?? new();
            db.UnlockedRecipes = original?.UnlockedRecipes.ToList() ?? new();
            db.CurrentTechnologyCards = new();

            // A server keeps the disciplines its inserted disks grant; everything else goes back to the prototype.
            var disciplines = original?.SupportedDisciplines.ToList() ?? new();
            if (TryComp<ResearchServerComponent>(uid, out var server))
            {
                foreach (var diskUid in server.InsertedDisks)
                {
                    if (!TryComp<DisciplinesDiskComponent>(diskUid, out var disk))
                        continue;

                    disciplines.AddRange(disk.Disciplines.Where(d => !disciplines.Contains(d)));
                }
            }

            db.SupportedDisciplines = disciplines;
            Dirty(uid, db);
            UpdateTechnologyCards(uid, db);
        }

        return snapshot;
    }

    /// <summary>
    /// Puts back what <see cref="ResetGridResearch"/> took, for entities that still exist.
    /// </summary>
    public void RestoreGridResearch(GridResearchSnapshot snapshot)
    {
        foreach (var (uid, techs) in snapshot.Disks)
        {
            if (!TryComp<DisciplinesDiskComponent>(uid, out var disk))
                continue;

            disk.UnlockedTechnologies = techs;
            Dirty(uid, disk);
        }

        foreach (var (uid, points) in snapshot.Servers)
        {
            if (!TryComp<ResearchServerComponent>(uid, out var server))
                continue;

            server.Points = points;
            Dirty(uid, server);
        }

        foreach (var (uid, main, cards, disciplines, techs, recipes) in snapshot.Databases)
        {
            if (!TryComp<TechnologyDatabaseComponent>(uid, out var db))
                continue;

            db.MainDiscipline = main;
            db.CurrentTechnologyCards = cards;
            db.SupportedDisciplines = disciplines;
            db.UnlockedTechnologies = techs;
            db.UnlockedRecipes = recipes;
            Dirty(uid, db);
        }
    }

    private T? PrototypeComp<T>(EntityUid uid) where T : IComponent, new()
    {
        return MetaData(uid).EntityPrototype is { } proto && proto.TryComp<T>(out var comp, EntityManager.ComponentFactory)
            ? comp
            : default;
    }
}
