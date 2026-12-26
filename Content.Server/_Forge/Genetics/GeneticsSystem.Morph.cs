using Content.Server._EinsteinEngines.Language;
using Content.Server._Forge.Genetics.Components;
using Content.Server.Polymorph.Components;
using Content.Server.Polymorph.Systems;
using Content.Shared._EinsteinEngines.Language;
using Content.Shared._Forge.Genetics;
using Content.Shared._Forge.Genetics.Components;
using Content.Shared.Damage;
using Content.Shared.Humanoid;
using Content.Shared.Humanoid.Markings;
using Content.Shared.Humanoid.Prototypes;
using Content.Shared.Polymorph;
using Robust.Server.Containers;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Server._Forge.Genetics;

public sealed partial class GeneticsSystem
{
    [Dependency] private PolymorphSystem _polymorph = default!;
    [Dependency] private SharedHumanoidAppearanceSystem _humanoid = default!;
    [Dependency] private LanguageSystem _languages = default!;
    [Dependency] private ContainerSystem _containers = default!;

    /// <summary>Chance a species rewrite never lets the old body back, even after death.</summary>
    private const float PermanentSpeciesChance = 0.05f;

    /// <summary>Chance an animal form keeps only that animal's speech and hearing.</summary>
    private const float FeralSpeechChance = 0.15f;

    private void InitializeMorph()
    {
        SubscribeLocalEvent<GenomeComponent, GeneActivatedEvent>(OnGeneActivatedMorph);
        SubscribeLocalEvent<GenomeComponent, GeneDeactivatedEvent>(OnGeneDeactivatedMorph);
    }

    private void OnGeneActivatedMorph(Entity<GenomeComponent> ent, ref GeneActivatedEvent args)
    {
        ApplyMorphEffects(ent, args.GeneId);
    }

    private void OnGeneDeactivatedMorph(Entity<GenomeComponent> ent, ref GeneDeactivatedEvent args)
    {
        RemoveMorphEffects(ent, args.GeneId);
    }

    private void ApplyMorphEffects(EntityUid uid, string geneId)
    {
        var payload = GetOrCreatePayload(geneId);
        var target = uid;

        // ContainerSlot cannot hold both parent and child. Polymorph tries to insert the child while the
        // parent still occupies the scanner, then banishes the parent — leaving the new body outside.
        var hadScanner = TryGetDnaScanner(uid, out _, out var scannerComp);

        if (payload.Polymorph != null && !HasComp<PolymorphedEntityComponent>(uid))
        {
            var child = _polymorph.PolymorphEntity(uid, payload.Polymorph.Value);
            if (child != null)
            {
                TransferGenome(uid, child.Value, reapplyComponents: true);
                target = child.Value;
                MaybeFeralSpeech(target, payload.Polymorph.Value);

                if (hadScanner && scannerComp.BodyContainer.ContainedEntity == null)
                {
                    _containers.Insert(child.Value, scannerComp.BodyContainer);
                    EnsureComp<GenomeComponent>(child.Value);
                }
            }
        }

        ApplyMorphExtras(target, geneId);
    }

    private bool TryGetDnaScanner(EntityUid uid, out EntityUid scannerUid, out DnaModifierScannerComponent scannerComp)
    {
        scannerUid = default;
        scannerComp = null!;
        if (!_containers.TryGetContainingContainer(uid, out var cont))
            return false;

        if (cont.ID != DnaModifierScannerComponent.ContainerId)
            return false;

        if (!TryComp(cont.Owner, out DnaModifierScannerComponent? found))
            return false;

        scannerUid = cont.Owner;
        scannerComp = found;
        return true;
    }

