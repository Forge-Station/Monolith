using System.Linq;
using Content.Shared._Forge.Genetics;
using Content.Shared._Forge.Genetics.Components;
using Robust.Shared.Random;

namespace Content.Server._Forge.Genetics;

public sealed partial class GeneticsSystem
{
    /// <summary>
    /// A branch primer arms the write head and rewinds that strand to the first slot.
    /// </summary>
    public bool TrySelectEditBranch(EntityUid uid, GeneBranch branch, GenomeComponent? genome = null)
    {
        if (!CanMutate(uid) || !Resolve(uid, ref genome, false))
            return false;

        EnsureBranches(genome);
        genome.Editing = true;
        genome.EditBranch = branch;
        genome.EditIndex = 0;
        ClearAssemblyHints(genome, branch);
        Dirty(uid, genome);
        _popup.PopupEntity(Loc.GetString("genetics-write-branch",
            ("branch", Loc.GetString($"genetics-branch-{branch.ToString().ToLowerInvariant()}"))), uid);
        return true;
    }

    /// <summary>
    /// One nucleotide unit writes its codon into the next slot of the primed branch.
    /// </summary>
    public bool TryWriteCodon(EntityUid uid, string codon, GenomeComponent? genome = null)
    {
        if (!CanMutate(uid) || !Resolve(uid, ref genome, false))
            return false;

        if (Array.IndexOf(DnaSequence.Codons, codon) < 0)
            return false;

        if (!genome.Editing)
        {
            _popup.PopupEntity(Loc.GetString("genetics-write-no-branch"), uid);
            return false;
        }

        EnsureBranches(genome);
        var strand = GetBranchSequence(genome, genome.EditBranch);
        if (genome.EditIndex < 0 || genome.EditIndex >= strand.Count)
        {
            _popup.PopupEntity(Loc.GetString("genetics-write-full"), uid);
            return false;
        }

        strand[genome.EditIndex] = codon;
        genome.EditIndex++;
        ClearAssemblyHints(genome, genome.EditBranch);
        SyncGeneCompletions(uid, genome);
        Dirty(uid, genome);
        _popup.PopupEntity(Loc.GetString("genetics-write-codon",
            ("codon", codon),
            ("index", genome.EditIndex),
            ("length", strand.Count)), uid);
        return true;
    }

    /// <summary>
    /// Polymerase extends a strand that already has a matching prefix. One mismatch per call.
    /// </summary>
    public bool TryExtendPrimer(EntityUid uid, int minPrimer = 2, GenomeComponent? genome = null)
    {
        if (!CanMutate(uid) || !Resolve(uid, ref genome, false))
            return false;

        EnsureRecipes();
        EnsureBranches(genome);
        var genes = _payloads.Keys.ToList();
        _random.Shuffle(genes);

        foreach (var geneId in genes)
        {
            if (!Prototypes.TryIndex<GenePrototype>(geneId, out var proto))
                continue;

            var branch = GetRoundBranch(geneId);
            var strand = GetBranchSequence(genome, branch);
            var recipe = GetRecipe(geneId);
            var offset = GetRecipeOffset(geneId);
            var prefix = 0;
            int? mismatch = null;

            for (var i = 0; i < recipe.Count; i++)
            {
                var index = offset + i;
                if (index < 0 || index >= strand.Count)
                    break;

                if (strand[index] == recipe[i])
                {
                    if (mismatch == null)
                        prefix++;
                    continue;
                }

                mismatch = index;
                break;
            }

            if (prefix < minPrimer || mismatch == null)
                continue;

            strand[mismatch.Value] = recipe[mismatch.Value - offset];
            ClearAssemblyHints(genome, branch);
            SyncGeneCompletions(uid, genome);
            Dirty(uid, genome);

            if (IsAssembled(genome, proto))
                TryActivateGene(uid, proto.ID, genome);

            return true;
        }

        return false;
    }

    /// <summary>
    /// Restriction enzyme nicks one codon that already matches a recipe. With no match, it nicks at random.
    /// </summary>
    public bool TryRestrictCut(EntityUid uid, GenomeComponent? genome = null)
    {
        if (!CanMutate(uid) || !Resolve(uid, ref genome, false))
            return false;

        EnsureRecipes();
        EnsureBranches(genome);
        var genes = _payloads.Keys.ToList();
        _random.Shuffle(genes);

        foreach (var geneId in genes)
        {
            var branch = GetRoundBranch(geneId);
            var strand = GetBranchSequence(genome, branch);
            var recipe = GetRecipe(geneId);
            var offset = GetRecipeOffset(geneId);
            var lastMatch = -1;

            for (var i = 0; i < recipe.Count; i++)
            {
                var index = offset + i;
                if (index < 0 || index >= strand.Count)
                    break;

                if (strand[index] == recipe[i])
                    lastMatch = index;
            }

            if (lastMatch < 0)
                continue;

            strand[lastMatch] = DnaSequence.NextCodon(strand[lastMatch]);
            ClearAssemblyHints(genome, branch);
            SyncGeneCompletions(uid, genome);
            Dirty(uid, genome);
            return true;
        }

        var fallback = _random.Pick(Enum.GetValues<GeneBranch>());
        var fallbackStrand = GetBranchSequence(genome, fallback);
        var cut = _random.Next(fallbackStrand.Count);
        fallbackStrand[cut] = DnaSequence.NextCodon(fallbackStrand[cut]);
        ClearAssemblyHints(genome, fallback);
        SyncGeneCompletions(uid, genome);
        Dirty(uid, genome);
        return true;
    }

