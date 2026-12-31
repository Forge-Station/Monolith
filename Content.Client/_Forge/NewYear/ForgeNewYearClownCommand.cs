using Robust.Shared.Console;

namespace Content.Client._Forge.NewYear;

/// <summary>Previews the New Year clown on this client without waiting for midnight.</summary>
public sealed partial class ForgeNewYearClownCommand : LocalizedEntityCommands
{
    [Dependency] private ForgeNewYearClownSystem _clown = default!;

    public override string Command => "newyearclown";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        var now = DateTime.Now;
        _clown.ShowClown(now.Month == 12 ? now.Year + 1 : now.Year);
    }
}