    private void RemoveMorphEffects(EntityUid uid, string geneId)
    {
        if (!TryComp<GeneticMorphComponent>(uid, out var morph))
            return;

        RestoreLimb(uid, geneId, morph);

        if (morph.Markings.Remove(geneId, out var marking) &&
            TryComp<HumanoidAppearanceComponent>(uid, out var humanoid) &&
            Prototypes.TryIndex<MarkingPrototype>(marking, out var markingProto))
        {
            humanoid.MarkingSet.Remove(markingProto.MarkingCategory, marking);
            Dirty(uid, humanoid);
        }

        RestoreSpecies(uid, geneId, morph);

        var payload = GetOrCreatePayload(geneId);
        if (payload.Polymorph == null || !TryComp<PolymorphedEntityComponent>(uid, out var poly))
            return;

        var parent = poly.Parent;
        TransferGenome(uid, parent, reapplyComponents: false);
        _polymorph.Revert((uid, poly));

        if (!TryComp<GenomeComponent>(parent, out var parentGenome))
            return;

        foreach (var (id, state) in parentGenome.Genes)
        {
            if (!state.Active)
                continue;

            if (state.AppliedComponents.Count == 0)
                ApplyGeneComponents(parent, id, state);

            if (id != geneId)
                ApplyMorphExtras(parent, id);
        }

        RefreshVisuals(parent, parentGenome);
        Dirty(parent, parentGenome);
    }

    private void ApplyMorphExtras(EntityUid uid, string geneId)
    {
        var payload = GetOrCreatePayload(geneId);
        var morph = EnsureComp<GeneticMorphComponent>(uid);

        ApplySpeciesForm(uid, geneId, payload, morph);

        if (payload.Marking != null && !morph.Markings.ContainsKey(geneId))
        {
            _humanoid.AddMarking(uid, payload.Marking, forced: true);
            morph.Markings[geneId] = payload.Marking;
        }

        ApplyLimbReplacement(uid, geneId, payload, morph);
        ApplyBodySprites(uid, geneId, morph);
    }

    /// <summary>
    /// Lays the gene's own body over every layer the species draws. RestoreLimb puts the old layers back.
    /// </summary>
    private void ApplyBodySprites(EntityUid uid, string geneId, GeneticMorphComponent morph)
    {
        if (morph.LimbLayers.ContainsKey(geneId)
            || !Prototypes.TryIndex<GenePrototype>(geneId, out var gene)
            || gene.BodySprites.Count == 0
            || !TryComp<HumanoidAppearanceComponent>(uid, out var humanoid)
            || !Prototypes.TryIndex<SpeciesPrototype>(humanoid.Species, out var species)
            || !Prototypes.TryIndex<HumanoidSpeciesBaseSpritesPrototype>(species.SpriteSet, out var sprites))
            return;

        var previous = new Dictionary<HumanoidVisualLayers, CustomBaseLayerInfo?>();
        foreach (var layer in sprites.Sprites.Keys)
        {
            previous[layer] = humanoid.CustomBaseLayers.TryGetValue(layer, out var info) ? info : null;
            var sprite = gene.BodySprites.TryGetValue(layer, out var own) ? own : gene.HiddenSprite;
            _humanoid.SetBaseLayerId(uid, layer, sprite.Id, false, humanoid);
            _humanoid.SetBaseLayerColor(uid, layer, Color.White, false, humanoid);
        }

        morph.LimbLayers[geneId] = previous;
        Dirty(uid, humanoid);
    }

    private void ApplySpeciesForm(EntityUid uid, string geneId, GeneRoundPayload payload, GeneticMorphComponent morph)
    {
        if (payload.SpeciesForm == null || morph.Species.ContainsKey(geneId))
            return;

        if (!TryComp<HumanoidAppearanceComponent>(uid, out var humanoid))
            return;

        var target = payload.SpeciesForm.Value;
        if (IsSteelSpecies(target))
            return;
        var lockedAlready = TryComp<GenomeComponent>(uid, out var genome)
                            && genome.Genes.TryGetValue(geneId, out var geneState)
                            && geneState.SpeciesLocked;

        if (humanoid.Species == target)
        {
            if (lockedAlready && !morph.Species.ContainsKey(geneId))
            {
                morph.Species[geneId] = new GeneticSpeciesSnapshot
                {
                    Species = humanoid.Species,
                    SkinColor = humanoid.SkinColor,
                    Markings = new MarkingSet(humanoid.MarkingSet),
                    Locked = true,
                };
            }

            return;
        }

        if (!Prototypes.TryIndex(target, out SpeciesPrototype? species))
            return;

        morph.Species[geneId] = new GeneticSpeciesSnapshot
        {
            Species = humanoid.Species,
            SkinColor = humanoid.SkinColor,
            Markings = new MarkingSet(humanoid.MarkingSet),
        };

        _humanoid.SetSpecies(uid, target, false, humanoid);
        _humanoid.SetSkinColor(uid, SkinColor.ValidSkinTone(species.SkinColoration, humanoid.SkinColor), verify: false, humanoid: humanoid);
        var snapshot = morph.Species[geneId];
        ApplySpeciesResistances(uid, species, snapshot);

        var stick = lockedAlready || _random.Prob(PermanentSpeciesChance);
        snapshot.Locked = stick;
        if (stick && TryComp<GenomeComponent>(uid, out var lockedGenome) && lockedGenome.Genes.TryGetValue(geneId, out var lockedState))
        {
            lockedState.SpeciesLocked = true;
            Dirty(uid, lockedGenome);
        }

        if (snapshot.Locked && !lockedAlready)
            _popup.PopupEntity(Loc.GetString("genetics-species-locked"), uid);
    }

