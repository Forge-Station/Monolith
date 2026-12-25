using System.Linq;
using Content.Shared._EinsteinEngines.Silicon.Components;
using Content.Shared._Forge.Genetics;
using Content.Shared._Forge.Genetics.Components;
using Content.Shared._Forge.Genetics.Mutations;
using Content.Shared.Cloning;
using Content.Shared.Damage.Components;
using Content.Shared.Damage;
using Content.Shared.Forensics.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Humanoid;
using Content.Shared.Humanoid.Prototypes;
using Content.Shared.Inventory;
using Content.Shared.Mobs.Systems;
using Content.Shared.Popups;
using Content.Shared.Silicons.Borgs.Components;
using Content.Shared.Tag;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Serialization.Manager;
using Robust.Shared.Timing;

namespace Content.Server._Forge.Genetics;

public sealed partial class GeneticsSystem : SharedGeneticsSystem
{
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private ISerializationManager _serialization = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private TagSystem _tag = default!;
    [Dependency] private GeneticsServerSystem _servers = default!;

    private const string SteelDamageContainer = "Silicon";

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<GenomeComponent, CloningEvent>(OnCloned);
        SubscribeLocalEvent<GenomeComponent, MapInitEvent>(OnGenomeInit);
        // MapInit on humanoids is already taken by the synthetic chassis panel. Startup is free.
        SubscribeLocalEvent<HumanoidAppearanceComponent, ComponentStartup>(OnHumanoidStartup);
        InitializeRadiation();
        InitializeInstability();
        InitializeRecipes();
        InitializeMorph();
        InitializeExamine();
    }

    private void OnGenomeInit(Entity<GenomeComponent> ent, ref MapInitEvent args)
    {
        EnsureRecipes();
        EnsureBranches(ent.Comp);
        Dirty(ent);
    }

    private void OnHumanoidStartup(Entity<HumanoidAppearanceComponent> ent, ref ComponentStartup args)
    {
        if (IsSteel(ent))
            return;

        var genome = EnsureComp<GenomeComponent>(ent);
        EnsureRecipes();
        EnsureBranches(genome);
    }

    public void EnsureBranches(GenomeComponent genome)
    {
        foreach (GeneBranch branch in Enum.GetValues<GeneBranch>())
        {
            if (!genome.Branches.TryGetValue(branch, out var existing) || existing.Count == 0)
            {
                genome.Branches[branch] = DnaSequence.Random(_random, DnaSequence.BranchLength);
                continue;
            }

            while (existing.Count < DnaSequence.BranchLength)
                existing.Add(_random.Pick(DnaSequence.Codons));
        }
    }

    private void OnCloned(Entity<GenomeComponent> ent, ref CloningEvent args)
    {
        // Genome is copied via ITransferredByCloning after MapInit; re-apply active gene components on the clone.
        if (!TryComp<GenomeComponent>(args.Target, out var cloneGenome))
            return;

        foreach (var (id, state) in cloneGenome.Genes)
        {
            if (!state.Active)
                continue;

            state.AppliedComponents.Clear();
            state.ProtectionKeys.Clear();
            state.StackedCough = false;
            state.StackedDamage = false;
            ApplyGeneComponents(args.Target, id, state);
            var ev = new GeneActivatedEvent(id);
            RaiseLocalEvent(args.Target, ref ev);
        }

        RecalculateInstability(cloneGenome);
        RefreshVisuals(args.Target, cloneGenome);
        Dirty(args.Target, cloneGenome);
    }

    public GeneState GetOrCreateGene(Entity<GenomeComponent> ent, string geneId)
    {
        if (!ent.Comp.Genes.TryGetValue(geneId, out var state) || state == null)
        {
            state = new GeneState();
            ent.Comp.Genes[geneId] = state;
        }

        return state;
    }

    /// <summary>
    /// IPC, borgs, drones and other steel bodies have no genome to rewrite.
    /// </summary>
    public bool IsSteel(EntityUid uid)
    {
        if (HasComp<SiliconComponent>(uid) || HasComp<BorgChassisComponent>(uid) || _tag.HasTag(uid, "Bot"))
            return true;

        if (TryComp<DamageableComponent>(uid, out var damage) && damage.DamageContainerID == SteelDamageContainer)
            return true;

        return TryComp<HumanoidAppearanceComponent>(uid, out var appearance) && IsSteelSpecies(appearance.Species);
    }

    public bool IsSteelSpecies(ProtoId<SpeciesPrototype> speciesId)
    {
        if (!Prototypes.TryIndex(speciesId, out var species))
            return false;

        if (!Prototypes.TryIndex<EntityPrototype>(species.Prototype, out var mob))
            return false;

        if (mob.TryComp<SiliconComponent>(out _, EntityManager.ComponentFactory))
            return true;

        return mob.TryComp<DamageableComponent>(out var damage, EntityManager.ComponentFactory)
               && damage.DamageContainerID == SteelDamageContainer;
    }

    public bool CanMutate(EntityUid uid)
    {
        return !IsSteel(uid);
    }

    public bool TryActivateGene(EntityUid uid, string geneId, GenomeComponent? genome = null, bool requireComplete = true)
    {
        if (!CanMutate(uid) || !Resolve(uid, ref genome))
            return false;

        if (!Prototypes.TryIndex<GenePrototype>(geneId, out var proto))
            return false;

        var state = GetOrCreateGene((uid, genome), geneId);
        if (requireComplete && !IsAssembled(genome, proto))
            return false;

        if (state.Active)
            return true;

        foreach (var conflict in proto.Conflicts)
        {
            if (genome.Genes.TryGetValue(conflict, out var conflictState) && conflictState.Active)
                TryDeactivateGene(uid, conflict, genome);
        }

        DeactivateMorphConflicts(uid, genome, geneId, proto);

        state.Completion = 100;
        state.Active = true;
        state.Identified = true;
        state.SequenceLength = proto.SequenceLength;
        ApplyGeneComponents(uid, geneId, state);
        RecalculateInstability(genome);
        RefreshVisuals(uid, genome);
        Dirty(uid, genome);

        // Discover BEFORE morph — GeneActivatedEvent polymorphs the body onto a paused map,
        // and Discover/FindConsole then fail to resolve the DNA server from the scanner.
        var alreadyKnown = IsDiscovered(uid, geneId);
        var recorded = Discover(uid, geneId);

        var ev = new GeneActivatedEvent(geneId);
        RaiseLocalEvent(uid, ref ev);
        MaybeGoHostile(GetMorphedBody(uid), proto);

        if (!recorded)
            _popup.PopupEntity(Loc.GetString("genetics-no-server"), uid);
        if (alreadyKnown)
        {
            _popup.PopupEntity(Loc.GetString("genetics-gene-activated", ("gene", Loc.GetString(proto.Name))), uid);
        }
        else
        {
            _popup.PopupEntity(Loc.GetString("genetics-gene-expressed"), uid);
        }

        return true;
    }

    private void DeactivateMorphConflicts(EntityUid uid, GenomeComponent genome, string geneId, GenePrototype proto)
    {
        if (!IsWholeForm(proto))
            return;

        foreach (var (id, state) in genome.Genes.ToList())
        {
            if (id == geneId || !state.Active)
                continue;

            if (!Prototypes.TryIndex<GenePrototype>(id, out var other))
                continue;

            if (IsWholeForm(other))
                TryDeactivateGene(uid, id, genome);
        }
    }

    private static bool IsWholeForm(GenePrototype proto)
    {
        return proto.SpeciesTarget != null || proto.PolymorphPool.Count > 0 || proto.BodySprites.Count > 0;
    }

    public bool TryInjectGene(EntityUid uid, string geneId, GenomeComponent? genome = null)
    {
        if (!Resolve(uid, ref genome))
            return false;

        var state = GetOrCreateGene((uid, genome), geneId);
        if (!Prototypes.TryIndex<GenePrototype>(geneId, out var proto))
            return false;

        if (proto.Complex)
        {
            state.Identified = true;
            return ImplantComplex(uid, geneId, GetRecipe(geneId), 0, genome);
        }

        WriteRecipeToBranch(genome, proto);
        state.Identified = true;
        state.Completion = 100;
        return TryActivateGene(uid, geneId, genome, requireComplete: false);
    }

    public bool TryDeactivateGene(EntityUid uid, string geneId, GenomeComponent? genome = null, bool requireAssembled = false)
    {
        if (!Resolve(uid, ref genome, false))
            return false;

        if (!genome.Genes.TryGetValue(geneId, out var state) || !state.Active)
            return false;

        if (!Prototypes.TryIndex<GenePrototype>(geneId, out var proto))
            return false;

        if (requireAssembled && !state.Forced && !IsAssembled(genome, proto))
            return false;

        RemoveGeneComponents(uid, geneId, state);
        state.Forced = false;
        state.InstabilityBonus = 0;
        state.Active = false;
        RecalculateInstability(genome);
        RefreshVisuals(uid, genome);
        Dirty(uid, genome);

        RestoreAggression(uid, geneId);

        var ev = new GeneDeactivatedEvent(geneId);
        RaiseLocalEvent(uid, ref ev);

        if (IsDiscovered(uid, geneId))
            _popup.PopupEntity(Loc.GetString("genetics-gene-deactivated", ("gene", Loc.GetString(proto.Name))), uid);
        else
            _popup.PopupEntity(Loc.GetString("genetics-gene-reverted"), uid);

        return true;
    }

    public bool TryRemoveGene(EntityUid uid, string geneId, GenomeComponent? genome = null)
    {
        if (!Resolve(uid, ref genome, false))
            return false;

        TryDeactivateGene(uid, geneId, genome);
        if (!genome.Genes.Remove(geneId))
            return false;

        RecalculateInstability(genome);
        RefreshVisuals(uid, genome);
        Dirty(uid, genome);
        return true;
    }

    public bool TryIdentifyGene(EntityUid uid, string geneId, GenomeComponent? genome = null)
    {
        if (!Resolve(uid, ref genome, false) || !Prototypes.TryIndex<GenePrototype>(geneId, out var proto))
            return false;

        EnsureBranches(genome);
        var matches = GetMatchCount(genome, proto);
        if (matches < 2)
            return false;

        var state = GetOrCreateGene((uid, genome), geneId);
        state.Identified = true;
        state.Completion = proto.SequenceLength <= 0 ? 0 : matches * 100 / proto.SequenceLength;
        Dirty(uid, genome);
        return true;
    }

    public void IdentifyClosest(EntityUid uid, GenomeComponent? genome = null)
    {
        if (!Resolve(uid, ref genome, false))
            return;

        EnsureBranches(genome);
        foreach (var proto in Prototypes.EnumeratePrototypes<GenePrototype>())
        {
            if (GetMatchCount(genome, proto) >= 2)
                TryIdentifyGene(uid, proto.ID, genome);
        }
    }

    public void IdentifyAll(EntityUid uid, GenomeComponent? genome = null)
    {
        IdentifyClosest(uid, genome);
    }

    /// <summary>
    /// Subject must be organic, conscious enough to rewrite, and fully stripped — gear blocks the emitter.
    /// </summary>
    public bool CanModifyGenes(EntityUid uid)
    {
        return CanMutate(uid) && !_mobState.IsIncapacitated(uid) && IsBare(uid);
    }

    public bool CanIrradiate(EntityUid uid) => CanModifyGenes(uid);

    /// <summary>
    /// True when nothing is worn or held. Gene work requires a naked subject.
    /// </summary>
    public bool IsBare(EntityUid uid)
    {
        var slots = _inventory.GetSlotEnumerator(uid);
        while (slots.NextItem(out _))
            return false;

        foreach (var _ in _hands.EnumerateHeld(uid))
            return false;

        return true;
    }

    /// <summary>
    /// Shared gate for console gene edits. Returns false and pops why when blocked.
    /// </summary>
    public bool TryEnsureCanModifyGenes(EntityUid uid)
    {
        if (!CanMutate(uid))
        {
            _popup.PopupEntity(Loc.GetString("genetics-steel-no-mutate"), uid);
            return false;
        }

        if (_mobState.IsIncapacitated(uid))
        {
            _popup.PopupEntity(Loc.GetString("genetics-irradiate-critical"), uid);
            return false;
        }

        if (!IsBare(uid))
        {
            _popup.PopupEntity(Loc.GetString("genetics-modify-need-bare"), uid);
            return false;
        }

        return true;
    }

    public void PulseBranchBlock(EntityUid uid, string geneId, int blockIndex, GenomeComponent? genome = null)
    {
        if (!TryEnsureCanModifyGenes(uid))
            return;

        GeneBranch branch;
        if (Enum.TryParse(geneId, out GeneBranch parsed))
            branch = parsed;
        else if (Prototypes.TryIndex<GenePrototype>(geneId, out var proto))
            branch = GetRoundBranch(proto.ID);
        else
            return;

        var damage = new DamageSpecifier();
        damage.DamageDict["Cellular"] = 2;
        _damageable.TryChangeDamage(uid, damage, ignoreResistances: true, origin: uid);
        PulseBranchBlock(uid, branch, blockIndex, genome);
    }

    public void PulseBranchBlock(EntityUid uid, GeneBranch branch, int blockIndex, GenomeComponent? genome = null)
    {
        if (!CanMutate(uid) || !Resolve(uid, ref genome))
            return;

        EnsureBranches(genome);
        var strand = GetBranchSequence(genome, branch);
        if (blockIndex < 0 || blockIndex >= strand.Count)
            return;

        strand[blockIndex] = DnaSequence.NextCodon(strand[blockIndex]);
        ClearAssemblyHints(genome, branch);
        SyncGeneCompletions(uid, genome);
        Dirty(uid, genome);
    }

    public void MutateRandom(EntityUid uid, int completionDelta, bool activateOnComplete, GenomeComponent? genome = null)
    {
        if (!CanMutate(uid) || !Resolve(uid, ref genome))
            return;

        EnsureBranches(genome);
        var flips = Math.Clamp(completionDelta / 12, 1, 4);
        var touched = new HashSet<GeneBranch>();
        for (var flip = 0; flip < flips; flip++)
        {
            var branch = _random.Pick(Enum.GetValues<GeneBranch>());
            var strand = GetBranchSequence(genome, branch);
            var index = _random.Next(strand.Count);
            strand[index] = _random.Prob(0.65f)
                ? DnaSequence.NextCodon(strand[index])
                : _random.Pick(DnaSequence.Codons);
            touched.Add(branch);
        }

        foreach (var branch in touched)
            ClearAssemblyHints(genome, branch);

        SyncGeneCompletions(uid, genome);
        Dirty(uid, genome);

        if (!activateOnComplete)
            return;

        foreach (var branch in touched)
        {
            foreach (var geneId in EnumerateRoundGenes(branch))
            {
                if (!Prototypes.TryIndex<GenePrototype>(geneId, out var proto) || !IsAssembled(genome, proto))
                    continue;

                TryActivateGene(uid, proto.ID, genome);
            }
        }
    }

    private void SyncGeneCompletions(EntityUid uid, GenomeComponent genome)
    {
        foreach (var proto in Prototypes.EnumeratePrototypes<GenePrototype>())
        {
            if (!IsGeneInRound(proto.ID) || !genome.Genes.TryGetValue(proto.ID, out var state))
                continue;

            var matches = GetMatchCount(genome, proto);
            var length = Math.Max(proto.SequenceLength, 1);
            state.Completion = matches * 100 / length;
            state.SequenceLength = proto.SequenceLength;
        }
    }

    /// <summary>
    /// One non-complex gene from this round. Used when mutagen rewrites a blood tube.
    /// A primer in the tube picks the branch. Without one, Morphology is left out so the roll is not mostly animals.
    /// </summary>
    public bool TryPickTubeMutation(out string geneId, GeneBranch? branch = null)
    {
        return TryPickWeighted(proto =>
                !proto.Complex
                && proto.SequenceLength > 0
                && IsGeneInRound(proto.ID)
                && (branch == null
                    ? GetRoundBranch(proto.ID) != GeneBranch.Morphology
                    : GetRoundBranch(proto.ID) == branch),
            out geneId);
    }

    private bool TryPickWeighted(Func<GenePrototype, bool> filter, out string geneId)
    {
        geneId = string.Empty;
        var options = new List<(string Id, float Weight)>();

        foreach (var proto in Prototypes.EnumeratePrototypes<GenePrototype>())
        {
            if (!filter(proto))
                continue;

            options.Add((proto.ID, MathF.Max(proto.Weight, 0.01f)));
        }

        if (options.Count == 0)
            return false;

        var total = 0f;
        foreach (var option in options)
            total += option.Weight;

        var roll = _random.NextFloat() * total;
        foreach (var option in options)
        {
            roll -= option.Weight;
            if (roll > 0f)
                continue;

            geneId = option.Id;
            return true;
        }

        geneId = options[^1].Id;
        return true;
    }

    private EntityUid GetMorphedBody(EntityUid uid)
    {
        var query = EntityQueryEnumerator<Content.Server.Polymorph.Components.PolymorphedEntityComponent>();
        while (query.MoveNext(out var child, out var poly))
        {
            if (poly.Parent == uid)
                return child;
        }

        return uid;
    }

    private void ApplyGeneComponents(EntityUid uid, string geneId, GeneState state)
    {
        if (!Prototypes.TryIndex<GenePrototype>(geneId, out var proto) || proto.Components == null)
            return;

        foreach (var (name, data) in proto.Components)
        {
            var newComp = (Component) Factory.GetComponent(name);
            object? temp = newComp;
            _serialization.CopyTo(data.Component, ref temp);
            var copied = (Component) temp!;

            if (copied is DamageProtectionBuffComponent protection)
            {
                MergeProtection(uid, state, protection);
                continue;
            }

            if (copied is GeneticCoughComponent cough)
            {
                MergeCough(uid, geneId, state, cough);
                continue;
            }

            if (copied is GeneticDamageModifierComponent damage)
            {
                MergeDamage(uid, geneId, state, damage);
                continue;
            }

            if (HasComp(uid, copied.GetType()))
                continue;

            EntityManager.AddComponent(uid, copied);
            state.AppliedComponents.Add(name);
        }
    }

    private void MergeProtection(EntityUid uid, GeneState state, DamageProtectionBuffComponent incoming)
    {
        var buff = EnsureComp<DamageProtectionBuffComponent>(uid);
        state.ProtectionKeys.Clear();
        foreach (var (key, set) in incoming.Modifiers)
        {
            buff.Modifiers[key] = set;
            state.ProtectionKeys.Add(key);
        }

        Dirty(uid, buff);
    }

    private void MergeCough(EntityUid uid, string geneId, GeneState state, GeneticCoughComponent incoming)
    {
        var cough = EnsureComp<GeneticCoughComponent>(uid);
        var min = incoming.MinInterval;
        var max = incoming.MaxInterval;
        if (max < min)
            (min, max) = (max, min);

        cough.Sources[geneId] = new GeneticCoughSource
        {
            Emote = incoming.Emote,
            MinInterval = min,
            MaxInterval = max,
            NextIncident = _timing.CurTime + TimeSpan.FromSeconds(_random.NextFloat(min, max)),
        };
        state.StackedCough = true;
        Dirty(uid, cough);
    }

    private void MergeDamage(EntityUid uid, string geneId, GeneState state, GeneticDamageModifierComponent incoming)
    {
        var damage = EnsureComp<GeneticDamageModifierComponent>(uid);
        damage.Factors[geneId] = incoming.Coefficient;
        state.StackedDamage = true;
        Dirty(uid, damage);
    }

    private void RemoveGeneComponents(EntityUid uid, string geneId, GeneState state)
    {
        if (state.ProtectionKeys.Count > 0 && TryComp<DamageProtectionBuffComponent>(uid, out var buff))
        {
            foreach (var key in state.ProtectionKeys)
                buff.Modifiers.Remove(key);

            state.ProtectionKeys.Clear();
            if (buff.Modifiers.Count == 0)
                RemComp<DamageProtectionBuffComponent>(uid);
            else
                Dirty(uid, buff);
        }

        if (state.StackedCough && TryComp<GeneticCoughComponent>(uid, out var cough))
        {
            cough.Sources.Remove(geneId);
            state.StackedCough = false;
            if (cough.Sources.Count == 0)
                RemComp<GeneticCoughComponent>(uid);
            else
                Dirty(uid, cough);
        }

        if (state.StackedDamage && TryComp<GeneticDamageModifierComponent>(uid, out var damage))
        {
            damage.Factors.Remove(geneId);
            state.StackedDamage = false;
            if (damage.Factors.Count == 0)
                RemComp<GeneticDamageModifierComponent>(uid);
            else
                Dirty(uid, damage);
        }

        foreach (var name in state.AppliedComponents)
        {
            if (Factory.TryGetRegistration(name, out var registration))
                RemComp(uid, registration.Type);
        }

        state.AppliedComponents.Clear();
    }

    public string GetUniqueDna(EntityUid uid)
    {
        return TryComp<DnaComponent>(uid, out var dna) ? dna.DNA : Loc.GetString("genetics-unknown-dna");
    }
}
