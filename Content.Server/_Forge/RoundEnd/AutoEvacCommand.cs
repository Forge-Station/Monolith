using Content.Server.Administration;
using Content.Server.Administration.Logs;
using Content.Server.RoundEnd;
using Content.Shared.Administration;
using Content.Shared.Database;
using Robust.Shared.Console;

namespace Content.Server._Forge.RoundEnd;

/// <summary>Turns the automatic end of the current shift off and on: <c>autoevac [on|off]</c>.</summary>
[AdminCommand(AdminFlags.Round)]
public sealed partial class AutoEvacCommand : LocalizedEntityCommands
{
    [Dependency] private IAdminLogManager _adminLog = default!;
    [Dependency] private AutoEvacSystem _autoEvac = default!;
    [Dependency] private RoundEndSystem _roundEnd = default!;

    public override string Command => "autoevac";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        switch (args)
        {
            case []:
                break;
            case ["on"]:
                Set(shell, false);
                break;
            case ["off"]:
                Set(shell, true);
                break;
            default:
                shell.WriteError(Help);
                return;
        }

        shell.WriteLine(Loc.GetString(_autoEvac.Held ? "cmd-autoevac-off" : "cmd-autoevac-on"));
        // A shuttle already on its way is not ours to turn back, but it would still end the shift.
        if (_autoEvac.Held && _roundEnd.IsRoundEndRequested())
            shell.WriteLine(Loc.GetString("cmd-autoevac-already-called"));
    }

    private void Set(IConsoleShell shell, bool held)
    {
        if (_autoEvac.SetHeld(held))
            _adminLog.Add(LogType.AdminCommands, LogImpact.High, $"{shell.Player?.Name ?? "Server console"} turned the automatic end of the shift {(held ? "off" : "on")}");
    }

    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        return args.Length == 1
            ? CompletionResult.FromHintOptions(new[] { "on", "off" }, Loc.GetString("cmd-autoevac-hint"))
            : CompletionResult.Empty;
    }
}