    /// <summary>
    /// The new body keeps that species' heat, cold and brute modifiers.
    /// The sprite change alone left every form with the old resistances.
    /// </summary>
    private void ApplySpeciesResistances(EntityUid uid, SpeciesPrototype species, GeneticSpeciesSnapshot snapshot)
    {
        if (!Prototypes.TryIndex<EntityPrototype>(species.Prototype, out var mob)
            || !mob.TryComp(out DamageableComponent? speciesDamage, EntityManager.ComponentFactory)
            || speciesDamage.DamageModifierSetId is not { } setId)
            return;

        if (!TryComp<DamageableComponent>(uid, out var damage) || damage.DamageModifierSetId == setId)
            return;

        snapshot.RevertDamageModifier = true;
        snapshot.DamageModifierSet = damage.DamageModifierSetId is { } previous ? previous.Id : null;
        _damageable.SetDamageModifierSetId(uid, setId, damage);
    }

    /// <summary>
    /// Sometimes the beast's throat wins. Common speech is gone; only the animal's own tongue remains.
    /// </summary>
    private void MaybeFeralSpeech(EntityUid animal, ProtoId<PolymorphPrototype> polymorphId)
    {
        if (!_random.Prob(FeralSpeechChance))
            return;

        if (!Prototypes.TryIndex(polymorphId, out PolymorphPrototype? polymorph)
            || !Prototypes.TryIndex<EntityPrototype>(polymorph.Configuration.Entity, out var animalProto)
            || !animalProto.TryComp(out LanguageKnowledgeComponent? native, EntityManager.ComponentFactory)
            || native.SpokenLanguages.Count == 0)
            return;

        var knowledge = EnsureComp<LanguageKnowledgeComponent>(animal);
        knowledge.SpokenLanguages = new List<ProtoId<LanguagePrototype>>(native.SpokenLanguages);
        knowledge.UnderstoodLanguages = new List<ProtoId<LanguagePrototype>>(native.UnderstoodLanguages);
        _languages.UpdateEntityLanguages(animal);
        _popup.PopupEntity(Loc.GetString("genetics-feral-speech"), animal);
    }

    private void RestoreSpecies(EntityUid uid, string geneId, GeneticMorphComponent morph)
    {
        if (!morph.Species.Remove(geneId, out var snapshot))
            return;

        // The form stuck. The corpse, and any clone taken from it, stays this species.
        if (snapshot.Locked)
            return;

        if (!TryComp<HumanoidAppearanceComponent>(uid, out var humanoid))
            return;

        _humanoid.SetSpecies(uid, snapshot.Species, sync: false, humanoid: humanoid);
        humanoid.MarkingSet = new MarkingSet(snapshot.Markings);
        _humanoid.SetSkinColor(uid, snapshot.SkinColor, verify: false, humanoid: humanoid);
        Dirty(uid, humanoid);

        if (snapshot.RevertDamageModifier)
            _damageable.SetDamageModifierSetId(uid, snapshot.DamageModifierSet);
    }

