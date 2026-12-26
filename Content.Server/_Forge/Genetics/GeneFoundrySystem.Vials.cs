using System.Diagnostics.CodeAnalysis;
using Content.Server._Forge.Genetics.Components;
using Content.Server.Body.Components;
using Content.Server.Body.Systems;
using Content.Shared.Chemistry.Components;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.FixedPoint;

namespace Content.Server._Forge.Genetics;

public sealed partial class GeneFoundrySystem
{
    [Dependency] private BloodstreamSystem _bloodstream = default!;
    [Dependency] private ItemSlotsSystem _itemSlots = default!;

    private const string DefaultBlood = "Blood";

    /// <summary>
    /// Some creatures bleed mutagen, which would write a gene into the sample at once. They give slime instead.
    /// </summary>
    private const string MutagenBlood = "UnstableMutagen";
    private const string MutagenBloodSubstitute = "Slime";

    private readonly List<EntityUid> _staleVials = new();

    private void OnSampleStartup(Entity<GeneSampleComponent> ent, ref ComponentStartup args)
    {
        // Drawn is saved with a ship, the sample itself is not: such a vial has to come back empty.
        if (ent.Comp.Drawn && ent.Comp.Fragments.Count == 0)
            _staleVials.Add(ent);
    }

    private void ClearStaleVials()
    {
        if (_staleVials.Count == 0)
            return;

        foreach (var uid in _staleVials)
        {
            if (!TryComp<GeneSampleComponent>(uid, out var sample) || sample.Fragments.Count > 0)
                continue;

            _solutionBusy = true;
            if (_solutions.TryGetSolution(uid, sample.Solution, out var soln, out _))
                _solutions.RemoveAllSolution(soln.Value);

            _solutionBusy = false;
            ReleaseVial((uid, sample));
        }

        _staleVials.Clear();
    }

    /// <summary>
    /// The vial in the sampler, if there is one and nothing has been poured into it.
    /// </summary>
    private bool TryGetEmptyVial(
        Entity<GeneSamplerComponent> sampler,
        EntityUid user,
        out EntityUid vial,
        out Entity<SolutionComponent> soln)
    {
        vial = default;
        soln = default;

        if (_itemSlots.GetItemOrNull(sampler, GeneSamplerComponent.VialSlot) is not { } item)
        {
            _popup.PopupEntity(Loc.GetString("genetics-sampler-no-vial"), sampler, user);
            return false;
        }

        if (!_solutions.TryGetSolution(item, GeneSampleComponent.VialSolutionName, out var found, out var solution)
            || solution.Volume > FixedPoint2.Zero)
        {
            _popup.PopupEntity(Loc.GetString("genetics-sampler-vial-used"), sampler, user);
            return false;
        }

        vial = item;
        soln = found.Value;
        return true;
    }

    /// <summary>
    /// Moves blood from the body into the vial. A drained body still gives a sample.
    /// </summary>
    private void DrawBlood(EntityUid target, Entity<SolutionComponent> vial, FixedPoint2 amount)
    {
        string reagent = DefaultBlood;
        if (TryComp<BloodstreamComponent>(target, out var stream))
        {
            reagent = stream.BloodReagent;
            if (_solutions.ResolveSolution(target, stream.BloodSolutionName, ref stream.BloodSolution))
                _solutions.SplitSolution(stream.BloodSolution.Value, amount);
        }

        if (reagent == MutagenBlood)
            reagent = MutagenBloodSubstitute;

        _solutions.TryAddReagent(vial, reagent, amount, null, _bloodstream.GetEntityBloodData(target));
    }

    /// <summary>
    /// Pours everything that fits from one sample into another and empties the first.
    /// </summary>
    private void MergeBlood(Entity<GeneSampleComponent> from, Entity<GeneSampleComponent> to)
    {
        _solutionBusy = true;
        if (_solutions.TryGetSolution(from.Owner, from.Comp.Solution, out var source, out var poured))
        {
            if (_solutions.TryGetSolution(to.Owner, to.Comp.Solution, out var sink, out var mixed))
            {
                var amount = FixedPoint2.Min(poured.Volume, mixed.AvailableVolume);
                if (amount > FixedPoint2.Zero)
                    _solutions.TryAddSolution(sink.Value, _solutions.SplitSolution(source.Value, amount));
            }

            _solutions.RemoveAllSolution(source.Value);
        }

        _solutionBusy = false;

        if (from.Comp.Drawn)
            ReleaseVial(from);
        else
            ResetSample(from.Comp);
    }

    /// <summary>
    /// Turns a used sample back into the ordinary vial it was.
    /// </summary>
    private void ReleaseVial(Entity<GeneSampleComponent> ent)
    {
        ResetSample(ent.Comp);
        ent.Comp.Drawn = false;
        RemCompDeferred<GeneSampleComponent>(ent);

        var transfer = EnsureComp<SolutionTransferComponent>(ent);
        transfer.MaximumTransferAmount = FixedPoint2.New(30);
        transfer.CanChangeTransferAmount = true;
        Dirty(ent.Owner, transfer);
    }

    private static void ResetSample(GeneSampleComponent sample)
    {
        sample.Donor = string.Empty;
        sample.SourcePrototype = string.Empty;
        sample.EntityCode = new List<string>();
        sample.Purity = 1f;
        sample.StickyEnd = string.Empty;
        sample.PromoterBonus = 0;
        sample.Fragments = new List<GeneFragment>();
    }
}
