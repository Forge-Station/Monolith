using Content.Server._WF.Wolfmed.Life;
using Content.Shared._Forge.CCVars;
using Content.Shared.Body.Part;
using Content.Shared.Body.Systems;
using Content.Shared.Damage;
using Content.Shared.Damage.Prototypes;
using Robust.Shared.Configuration;
using Robust.Shared.Prototypes;

namespace Content.Server._Forge.Wolfmed;

/// <summary>
/// Traumatic shock for the armour rework: the torso and head take a body down by how hurt they are. Brute and burn
/// on those parts past forge.wolfmed.trauma_down downs it and past forge.wolfmed.trauma_out knocks it out, so the
/// damage that gets past a plate decides the fight the way the rework's TTK table counts it. Limbs never count.
/// </summary>
public sealed class ForgeTraumaticShockSystem : EntitySystem
{
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private SharedBodySystem _body = default!;
    [Dependency] private WolfmedShutdownSystem _shutdown = default!;

    private static readonly ProtoId<DamageTypePrototype>[] Types = ["Blunt", "Slash", "Piercing", "Heat"];

    /// <summary>Brute and burn on the torso and head.</summary>
    public float GetTrauma(EntityUid body)
    {
        var total = 0f;
        foreach (var (part, comp) in _body.GetBodyChildren(body))
        {
            if (comp.PartType is not (BodyPartType.Torso or BodyPartType.Head) ||
                !TryComp(part, out DamageableComponent? damageable))
                continue;

            foreach (var type in Types)
            {
                if (damageable.Damage.DamageDict.TryGetValue(type, out var amount))
                    total += amount.Float();
            }
        }

        return total;
    }

    /// <summary>The consciousness input: how far past the Downed and Unconscious lines, 1 at the line.</summary>
    public (float Down, float Out) GetLevels(EntityUid body)
    {
        var outLine = _config.GetCVar(ForgeCCVars.TraumaOut);
        if (outLine <= 0f || _shutdown.IsMechanical(body))
            return (0f, 0f);

        var trauma = GetTrauma(body);
        var downLine = _config.GetCVar(ForgeCCVars.TraumaDown);
        var down = downLine > 0f ? trauma / downLine : 0f;
        return (down, trauma / outLine);
    }
}
