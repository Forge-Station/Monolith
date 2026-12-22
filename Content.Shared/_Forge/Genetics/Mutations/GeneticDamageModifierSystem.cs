using Content.Shared.Damage;
using Content.Shared.Damage.Systems;

namespace Content.Shared._Forge.Genetics.Mutations;

public sealed class GeneticDamageModifierSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<GeneticDamageModifierComponent, DamageModifyEvent>(OnModify);
    }

    private void OnModify(Entity<GeneticDamageModifierComponent> ent, ref DamageModifyEvent args)
    {
        var product = ent.Comp.Factors.Count == 0 ? ent.Comp.Coefficient : 1f;
        foreach (var factor in ent.Comp.Factors.Values)
            product *= factor;

        args.Damage *= product;
    }
}
