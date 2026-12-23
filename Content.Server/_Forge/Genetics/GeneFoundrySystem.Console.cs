using System.Linq;
using Content.Server._Forge.Genetics.Components;
using Content.Shared._Forge.Genetics;
using Robust.Shared.Prototypes;

namespace Content.Server._Forge.Genetics;

/// <summary>
/// What the genetics console does with a tube in its slot: read it, say what to do next, print a known fragment.
/// </summary>
public sealed partial class GeneFoundrySystem
{
    private const float CleanStep = 0.25f;
    private const float ContaminationFloor = 0.55f;
    private const float ContaminationFactor = 0.65f;

    [Dependency] private IPrototypeManager _prototypes = default!;

    /// <summary>
    /// Reveals the letters of a tube and journals every intact gene in it.
    /// </summary>
    /// <returns>The localized verdict of the read.</returns>
    public string ReadSample(EntityUid console, GeneSampleComponent sample)
    {
        if (sample.Fragments.Count == 0)
            return Loc.GetString("genetics-sequence-empty");

        var clean = sample.Purity >= CleanPurity;
        var catalog = false;
        var logged = false;
        var geneRead = false;

        foreach (var fragment in sample.Fragments)
        {
            if (clean)
                fragment.Shown = new List<string>(fragment.Sequence);
            else if (fragment.Shown.Count == 0)
                fragment.Shown = DirtyRead(fragment.Sequence);

            if (IsEntityLine(fragment))
                continue;

            geneRead = true;
            if (!clean || !MatchesRecipe(fragment))
                continue;

            catalog = true;
            logged |= _genetics.Discover(console, fragment.GeneId);
        }

        if (!clean)
            return Loc.GetString("genetics-sequence-dirty");

        if (catalog)
            return Loc.GetString(logged ? "genetics-sequence-clean" : "genetics-no-server");

        return Loc.GetString(geneRead ? "genetics-sequence-unknown" : "genetics-sequence-entity-header");
    }

    /// <summary>
    /// The tube as the console shows it, with the next step spelled out for every gene inside.
    /// </summary>
    public GeneticsConsoleSampleEntry DescribeSample(EntityUid console, GeneSampleComponent sample)
    {
        var entry = new GeneticsConsoleSampleEntry
        {
            Donor = string.IsNullOrEmpty(sample.Donor) ? Loc.GetString("genetics-unknown-dna") : sample.Donor,
            Plasmid = sample.Plasmid,
            Purity = (int) MathF.Round(sample.Purity * 100),
            Clean = sample.Purity >= CleanPurity,
            Stage = SampleStage(sample),
        };

        foreach (var fragment in sample.Fragments)
        {
            if (IsEntityLine(fragment))
            {
                entry.Fragments.Add(new GeneticsConsoleFragmentEntry
                {
                    Entity = true,
                    Name = _genetics.EntityName(sample.SourcePrototype),
                    Copies = fragment.Copies,
                    Codons = new List<string>(fragment.Shown),
                });
                continue;
            }

            var name = entry.Clean
                       && MatchesRecipe(fragment)
                       && _genetics.IsDiscovered(console, fragment.GeneId)
                       && _prototypes.TryIndex<GenePrototype>(fragment.GeneId, out var proto)
                ? Loc.GetString(proto.Name)
                : Loc.GetString("genetics-gene-unknown");

            entry.Fragments.Add(new GeneticsConsoleFragmentEntry
            {
                Name = name,
                Branch = fragment.Branch,
                Copies = fragment.Copies,
                Codons = new List<string>(fragment.Shown),
                Step = sample.Plasmid ? string.Empty : FragmentStep(sample, fragment),
            });
        }

        entry.Step = SampleStep(sample);
        return entry;
    }

    private GeneLabStage SampleStage(GeneSampleComponent sample)
    {
        if (sample.Plasmid)
        {
            if (sample.Fragments.Count > 0)
                return GeneLabStage.Culture;

            return string.IsNullOrEmpty(sample.StickyEnd) ? GeneLabStage.Cut : GeneLabStage.Ligate;
        }

        if (!HasGeneFragment(sample))
            return string.IsNullOrEmpty(sample.SourcePrototype) ? GeneLabStage.None : GeneLabStage.Gene;

        if (sample.Purity < CleanPurity)
            return GeneLabStage.Clean;

        // With several genes in one tube, show the one that got furthest.
        var stage = GeneLabStage.None;
        foreach (var fragment in sample.Fragments)
        {
            if (IsEntityLine(fragment) || !MatchesRecipe(fragment))
                continue;

            var reached = fragment.Copies < CopiesNeeded
                ? GeneLabStage.Amplify
                : !string.IsNullOrEmpty(sample.StickyEnd) && fragment.Sequence.Contains(sample.StickyEnd)
                    ? GeneLabStage.Ligate
                    : GeneLabStage.Cut;
            if (reached > stage)
                stage = reached;
        }

        return stage;
    }

