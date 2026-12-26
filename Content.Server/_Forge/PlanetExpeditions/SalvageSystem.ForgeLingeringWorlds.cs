using Content.Server._WF.PlanetExpeditions;

namespace Content.Server.Salvage;

/// <summary>
/// A world spawned for a claim is not torn down under the crew as soon as the objectives are done: it stays until
/// the mission clock runs out, while the station is already free to claim the next one.
/// </summary>
public sealed partial class SalvageSystem
{
    private static readonly TimeSpan ForgeWorldWarning = TimeSpan.FromMinutes(5);

    private readonly List<(EntityUid Station, WFPlanetExpeditionActive Active)> _forgeLingering = new();
    private readonly HashSet<EntityUid> _forgeWarnedWorlds = new();

    private void ForgeKeepWorld(EntityUid station, WFPlanetExpeditionActive active)
    {
        _forgeLingering.Add((station, active));

        var minutes = (int) Math.Ceiling(Math.Max(0, (active.EndTime - _timing.CurTime).TotalMinutes));
        WfAnnounce(station, active, Loc.GetString("forge-expedition-world-stays", ("minutes", minutes)));
    }

    private void ForgeUpdateLingeringWorlds()
    {
        ForgeUpdateExpeditionTimers();

        for (var i = _forgeLingering.Count - 1; i >= 0; i--)
        {
            var (station, active) = _forgeLingering[i];
            var remaining = active.EndTime - _timing.CurTime;

            if (remaining > TimeSpan.Zero)
            {
                if (remaining < ForgeWorldWarning && _forgeWarnedWorlds.Add(active.Network))
                {
                    WfAnnounce(station, active, Loc.GetString("forge-expedition-world-closing",
                        ("minutes", (int) ForgeWorldWarning.TotalMinutes)));
                }

                continue;
            }

            _forgeLingering.RemoveAt(i);
            _forgeWarnedWorlds.Remove(active.Network);
            ForgeDeleteWorld(active);
        }
    }

    private void ForgeDeleteWorld(WFPlanetExpeditionActive active)
    {
        // A borrowed sector world always stays.
        if (!active.OwnsWorld)
            return;

        if (active.Network != default && !TerminatingOrDeleted(active.Network))
            _wfNetworks.DeleteNetwork(active.Network);

        if (active.Body != default && !TerminatingOrDeleted(active.Body))
            QueueDel(active.Body);
    }
}
