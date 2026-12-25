using Content.Shared._Forge.LivingNpc;
using Content.Shared._Forge.LivingNpc.Components;
using Content.Shared.IdentityManagement;
using Robust.Shared.Timing;

namespace Content.Server._Forge.LivingNpc;

public sealed partial class LivingNpcMemorySystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;

    /// <summary>How long a blow is held against someone.</summary>
    private static readonly TimeSpan GrudgeTime = TimeSpan.FromMinutes(5);

    /// <summary>How long a new face stays interesting.</summary>
    private static readonly TimeSpan StrangerTime = TimeSpan.FromSeconds(20);

    /// <summary>Treatment comes in many small ticks, which count as one good deed.</summary>
    private static readonly TimeSpan HelpCooldown = TimeSpan.FromSeconds(30);

    public LivingNpcMemoryEntry GetOrCreate(LivingNpcMemoryComponent memory, EntityUid other)
    {
        if (memory.Entries.TryGetValue(other, out var entry))
            return entry;

        while (memory.Entries.Count >= LivingNpcMemoryComponent.MaxEntries)
            EvictOldest(memory);

        entry = new LivingNpcMemoryEntry
        {
            Entity = other,
            FirstSeen = _timing.CurTime,
            LastSeen = _timing.CurTime,
        };
        memory.Entries[other] = entry;
        return entry;
    }

    public void NoteSeen(EntityUid npc, LivingNpcMemoryComponent memory, EntityUid other)
    {
        if (npc == other || TerminatingOrDeleted(other))
            return;

        var entry = GetOrCreate(memory, other);
        entry.LastSeen = _timing.CurTime;
        entry.RememberedName ??= Identity.Name(other, EntityManager, npc);
    }

    public void NoteTalk(EntityUid npc, LivingNpcMemoryComponent memory, EntityUid other)
    {
        var entry = GetOrCreate(memory, other);
        entry.LastTalked = _timing.CurTime;
        entry.TimesTalked++;
        entry.RememberedName ??= Identity.Name(other, EntityManager, npc);
        // Talking slightly warms the relationship unless they already hurt us a lot.
        if (entry.Reputation > -0.6f)
            entry.Reputation = Math.Clamp(entry.Reputation + 0.04f, -1f, 1f);
    }

    public void NoteHurt(LivingNpcMemoryComponent memory, EntityUid other)
    {
        var entry = GetOrCreate(memory, other);
        entry.HurtMe = true;
        entry.LastHurt = _timing.CurTime;
        entry.LastSeen = _timing.CurTime;
        entry.Reputation = Math.Clamp(entry.Reputation - 0.45f, -1f, 1f);
    }

    public void ForgiveHurt(LivingNpcMemoryComponent memory, EntityUid other)
    {
        if (memory.Entries.TryGetValue(other, out var entry))
            entry.HurtMe = false;
    }

    public void NoteHelp(LivingNpcMemoryComponent memory, EntityUid other)
    {
        var entry = GetOrCreate(memory, other);
        if (entry.HelpedMe && _timing.CurTime < entry.LastHelped + HelpCooldown)
            return;

        entry.LastHelped = _timing.CurTime;
        entry.HelpedMe = true;
        entry.Reputation = Math.Clamp(entry.Reputation + 0.35f, -1f, 1f);
    }

    public float GetReputation(LivingNpcMemoryComponent memory, EntityUid other)
    {
        return memory.Entries.TryGetValue(other, out var entry) ? entry.Reputation : 0f;
    }

    /// <summary>Whether they hurt this NPC recently. Mere rudeness is no reason to run or fight.</summary>
    public bool HasGrudge(LivingNpcMemoryComponent memory, EntityUid other)
    {
        return memory.Entries.TryGetValue(other, out var entry)
               && entry.HurtMe
               && _timing.CurTime < entry.LastHurt + GrudgeTime;
    }

    /// <summary>Whether this is somebody they have only just laid eyes on.</summary>
    public bool IsStranger(LivingNpcMemoryComponent memory, EntityUid other)
    {
        return !memory.Entries.TryGetValue(other, out var entry)
               || entry.TimesTalked == 0 && _timing.CurTime < entry.FirstSeen + StrangerTime;
    }

    private static void EvictOldest(LivingNpcMemoryComponent memory)
    {
        EntityUid? oldest = null;
        var oldestTime = TimeSpan.MaxValue;
        foreach (var (uid, entry) in memory.Entries)
        {
            if (entry.LastSeen < oldestTime)
            {
                oldestTime = entry.LastSeen;
                oldest = uid;
            }
        }

        if (oldest != null)
            memory.Entries.Remove(oldest.Value);
    }
}
