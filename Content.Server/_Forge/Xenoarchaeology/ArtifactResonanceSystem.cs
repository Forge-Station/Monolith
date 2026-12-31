using Content.Shared._Forge.Xenoarchaeology;
using Content.Shared.Popups;
using Content.Shared.Xenoarchaeology.Artifact;
using Content.Shared.Xenoarchaeology.Artifact.Components;

namespace Content.Server._Forge.Xenoarchaeology;

/// <summary>
/// Turns extracting points into a choice: push the artifact on for a bigger multiplier or cash in before a failed
/// attempt halves it. An effect the research server has not seen yet pays a discovery bonus.
/// </summary>
public sealed partial class ArtifactResonanceSystem : SharedArtifactResonanceSystem
{
    [Dependency] private SharedPopupSystem _popup = default!;

    /// <summary>What the first description of an effect adds, as a share of the node's own points.</summary>
    public const float DiscoveryBonus = 0.5f;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<XenoArtifactComponent, ArtifactUnlockingFinishedEvent>(OnUnlockingFinished);
    }

    private void OnUnlockingFinished(Entity<XenoArtifactComponent> ent, ref ArtifactUnlockingFinishedEvent args)
    {
        if (TerminatingOrDeleted(ent))
            return;

        if (args.UnlockedNode != null)
        {
            var resonance = EnsureComp<ArtifactResonanceComponent>(ent);
            resonance.Chain++;
            Dirty(ent, resonance);
            return;
        }

        if (!TryComp<ArtifactResonanceComponent>(ent, out var broken) || broken.Chain < 2)
            return;

        broken.Chain /= 2;
        Dirty(ent, broken);
        _popup.PopupEntity(Loc.GetString("artifact-resonance-broken",
            ("multiplier", MultiplierFor(broken.Chain).ToString("0.0"))), ent, PopupType.MediumCaution);
    }

    /// <summary>
    /// The points a server gets for the nodes being extracted: the chain multiplier over all of them and a bonus for
    /// every effect new to the server. Notes those effects down and starts the chain over.
    /// </summary>
    public int CashIn(EntityUid artifact, EntityUid server, List<(EntityUid Node, int Points)> nodes)
    {
        var points = 0f;
        var discoveries = 0;
        var journal = EnsureComp<ArtifactJournalComponent>(server);
        foreach (var (node, value) in nodes)
        {
            if (value <= 0)
                continue;

            points += value;
            if (Prototype(node)?.ID is not { } effect || !journal.Known.Add(effect))
                continue;

            points += value * DiscoveryBonus;
            discoveries++;
        }

        var total = (int) (points * GetMultiplier(artifact));
        if (total <= 0)
            return 0;

        RemComp<ArtifactResonanceComponent>(artifact);
        if (discoveries > 0)
        {
            _popup.PopupEntity(Loc.GetString("artifact-resonance-discovery", ("count", discoveries), ("points", total)),
                artifact, PopupType.Large);
        }

        return total;
    }
}
