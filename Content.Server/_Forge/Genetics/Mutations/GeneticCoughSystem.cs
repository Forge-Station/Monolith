using Content.Server.Chat.Systems;
using Content.Shared._Forge.Genetics.Mutations;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._Forge.Genetics.Mutations;

public sealed partial class GeneticCoughSystem : EntitySystem
{
    [Dependency] private ChatSystem _chat = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IRobustRandom _random = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<GeneticCoughComponent, ComponentStartup>(OnStartup);
    }

    private void OnStartup(Entity<GeneticCoughComponent> ent, ref ComponentStartup args)
    {
        ScheduleNext(ent);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        var query = EntityQueryEnumerator<GeneticCoughComponent>();
        while (query.MoveNext(out var uid, out var cough))
        {
            if (cough.Sources.Count == 0)
            {
                if (cough.NextIncident > _timing.CurTime)
                    continue;

                _chat.TryEmoteWithChat(uid, cough.Emote, ignoreActionBlocker: true, forceEmote: true);
                ScheduleNext((uid, cough));
                continue;
            }

            foreach (var source in cough.Sources.Values)
            {
                if (source.NextIncident > _timing.CurTime)
                    continue;

                _chat.TryEmoteWithChat(uid, source.Emote, ignoreActionBlocker: true, forceEmote: true);
                source.NextIncident = _timing.CurTime + TimeSpan.FromSeconds(Delay(source.MinInterval, source.MaxInterval));
            }
        }
    }

    private void ScheduleNext(Entity<GeneticCoughComponent> ent)
    {
        ent.Comp.NextIncident = _timing.CurTime + TimeSpan.FromSeconds(Delay(ent.Comp.MinInterval, ent.Comp.MaxInterval));
    }

    private float Delay(float min, float max)
    {
        if (max < min)
            (min, max) = (max, min);

        return _random.NextFloat(min, max);
    }
}
