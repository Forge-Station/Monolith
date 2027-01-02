using Content.Server._NF.Tools.Components;
using Content.Shared.NPC;
using Content.Server.NPC.HTN;
using Content.Server._WG.Cowardice;
using Content.Shared._Forge.LivingNpc.Components;
using Content.Shared._WG.Traders;
using Content.Shared.Damage.Systems;
using Content.Shared.Mobs.Systems;
using Content.Shared.Storage.Components;

namespace Content.Server._Forge.Traders;

/// <summary>
/// Keeps the staff of our stations out of trouble: a trader that cannot be killed has no brain to run off with, its
/// counter cannot be taken apart, and nobody shuts a trader or a living NPC in a locker.
/// </summary>
public sealed partial class StationTraderSystem : EntitySystem
{
    [Dependency] private SharedGodmodeSystem _godmode = default!;
    [Dependency] private MobStateSystem _mobState = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<TraderComponent, InsertIntoEntityStorageAttemptEvent>(OnTraderInsert);
        SubscribeLocalEvent<LivingNpcComponent, InsertIntoEntityStorageAttemptEvent>(OnLivingNpcInsert);
    }

    /// <summary>Takes the brain and the cowardice off a trader that cannot be killed.</summary>
    public void Settle(EntityUid trader)
    {
        RemComp<HTNComponent>(trader);
        RemComp<ActiveNPCComponent>(trader);
        RemComp<WGCowardiceComponent>(trader);
    }

    /// <summary>Makes the counter of a trader that cannot be killed as lasting as the trader.</summary>
    public void ProtectTable(Entity<TraderComponent> trader)
    {
        if (trader.Comp.Killable || trader.Comp.Table is not { } table || TerminatingOrDeleted(table))
            return;

        _godmode.EnableGodmode(table);

        var tools = EnsureComp<DisableToolUseComponent>(table);
        tools.Anchoring = true;
        tools.Prying = true;
        tools.Screwing = true;
        tools.Cutting = true;
        tools.Welding = true;
        tools.Slicing = true;
        tools.Sawing = true;
    }

    private void OnTraderInsert(Entity<TraderComponent> ent, ref InsertIntoEntityStorageAttemptEvent args)
    {
        if (_mobState.IsAlive(ent))
            args.Cancelled = true;
    }

    private void OnLivingNpcInsert(Entity<LivingNpcComponent> ent, ref InsertIntoEntityStorageAttemptEvent args)
    {
        if (_mobState.IsAlive(ent))
            args.Cancelled = true;
    }
}