    private void ApplyLimbReplacement(EntityUid uid, string geneId, GeneRoundPayload payload, GeneticMorphComponent morph)
    {
        if (payload.LimbSpecies == null || morph.LimbLayers.ContainsKey(geneId))
            return;

        if (!TryComp<HumanoidAppearanceComponent>(uid, out var humanoid))
            return;

        var speciesId = payload.LimbSpecies.Value;
        if (humanoid.Species == speciesId)
        {
            var fallback = PickRoundStartSpecies(humanoid.Species, payload.LimbRoot);
            if (fallback == null)
                return;

            speciesId = fallback.Value;
        }

        if (IsSteelSpecies(speciesId))
            return;

        if (!Prototypes.TryIndex(speciesId, out SpeciesPrototype? species))
            return;

        var previous = new Dictionary<HumanoidVisualLayers, CustomBaseLayerInfo?>();

        foreach (var layer in GetGraftLayers(payload.LimbRoot))
        {
            if (!TryGetLayerSprite(species, layer, humanoid.Sex, out var spriteId))
                continue;

            previous[layer] = humanoid.CustomBaseLayers.TryGetValue(layer, out var info) ? info : null;
            _humanoid.SetBaseLayerId(uid, layer, spriteId, false, humanoid);
        }

        if (previous.Count == 0)
            return;

        morph.LimbLayers[geneId] = previous;
        Dirty(uid, humanoid);
    }

    private void RestoreLimb(EntityUid uid, string geneId, GeneticMorphComponent morph)
    {
        if (!morph.LimbLayers.Remove(geneId, out var previous))
            return;

        if (!TryComp<HumanoidAppearanceComponent>(uid, out var humanoid))
            return;

        foreach (var (layer, info) in previous)
        {
            if (info == null)
                humanoid.CustomBaseLayers.Remove(layer);
            else
                humanoid.CustomBaseLayers[layer] = info.Value;
        }

        Dirty(uid, humanoid);
    }

    private void TransferGenome(EntityUid from, EntityUid to, bool reapplyComponents)
    {
        if (!TryComp<GenomeComponent>(from, out var source))
            return;

        var dest = EnsureComp<GenomeComponent>(to);
        dest.Genes = CloneGenes(source.Genes);
        dest.Branches = CloneBranches(source.Branches);
        dest.Instability = source.Instability;
        dest.InstabilityThreshold = source.InstabilityThreshold;
        dest.RadiationAccumulated = source.RadiationAccumulated;
        dest.RadiationThreshold = source.RadiationThreshold;
        dest.Editing = source.Editing;
        dest.EditBranch = source.EditBranch;
        dest.EditIndex = source.EditIndex;

        if (!reapplyComponents)
        {
            Dirty(to, dest);
            return;
        }

        foreach (var state in dest.Genes.Values)
        {
            state.AppliedComponents.Clear();
            state.ProtectionKeys.Clear();
            state.StackedCough = false;
            state.StackedDamage = false;
        }

        foreach (var (id, state) in dest.Genes)
        {
            if (!state.Active)
                continue;

            ApplyGeneComponents(to, id, state);
        }

        RefreshVisuals(to, dest);
        Dirty(to, dest);
    }

    private static Dictionary<string, GeneState> CloneGenes(Dictionary<string, GeneState> source)
    {
        var dest = new Dictionary<string, GeneState>(source.Count);
        foreach (var (id, state) in source)
        {
            dest[id] = new GeneState
            {
                Active = state.Active,
                Identified = state.Identified,
                Completion = state.Completion,
                SequenceLength = state.SequenceLength,
                Forced = state.Forced,
                SpeciesLocked = state.SpeciesLocked,
                InstabilityBonus = state.InstabilityBonus,
                StackedCough = state.StackedCough,
                StackedDamage = state.StackedDamage,
                ProtectionKeys = new List<string>(state.ProtectionKeys),
                AppliedComponents = new List<string>(state.AppliedComponents),
            };
        }

        return dest;
    }

    private static Dictionary<GeneBranch, List<string>> CloneBranches(Dictionary<GeneBranch, List<string>> source)
    {
        var dest = new Dictionary<GeneBranch, List<string>>(source.Count);
        foreach (var (branch, strand) in source)
            dest[branch] = new List<string>(strand);

        return dest;
    }
}
