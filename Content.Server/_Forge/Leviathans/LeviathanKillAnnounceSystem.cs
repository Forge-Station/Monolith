using Content.Server.Chat.Systems;
using Content.Server.Shuttles.Components;
using Content.Shared._Forge.Leviathans.Components;
using Content.Shared.Shuttles.Components;
using Content.Shared._Mono.Ships.Components;
using Content.Shared._NF.Shipyard.Components;
using Content.Shared.Damage;
using Content.Shared.Mobs;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;
using Robust.Shared.Player;

namespace Content.Server._Forge.Leviathans;

/// <summary>
/// Global announcement when an AI leviathan dies, naming the shuttle that landed the last hit.
/// </summary>
public sealed class LeviathanKillAnnounceSystem : EntitySystem
{
    [Dependency] private readonly ChatSystem _chat = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<LeviathanKillAnnounceComponent, DamageChangedEvent>(OnDamage);
        SubscribeLocalEvent<LeviathanKillAnnounceComponent, MobStateChangedEvent>(OnMobState);
    }

    private void OnDamage(Entity<LeviathanKillAnnounceComponent> ent, ref DamageChangedEvent args)
    {
        if (!args.DamageIncreased || args.Origin == null || TerminatingOrDeleted(args.Origin.Value))
            return;

        if (TryResolveAttackerShuttle(args.Origin.Value, out var shuttle))
            ent.Comp.LastAttackerShuttle = shuttle;
    }

    private void OnMobState(Entity<LeviathanKillAnnounceComponent> ent, ref MobStateChangedEvent args)
    {
        if (args.NewMobState != MobState.Dead || ent.Comp.Announced)
            return;

        ent.Comp.Announced = true;

        var typeName = Loc.GetString(ent.Comp.TypeLocale);
        var shuttleName = ResolveShuttleName(ent.Comp.LastAttackerShuttle);
        var message = Loc.GetString("forge-leviathan-kill-announce",
            ("type", typeName),
            ("shuttle", shuttleName));

        _chat.DispatchGlobalAnnouncement(message, Loc.GetString("forge-leviathan-kill-announce-sender"),
            playSound: true, colorOverride: Color.FromHex("#C44DFF"));
    }

    private bool TryResolveAttackerShuttle(EntityUid origin, out EntityUid shuttle)
    {
        shuttle = default;

        var current = origin;
        for (var i = 0; i < 8; i++)
        {
            if (TerminatingOrDeleted(current))
                break;

            if (HasComp<MapGridComponent>(current) && IsPlayerShuttle(current))
            {
                shuttle = current;
                return true;
            }

            var grid = Transform(current).GridUid;
            if (grid != null && IsPlayerShuttle(grid.Value))
            {
                shuttle = grid.Value;
                return true;
            }

            var parent = Transform(current).ParentUid;
            if (parent == current || parent == EntityUid.Invalid)
                break;

            current = parent;
        }

        if (TryComp<ActorComponent>(origin, out _))
        {
            var grid = Transform(origin).GridUid;
            if (grid != null && IsPlayerShuttle(grid.Value))
            {
                shuttle = grid.Value;
                return true;
            }
        }

        return false;
    }

    private bool IsPlayerShuttle(EntityUid grid)
    {
        return HasComp<ShuttleComponent>(grid) || HasComp<VesselComponent>(grid) || HasComp<ShuttleDeedComponent>(grid);
    }

    private string ResolveShuttleName(EntityUid? shuttle)
    {
        if (shuttle == null || TerminatingOrDeleted(shuttle.Value))
            return Loc.GetString("forge-leviathan-kill-announce-unknown-ship");

        if (TryComp<ShuttleDeedComponent>(shuttle.Value, out var deed))
        {
            var full = deed.ShuttleName ?? MetaData(shuttle.Value).EntityName;
            if (!string.IsNullOrWhiteSpace(deed.ShuttleNameSuffix))
                full = $"{full} {deed.ShuttleNameSuffix}";
            if (!string.IsNullOrWhiteSpace(full))
                return full;
        }

        var name = MetaData(shuttle.Value).EntityName;
        return string.IsNullOrWhiteSpace(name)
            ? Loc.GetString("forge-leviathan-kill-announce-unknown-ship")
            : name;
    }
}
