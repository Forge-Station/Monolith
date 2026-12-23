using Content.Server._Forge.Genetics.Components;
using Content.Shared._Forge.Genetics;
using Content.Shared.FixedPoint;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Server._Forge.Genetics;

/// <summary>
/// Optional polish of a finished gene: leach on the cold block trims the load it puts on a body.
/// </summary>
public sealed partial class GeneFoundrySystem
{
    private const string TuningReagent = "GeneNuclease";
    private const int TuningCap = 3;

    /// <summary>
    /// Percent of the gene's load one pass cuts, and the risk each further pass adds.
    /// </summary>
    private const int TuningCutPercent = 10;
    private const int TuningRiskPercent = 10;

    /// <returns>False if no leach is poured in, so the cold block is only resting.</returns>
    private bool TryTune(EntityUid uid, EntityUid vial, GeneSampleComponent sample)
    {
        var one = FixedPoint2.New(1);
        var sources = new List<(EntityUid Entity, string Solution)>
        {
            (uid, PcrCyclerComponent.SolutionName),
            (vial, GeneSampleComponent.SolutionName),
        };

        if (Quantity(sources, TuningReagent) < one)
            return false;

        var gene = sample.Purity < CleanPurity
            ? null
            : sample.Fragments.Find(fragment => MatchesRecipe(fragment) && fragment.Copies >= CopiesNeeded);
        if (gene == null)
        {
            _popup.PopupEntity(Loc.GetString("genetics-tune-raw", ("needed", CopiesNeeded)), uid);
            return true;
        }

        if (gene.Tuning >= TuningCap || LoadCut(gene.GeneId, gene.Tuning + 1) == LoadCut(gene.GeneId, gene.Tuning))
        {
            _popup.PopupEntity(Loc.GetString("genetics-tune-capped"), uid);
            return true;
        }

        if (!ConsumeAmount(sources, TuningReagent, one))
            return true;

        if (_random.Prob(TuningRisk(gene.Tuning) / 100f))
        {
            Corrupt(gene);
            _popup.PopupEntity(Loc.GetString("genetics-tune-broken"), uid);
            return true;
        }

        gene.Tuning++;
        _popup.PopupEntity(Loc.GetString("genetics-tune-done", ("cut", LoadCut(gene.GeneId, gene.Tuning))), uid);
        return true;
    }

    /// <summary>
    /// Percent chance that the next pass breaks the recipe.
    /// </summary>
    private static int TuningRisk(int tuning)
    {
        return (tuning + 1) * TuningRiskPercent;
    }

    /// <summary>
    /// How much load the passes took off this gene, rounded up.
    /// </summary>
    public int LoadCut(string geneId, int tuning)
    {
        if (!_prototypes.TryIndex<GenePrototype>(geneId, out var proto) || proto.Instability <= 0)
            return 0;

        return (proto.Instability * tuning * TuningCutPercent + 99) / 100;
    }

    private string TuningStep(GeneFragment fragment)
    {
        var cut = LoadCut(fragment.GeneId, fragment.Tuning);
        if (fragment.Tuning < TuningCap && LoadCut(fragment.GeneId, fragment.Tuning + 1) > cut)
        {
            return "\n" + Loc.GetString("genetics-step-tune",
                ("cut", cut),
                ("next", LoadCut(fragment.GeneId, fragment.Tuning + 1)),
                ("risk", TuningRisk(fragment.Tuning)));
        }

        return cut > 0 ? "\n" + Loc.GetString("genetics-step-tuned", ("cut", cut)) : string.Empty;
    }
}
