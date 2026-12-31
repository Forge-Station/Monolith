using Content.Server.Administration;
using Content.Shared._Forge.LivingNpc.Components;
using Content.Shared.Administration;
using Robust.Shared.Console;

namespace Content.Server._Forge.LivingNpc;

/// <summary>Prints what living NPCs are up to: those nearby, or one by its net entity.</summary>
[AdminCommand(AdminFlags.Debug)]
public sealed partial class LivingNpcCommand : LocalizedEntityCommands
{
    [Dependency] private SharedTransformSystem _transform = default!;

    private const float Range = 24f;

    public override string Command => "livingnpc";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length == 0)
        {
            DumpNearby(shell);
            return;
        }

        if (args.Length > 1)
        {
            shell.WriteLine(Help);
            return;
        }

        if (!NetEntity.TryParse(args[0], out var net)
            || !EntityManager.TryGetEntity(net, out var uid)
            || !EntityManager.TryGetComponent(uid, out LivingNpcComponent? npc))
        {
            shell.WriteError(Loc.GetString("cmd-livingnpc-not-npc", ("entity", args[0])));
            return;
        }

        shell.WriteLine(Describe(uid.Value, npc));
    }

    private void DumpNearby(IConsoleShell shell)
    {
        if (shell.Player?.AttachedEntity is not { } player)
        {
            shell.WriteError(Loc.GetString("cmd-livingnpc-no-body"));
            return;
        }

        var found = false;
        var origin = _transform.GetMapCoordinates(player);
        var query = EntityManager.EntityQueryEnumerator<LivingNpcComponent>();
        while (query.MoveNext(out var uid, out var npc))
        {
            if (!_transform.GetMapCoordinates(uid).InRange(origin, Range))
                continue;

            shell.WriteLine(Describe(uid, npc));
            found = true;
        }

        if (!found)
            shell.WriteLine(Loc.GetString("cmd-livingnpc-none"));
    }

    private string Describe(EntityUid uid, LivingNpcComponent npc)
    {
        var mood = npc.Mood;
        var shift = EntityManager.TryGetComponent(uid, out LivingNpcRoutineComponent? routine)
            ? routine.PreferredSpot.ToString()
            : "-";
        return $"{EntityManager.ToPrettyString(uid)} intent={npc.CurrentIntent} shift={shift} asleep={npc.Asleep} " +
               $"mood(h={mood.Happiness:F2} f={mood.Fear:F2} a={mood.Anger:F2} e={mood.Energy:F2} s={mood.SocialNeed:F2}) " +
               $"speech={npc.QueuedSpeech ?? "-"}";
    }
}
