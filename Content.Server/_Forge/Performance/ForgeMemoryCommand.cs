using System.Diagnostics;
using Content.Server.Administration;
using Content.Shared.Administration;
using Robust.Shared.Console;

namespace Content.Server._Forge.Performance;

/// <summary>
/// Prints the server's memory and what the world gained since the command was last used, to the console and the log.
/// Run it early in a round and again once memory has grown.
/// </summary>
[AdminCommand(AdminFlags.Host)]
public sealed partial class ForgeMemoryCommand : LocalizedEntityCommands
{
    [Dependency] private IDependencyCollection _dependencies = default!;
    [Dependency] private ILogManager _logs = default!;

    private const int Shown = 30;
    private const long Megabyte = 1024 * 1024;

    private static MemoryCensus? _last;

    public override string Command => "forge_memory";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length > 1 || args.Length == 1 && args[0] != "full")
        {
            shell.WriteError(Help);
            return;
        }

        var full = args.Length == 1;
        var gc = GC.GetGCMemoryInfo();
        using var process = Process.GetCurrentProcess();
        var census = MemoryCensus.Take(EntityManager, _dependencies, full);
        var last = _last;

        var lines = new List<string>
        {
            $"process {process.WorkingSet64 / Megabyte} MB, managed {GC.GetTotalMemory(false) / Megabyte} MB, "
            + $"live after last GC {gc.HeapSizeBytes / Megabyte} MB, committed {gc.TotalCommittedBytes / Megabyte} MB, "
            + $"fragmented {gc.FragmentedBytes / Megabyte} MB, GCs {GC.CollectionCount(0)}/{GC.CollectionCount(1)}/{GC.CollectionCount(2)}",
            $"{EntityManager.EntityCount} entities",
            "maps: " + MemoryCensus.Gained(census.Maps, null, Shown),
            "prototypes gained: " + MemoryCensus.Gained(census.Prototypes, last?.Prototypes, Shown),
        };

        // A short census has no collections to compare with; the last full one's are kept for the next full one.
        if (full)
            lines.Add("collections gained: " + MemoryCensus.Gained(census.Collections, last?.Collections, Shown));
        else if (last != null)
        {
            foreach (var (name, count) in last.Collections)
                census.Collections[name] = count;
        }

        _last = census;

        var sawmill = _logs.GetSawmill("forge.memory");
        foreach (var line in lines)
        {
            shell.WriteLine(line);
            sawmill.Info(line);
        }
    }

    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        return args.Length == 1 ? CompletionResult.FromOptions(["full"]) : CompletionResult.Empty;
    }
}
