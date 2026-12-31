using Content.Shared._WF.Xenonids.Maturing;
using Content.Shared._WF.Xenonids.Name;
using Content.Shared._WF.Xenonids.Rank;
using Content.Shared.NameModifier.EntitySystems;

namespace Content.Shared._Forge.Xenonids.Rank;

public sealed partial class XenoRankNameSystem : EntitySystem
{
    public override void Initialize()
    {
        // Before the xeno name, so the mind's character name it stores already has the rank.
        SubscribeLocalEvent<XenoRankComponent, RefreshNameModifiersEvent>(OnRefreshNameModifiers,
            before: [typeof(SharedXenoNameSystem)]);
    }

    private void OnRefreshNameModifiers(Entity<XenoRankComponent> ent, ref RefreshNameModifiersEvent args)
    {
        // An immature xeno already has its own prefix.
        if (HasComp<XenoMaturingComponent>(ent) || !TryComp(ent, out XenoRankNamesComponent? names))
            return;

        // Ranks above the highest named one keep that name.
        var best = -1;
        foreach (var rank in names.RankNames.Keys)
        {
            if (rank <= ent.Comp.Rank && rank > best)
                best = rank;
        }

        if (best >= 0)
            args.AddModifier(names.RankNames[best], priority: -1);
    }
}
