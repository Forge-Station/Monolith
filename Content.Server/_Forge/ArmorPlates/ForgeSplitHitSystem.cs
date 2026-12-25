using Content.Shared._Forge.ArmorPlates;
using Content.Shared._Forge.AutoHelmet;
using Content.Shared._Onyx.Wounds;
using Content.Shared._Shitmed.Targeting;
using Content.Shared._WF.Wolfmed.Targeting;
using Content.Shared.Body.Part;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;

namespace Content.Server._Forge.ArmorPlates;

/// <summary>
/// RIP-style rounds: half the hit stays where it landed, the other half is shared evenly by the neighbouring parts.
/// </summary>
/// <remarks>
/// The neighbours' shares are dealt on the next tick as hits of their own from the same shooter, so each meets its
/// zone's plate, or the flesh where the zone is open. They cannot be dealt inside the first hit: the routing refuses
/// a second pass on a body while one is running.
/// </remarks>
public sealed class ForgeSplitHitSystem : EntitySystem
{
    [Dependency] private ForgeAutoHelmetSystem _autoHelmet = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private WoundTargetResolver _targets = default!;

    private readonly List<PendingShare> _pending = new();
    private bool _applying;

    private readonly record struct PendingShare(
        EntityUid Body,
        TargetBodyPart Target,
        DamageSpecifier Damage,
        EntityUid? Origin,
        EntityUid? Tool,
        float ArmorPenetration);

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<WoundHostComponent, PartDamageModifyEvent>(OnPartDamageModify);
    }

    private void OnPartDamageModify(Entity<WoundHostComponent> ent, ref PartDamageModifyEvent args)
    {
        // Here because a body takes one subscription to this event, and it comes before the worn armour sees the hit.
        if (args.PartType == BodyPartType.Head && args.Origin != null && !args.IsExplosion && args.Damage.AnyPositive())
            _autoHelmet.OnHeadHit(ent);

        if (_applying || args.IsExplosion || args.Origin == null ||
            args.Tool is not { } tool || !TryComp(tool, out ForgeSplitHitComponent? split) || split.Share <= 0f)
            return;

        var neighbours = new List<TargetBodyPart>();
        foreach (var target in Neighbours(args.PartType, args.Symmetry))
        {
            if (_targets.TryResolveExact(ent, target, out _))
                neighbours.Add(target);
        }

        if (neighbours.Count == 0)
            return;

        var share = Math.Clamp(split.Share, 0f, 1f);
        var each = args.Damage * (share / neighbours.Count);
        each.TrimZeros();
        if (each.Empty)
            return;

        args.Damage = args.Damage * (1f - share);
        foreach (var target in neighbours)
        {
            _pending.Add(new PendingShare(ent, target, new DamageSpecifier(each), args.Origin, tool, args.ArmorPenetration));
        }
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        if (_pending.Count == 0)
            return;

        var batch = _pending.ToArray();
        _pending.Clear();

        _applying = true;
        try
        {
            foreach (var share in batch)
            {
                if (TerminatingOrDeleted(share.Body))
                    continue;

                var origin = share.Origin is { } o && !TerminatingOrDeleted(o) ? o : (EntityUid?) null;
                var tool = share.Tool is { } t && !TerminatingOrDeleted(t) ? t : (EntityUid?) null;
                _damageable.TryChangeDamage(share.Body,
                    share.Damage,
                    origin: origin ?? share.Body,
                    armorPenetration: share.ArmorPenetration,
                    canEvade: false,
                    targetPart: share.Target,
                    tool: tool);
            }
        }
        finally
        {
            _applying = false;
        }
    }

    /// <summary>The parts next to the one a round struck.</summary>
    public static IEnumerable<TargetBodyPart> Neighbours(BodyPartType type, BodyPartSymmetry symmetry)
    {
        var left = symmetry == BodyPartSymmetry.Left;
        switch (type)
        {
            case BodyPartType.Torso:
                yield return TargetBodyPart.Head;
                yield return TargetBodyPart.LeftArm;
                yield return TargetBodyPart.RightArm;
                yield return TargetBodyPart.LeftLeg;
                yield return TargetBodyPart.RightLeg;
                break;
            case BodyPartType.Head:
                yield return TargetBodyPart.Torso;
                break;
            case BodyPartType.Arm:
                yield return TargetBodyPart.Torso;
                yield return left ? TargetBodyPart.LeftHand : TargetBodyPart.RightHand;
                break;
            case BodyPartType.Hand:
                yield return left ? TargetBodyPart.LeftArm : TargetBodyPart.RightArm;
                break;
            case BodyPartType.Leg:
                yield return TargetBodyPart.Torso;
                yield return left ? TargetBodyPart.LeftFoot : TargetBodyPart.RightFoot;
                break;
            case BodyPartType.Foot:
                yield return left ? TargetBodyPart.LeftLeg : TargetBodyPart.RightLeg;
                break;
        }
    }
}