    private string SampleStep(GeneSampleComponent sample)
    {
        if (sample.Plasmid)
        {
            if (sample.Fragments.Count > 0)
            {
                return sample.Purity < ContaminationFloor
                    ? Loc.GetString("genetics-step-culture-dirty")
                    : Loc.GetString("genetics-step-culture", ("risk", (int) MathF.Round(ContaminationRisk(sample.Purity) * 100)));
            }

            return string.IsNullOrEmpty(sample.StickyEnd)
                ? Loc.GetString("genetics-step-carrier-closed")
                : Loc.GetString("genetics-step-carrier-open", ("enzyme", EnzymeName(sample.StickyEnd)));
        }

        if (HasGeneFragment(sample))
            return string.Empty;

        if (string.IsNullOrEmpty(sample.SourcePrototype))
            return Loc.GetString("genetics-step-empty");

        return sample.Purity < CleanPurity
            ? Loc.GetString("genetics-step-blood", ("passes", CleanPasses(sample.Purity)))
            : Loc.GetString("genetics-step-blood-clean");
    }

    private string FragmentStep(GeneSampleComponent sample, GeneFragment fragment)
    {
        var branch = BranchName(fragment.Branch);
        if (sample.Purity < CleanPurity)
            return Loc.GetString("genetics-step-clean", ("branch", branch), ("passes", CleanPasses(sample.Purity)));

        if (!MatchesRecipe(fragment))
            return Loc.GetString("genetics-step-broken");

        if (fragment.Copies < CopiesNeeded)
        {
            var passes = 0;
            for (var copies = Math.Max(1, fragment.Copies); copies < CopiesNeeded; copies *= 2)
                passes++;

            var links = string.Join(", ", fragment.Sequence.Distinct());

            return Loc.GetString("genetics-step-amplify",
                ("branch", branch),
                ("copies", fragment.Copies),
                ("needed", CopiesNeeded),
                ("links", links),
                ("risk", (int) MathF.Round(HotRisk(sample.Purity) * 100)),
                ("passes", passes));
        }

        if (!string.IsNullOrEmpty(sample.StickyEnd) && fragment.Sequence.Contains(sample.StickyEnd))
            return Loc.GetString("genetics-step-ligate", ("enzyme", EnzymeName(sample.StickyEnd))) + TuningStep(fragment);

        var enzymes = new List<string>();
        foreach (var (_, site, _) in Enzymes)
        {
            if (fragment.Sequence.Contains(site))
                enzymes.Add(EnzymeName(site));
        }

        return Loc.GetString("genetics-step-cut", ("enzymes", string.Join(", ", enzymes))) + TuningStep(fragment);
    }

    /// <summary>
    /// A clean tube with one copy of a gene. It still has to be amplified, cut and grown.
    /// </summary>
    public EntityUid SpawnFragment(EntityUid console, string geneId)
    {
        var vial = Spawn("GeneSampleVial", Transform(console).Coordinates);
        var sample = EnsureComp<GeneSampleComponent>(vial);
        sample.Donor = Loc.GetString("genetics-console-print-donor");
        sample.Purity = 1f;
        sample.Fragments.Add(new GeneFragment
        {
            GeneId = geneId,
            Branch = _genetics.GetRoundBranch(geneId),
            Offset = _genetics.GetRecipeOffset(geneId),
            Copies = 1,
            Sequence = new List<string>(_genetics.GetRecipe(geneId)),
        });
        return vial;
    }

    private static bool IsEntityLine(GeneFragment fragment)
    {
        return fragment.GeneId.StartsWith("entity:");
    }

    private static int CleanPasses(float purity)
    {
        return Math.Max(1, (int) MathF.Ceiling((CleanPurity - purity) / CleanStep));
    }

    /// <summary>
    /// Chance that a hot pass breaks the recipe. The cleaner the sample, the safer the shortcut.
    /// </summary>
    private static float HotRisk(float purity)
    {
        return 1f - Math.Clamp(purity, 0f, 1f);
    }

    private static float ContaminationRisk(float purity)
    {
        return (1f - Math.Clamp(purity, 0f, 1f)) * ContaminationFactor;
    }

    private string EnzymeName(string site)
    {
        foreach (var (_, enzymeSite, name) in Enzymes)
        {
            if (enzymeSite == site)
                return Loc.GetString("genetics-step-enzyme", ("name", Loc.GetString(name)), ("codon", site));
        }

        return site;
    }
}
