using Content.Server._WG.SectorControl.Systems;
using Content.Shared._Forge.Company;
using Content.Shared._Mono.Company;
using Content.Shared._WG.SectorControl;
using Content.Shared.Administration;
using Robust.Shared.Console;
using Robust.Shared.Prototypes;

namespace Content.Server._Forge.Company;

/// <summary>Lists the hex goals of the player's company and how far each has got.</summary>
[AnyCommand]
public sealed partial class CompanyHexObjectivesCommand : LocalizedEntityCommands
{
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private CompanyHexObjectiveSystem _objectives = default!;
    [Dependency] private WGSectorTerritorySystem _territory = default!;

    public override string Command => "companyobjectives";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (shell.Player?.AttachedEntity is not { } body ||
            !EntityManager.TryGetComponent(body, out CompanyComponent? member) ||
            member.CompanyName == "None")
        {
            shell.WriteLine(Loc.GetString("cmd-companyobjectives-no-company"));
            return;
        }

        var company = member.CompanyName;
        WGSectorFactionPrototype? faction = null;
        foreach (var proto in _prototypes.EnumeratePrototypes<WGSectorFactionPrototype>())
        {
            if (proto.PlayerBeacons && proto.Company == company)
            {
                faction = proto;
                break;
            }
        }

        var any = false;
        foreach (var objective in _prototypes.EnumeratePrototypes<CompanyHexObjectivePrototype>())
        {
            if (!CompanyHexObjectiveSystem.AppliesTo(objective, company))
                continue;

            any = true;
            var have = faction == null
                ? 0
                : _objectives.SteadyCells(_territory.SectorMap, faction.ID, objective).Count;
            shell.WriteLine(Loc.GetString("cmd-companyobjectives-line",
                ("name", Loc.GetString(objective.Name)),
                ("purpose", Loc.GetString(objective.Purpose)),
                ("have", Math.Min(have, objective.Cells)),
                ("cells", objective.Cells),
                ("minutes", objective.HoldMinutes),
                ("km", (int) (objective.MinDistance / 1000f)),
                ("waves", objective.Waves),
                ("reward", objective.Reward)));
        }

        if (!any)
            shell.WriteLine(Loc.GetString("cmd-companyobjectives-none"));
    }
}