    /// <summary>
    /// Ligase expresses one assembled gene that is not active yet.
    /// </summary>
    public bool TryLigate(EntityUid uid, GenomeComponent? genome = null)
    {
        if (!CanMutate(uid) || !Resolve(uid, ref genome, false))
            return false;

        EnsureRecipes();
        EnsureBranches(genome);
        var genes = _payloads.Keys.ToList();
        _random.Shuffle(genes);

        foreach (var geneId in genes)
        {
            if (!Prototypes.TryIndex<GenePrototype>(geneId, out var proto) || !IsAssembled(genome, proto))
                continue;

            if (genome.Genes.TryGetValue(geneId, out var state) && state.Active)
                continue;

            return TryActivateGene(uid, proto.ID, genome);
        }

        return false;
    }

    /// <summary>
    /// Nuclease strips one active gene. Forced and harmful genes go first. The cut also spoils one of its codons.
    /// </summary>
    public bool TryDigestOne(EntityUid uid, GenomeComponent? genome = null)
    {
        if (!CanMutate(uid) || !Resolve(uid, ref genome, false))
            return false;

        string? forced = null;
        string? bad = null;
        string? any = null;

        foreach (var (geneId, state) in genome.Genes)
        {
            if (!state.Active)
                continue;

            any ??= geneId;
            if (state.Forced)
                forced ??= geneId;

            if (Prototypes.TryIndex<GenePrototype>(geneId, out var proto) && proto.Quality == GeneQuality.Bad)
                bad ??= geneId;
        }

        var pick = forced ?? bad ?? any;
        if (pick == null || !TryDeactivateGene(uid, pick, genome))
            return false;

        if (!IsGeneInRound(pick))
            return true;

        var branch = GetRoundBranch(pick);
        var strand = GetBranchSequence(genome, branch);
        var offset = Math.Clamp(GetRecipeOffset(pick), 0, Math.Max(0, strand.Count - 1));
        if (strand.Count == 0)
            return true;

        strand[offset] = DnaSequence.NextCodon(strand[offset]);
        ClearAssemblyHints(genome, branch);
        SyncGeneCompletions(uid, genome);
        Dirty(uid, genome);
        return true;
    }

    /// <summary>
    /// Writes a cassette's own codons into the round window. A PCR typo stays a typo:
    /// the gene expresses only when the written strand still matches the recipe.
    /// </summary>
    public bool TryImplantCassette(
        EntityUid uid,
        string geneId,
        IReadOnlyList<string> sequence,
        int instabilityBonus,
        GenomeComponent? genome = null)
    {
        if (!CanMutate(uid) || !Resolve(uid, ref genome, false))
            return false;

        if (sequence.Count == 0 || !Prototypes.TryIndex<GenePrototype>(geneId, out var proto))
            return false;

        if (!IsGeneInRound(geneId))
            return false;

        if (proto.Complex)
            return ImplantComplex(uid, geneId, sequence, instabilityBonus, genome);

        var branch = GetRoundBranch(geneId);
        var offset = GetRecipeOffset(geneId);
        EnsureBranches(genome);
        var strand = GetBranchSequence(genome, branch);
        for (var i = 0; i < sequence.Count && offset + i < strand.Count; i++)
            strand[offset + i] = sequence[i];

        ClearAssemblyHints(genome, branch);
        SyncGeneCompletions(uid, genome);
        Dirty(uid, genome);

        if (!IsAssembled(genome, proto))
        {
            _popup.PopupEntity(Loc.GetString("genetics-cassette-silent"), uid);
            return true;
        }

        if (!TryActivateGene(uid, geneId, genome))
            return true;

        if (instabilityBonus == 0 || !genome.Genes.TryGetValue(geneId, out var state) || !state.Active)
            return true;

        state.InstabilityBonus = instabilityBonus;
        RecalculateInstability(genome);
        Dirty(uid, genome);
        if (instabilityBonus > 0)
            _popup.PopupEntity(Loc.GetString("genetics-cassette-promoter", ("bonus", instabilityBonus)), uid);
        return true;
    }

    /// <summary>
    /// A crossed mutation is checked against its splice and then expressed. It does not overwrite a branch.
    /// </summary>
    private bool ImplantComplex(
        EntityUid uid,
        string geneId,
        IReadOnlyList<string> sequence,
        int instabilityBonus,
        GenomeComponent genome)
    {
        var recipe = GetRecipe(geneId);
        if (recipe.Count != sequence.Count)
        {
            _popup.PopupEntity(Loc.GetString("genetics-cassette-silent"), uid);
            return true;
        }

        for (var i = 0; i < recipe.Count; i++)
        {
            if (recipe[i] == sequence[i])
                continue;

            _popup.PopupEntity(Loc.GetString("genetics-cassette-silent"), uid);
            return true;
        }

        if (!TryActivateGene(uid, geneId, genome, requireComplete: false))
            return true;

        if (instabilityBonus == 0 || !genome.Genes.TryGetValue(geneId, out var state) || !state.Active)
            return true;

        state.InstabilityBonus = instabilityBonus;
        RecalculateInstability(genome);
        Dirty(uid, genome);
        if (instabilityBonus > 0)
            _popup.PopupEntity(Loc.GetString("genetics-cassette-promoter", ("bonus", instabilityBonus)), uid);
        return true;
    }
}
