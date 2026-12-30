using System.Linq;
using Content.Server._Forge.Genetics.Components;
using Content.Server.DoAfter;
using Content.Server.Power.Components;
using Content.Server.Power.EntitySystems;
using Content.Shared._Forge.Genetics;
using Content.Shared._Forge.Genetics.Components;
using Content.Shared.Chemistry.Components;
using Content.Shared.Destructible;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.DoAfter;
using Content.Shared.Examine;
using Content.Shared.FixedPoint;
using Content.Shared.IdentityManagement;
using Content.Shared.Interaction;
using Content.Shared.Item;
using Content.Shared.Mobs.Components;
using Content.Shared.Popups;
using Content.Shared.Verbs;
using Robust.Server.Containers;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Containers;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._Forge.Genetics;

/// <summary>
/// Sample, mutate, amplify, cut, ligate, grow, read, inject. A clean read is what the console journals.
/// </summary>
public sealed partial class GeneFoundrySystem : EntitySystem
{
    private static readonly (string Reagent, string Site, string Name)[] Enzymes =
    [
        ("RestrictEnzymeI", "AA", "reagent-name-restrict-enzyme-1"),
        ("RestrictEnzymeII", "CG", "reagent-name-restrict-enzyme-2"),
        ("RestrictEnzymeIII", "TT", "reagent-name-restrict-enzyme-3"),
        ("RestrictEnzymeIV", "GA", "reagent-name-restrict-enzyme-4"),
    ];

    private static readonly Dictionary<string, GeneBranch> Primers = new()
    {
        ["GenePrimerPhysical"] = GeneBranch.Physical,
        ["GenePrimerVision"] = GeneBranch.Vision,
        ["GenePrimerMetabolism"] = GeneBranch.Metabolism,
        ["GenePrimerNeural"] = GeneBranch.Neural,
        ["GenePrimerAdaptation"] = GeneBranch.Adaptation,
        ["GenePrimerMorphology"] = GeneBranch.Morphology,
    };

    private static readonly float[] CycleTemperatures = [300f, 333f, 370f];

    private const float CleanPurity = 0.8f;
    private const int CopiesNeeded = 4;
    private const int CopyCap = 16;
    private const int HotFactor = 4;
    private const float HotPurityLoss = 0.15f;
    private const string LinkPrefix = "Nucleotide";

    [Dependency] private ContainerSystem _containers = default!;
    [Dependency] private DoAfterSystem _doAfter = default!;
    [Dependency] private GeneticsSystem _genetics = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private PowerReceiverSystem _power = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedSolutionContainerSystem _solutions = default!;

    private bool _solutionBusy;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<GeneSamplerComponent, AfterInteractEvent>(OnSamplerInteract);
        SubscribeLocalEvent<GeneSamplerComponent, GeneSampleDoAfterEvent>(OnSamplerDoAfter);

        SubscribeLocalEvent<GeneSampleComponent, ComponentStartup>(OnSampleStartup);
        SubscribeLocalEvent<GeneSampleComponent, ExaminedEvent>(OnSampleExamined);
        SubscribeLocalEvent<GeneSampleComponent, AfterInteractEvent>(OnSampleInteract);
        SubscribeLocalEvent<GeneSampleComponent, SolutionChangedEvent>(OnSampleSolution);

        SubscribeLocalEvent<PcrCyclerComponent, ComponentInit>(OnPcrInit);
        SubscribeLocalEvent<PcrCyclerComponent, MapInitEvent>(OnPcrMapInit);
        SubscribeLocalEvent<PcrCyclerComponent, InteractUsingEvent>(OnPcrInteract);
        SubscribeLocalEvent<PcrCyclerComponent, GetVerbsEvent<AlternativeVerb>>(OnPcrVerbs);
        SubscribeLocalEvent<PcrCyclerComponent, ExaminedEvent>(OnPcrExamined);
        SubscribeLocalEvent<PcrCyclerComponent, DestructionEventArgs>(OnPcrDestroyed);

        SubscribeLocalEvent<CulturePlateComponent, ExaminedEvent>(OnPlateExamined);

        SubscribeLocalEvent<GeneCassetteComponent, AfterInteractEvent>(OnCassetteInteract);
        SubscribeLocalEvent<GeneCassetteComponent, GeneCassetteDoAfterEvent>(OnCassetteDoAfter);
        SubscribeLocalEvent<GeneCassetteComponent, ExaminedEvent>(OnCassetteExamined);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        ClearStaleVials();

        var now = _timing.CurTime;
        var cyclers = EntityQueryEnumerator<PcrCyclerComponent>();
        while (cyclers.MoveNext(out var uid, out var cycler))
        {
            if (cycler.NextCycle > now)
                continue;

            cycler.NextCycle = now + TimeSpan.FromSeconds(8);
            RunCycle(uid, cycler);
        }

        var plates = EntityQueryEnumerator<CulturePlateComponent>();
        while (plates.MoveNext(out var uid, out var plate))
        {
            if (!plate.IsCulturing || plate.FinishAt > now)
                continue;

            FinishCulture(uid, plate);
        }
    }

    private void OnSamplerInteract(Entity<GeneSamplerComponent> ent, ref AfterInteractEvent args)
    {
        if (args.Handled || !args.CanReach || args.Target is not { } target)
            return;

        // Clicking a vial picks it up into the sampler, same as putting it in by hand.
        if (_itemSlots.TryInsert(ent, GeneSamplerComponent.VialSlot, target, args.User))
        {
            args.Handled = true;
            return;
        }

        if (HasComp<ItemComponent>(target) && !HasComp<MobStateComponent>(target))
            return;

        if (_genetics.IsSteel(target))
        {
            _popup.PopupEntity(Loc.GetString("genetics-steel-no-mutate"), target, args.User);
            return;
        }

        if (MetaData(target).EntityPrototype == null)
        {
            _popup.PopupEntity(Loc.GetString("genetics-sample-no-entity"), target, args.User);
            return;
        }

        if (!TryGetEmptyVial(ent, args.User, out _, out _))
            return;

        var doAfter = new DoAfterArgs(EntityManager, args.User, ent.Comp.Delay, new GeneSampleDoAfterEvent(), ent, target, ent)
        {
            BreakOnMove = true,
            BreakOnDamage = true,
            NeedHand = true,
            BlockDuplicate = true,
        };

        if (_doAfter.TryStartDoAfter(doAfter))
            args.Handled = true;
    }

    private void OnSamplerDoAfter(Entity<GeneSamplerComponent> ent, ref GeneSampleDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled || args.Target is not { } target)
            return;

        if (!TryGetEmptyVial(ent, args.User, out var vial, out var soln))
            return;

        TryComp<GenomeComponent>(target, out var genome);
        var prototype = MetaData(target).EntityPrototype;
        if (prototype == null)
        {
            _popup.PopupEntity(Loc.GetString("genetics-sample-no-entity"), target, args.User);
            return;
        }

        var prototypeId = prototype.ID;
        var code = _genetics.GetEntityCode(prototypeId);
        var fragments = new List<GeneFragment>
        {
            new()
            {
                GeneId = "entity:" + prototypeId,
                Branch = GeneBranch.Physical,
                Copies = 1,
                Sequence = new List<string>(code),
            },
        };

        if (genome != null)
        {
            foreach (var (geneId, state) in genome.Genes)
            {
                if (!state.Active || !_genetics.IsGeneInRound(geneId))
                    continue;

                var recipe = _genetics.GetRecipe(geneId);
                fragments.Add(new GeneFragment
                {
                    GeneId = geneId,
                    Branch = _genetics.GetRoundBranch(geneId),
                    Offset = _genetics.GetRecipeOffset(geneId),
                    Copies = 1,
                    Sequence = new List<string>(recipe),
                });
            }
        }

        var sample = EnsureComp<GeneSampleComponent>(vial);
        ResetSample(sample);
        sample.Solution = GeneSampleComponent.VialSolutionName;
        sample.Drawn = true;
        sample.Donor = Identity.Name(target, EntityManager, args.User);
        sample.SourcePrototype = prototypeId;
        sample.EntityCode = new List<string>(code);
        sample.Purity = _random.NextFloat(0.42f, 0.58f);
        sample.Fragments = fragments;
        // Pouring from hand would mix two samples on touch instead of crossing them.
        RemComp<SolutionTransferComponent>(vial);
        DrawBlood(target, soln, ent.Comp.Amount);
        _audio.PlayPvs("/Audio/Items/hypospray.ogg", target);
        _popup.PopupEntity(Loc.GetString("genetics-sample-taken", ("target", sample.Donor)), vial, args.User);
        args.Handled = true;
    }

    private void OnSampleExamined(Entity<GeneSampleComponent> ent, ref ExaminedEvent args)
    {
        if (!args.IsInDetailsRange)
            return;

        if (!ent.Comp.Plasmid && ent.Comp.Fragments.Count == 0)
        {
            args.PushMarkup(Loc.GetString("genetics-sequence-empty"));
            return;
        }

        var kind = ent.Comp.Plasmid
            ? Loc.GetString("genetics-sample-plasmid")
            : Loc.GetString("genetics-sample-fragment");
        var copies = 0;
        foreach (var fragment in ent.Comp.Fragments)
            copies = Math.Max(copies, fragment.Copies);

        args.PushMarkup(Loc.GetString("genetics-sample-examine",
            ("kind", kind),
            ("donor", string.IsNullOrEmpty(ent.Comp.Donor) ? Loc.GetString("genetics-unknown-dna") : ent.Comp.Donor),
            ("purity", (int)(ent.Comp.Purity * 100)),
            ("copies", copies),
            ("count", ent.Comp.Fragments.Count)));

        if (!string.IsNullOrEmpty(ent.Comp.SourcePrototype))
            args.PushMarkup(Loc.GetString("genetics-sample-source", ("entity", _genetics.EntityName(ent.Comp.SourcePrototype))));

        if (string.IsNullOrEmpty(ent.Comp.StickyEnd))
            args.PushMarkup(Loc.GetString("genetics-sample-no-sticky"));
        else
            args.PushMarkup(Loc.GetString("genetics-sample-sticky", ("codon", ent.Comp.StickyEnd)));

        if (ent.Comp.Plasmid && ent.Comp.Fragments.Count > 0)
            args.PushMarkup(Loc.GetString("genetics-sample-promoter", ("promoter", PromoterName(ent.Comp.PromoterBonus))));

        var anyRead = false;
        foreach (var fragment in ent.Comp.Fragments)
        {
            if (fragment.Shown.Count == 0)
                continue;

            anyRead = true;
            args.PushMarkup(Loc.GetString("genetics-sequence-line",
                ("branch", BranchName(fragment.Branch)),
                ("sequence", DnaSequence.Format(fragment.Shown)),
                ("copies", fragment.Copies)));
        }

        if (!anyRead)
            args.PushMarkup(Loc.GetString("genetics-sample-unread"));

        if (!ent.Comp.Plasmid && !string.IsNullOrEmpty(ent.Comp.SourcePrototype) && HasGeneFragment(ent.Comp))
            args.PushMarkup(Loc.GetString("genetics-sample-mutated"));
    }

    private void OnSampleSolution(Entity<GeneSampleComponent> ent, ref SolutionChangedEvent args)
    {
        if (_solutionBusy || args.Solution.Comp.Id != ent.Comp.Solution)
            return;

        if (!_solutions.TryGetSolution(ent.Owner, ent.Comp.Solution, out var soln, out var solution))
            return;

        if (ent.Comp.Drawn && solution.Volume <= FixedPoint2.Zero)
        {
            ReleaseVial(ent);
            return;
        }

        _solutionBusy = true;
        var sites = new List<string>();
        foreach (var (reagent, site, _) in Enzymes)
        {
            var qty = solution.GetTotalPrototypeQuantity(reagent);
            if (qty <= FixedPoint2.Zero)
                continue;

            _solutions.RemoveReagent(soln.Value, reagent, qty);
            sites.Add(site);
        }

        foreach (var site in sites)
            ApplyCut(ent, site);

        TryMutateSample(ent, soln.Value, solution);
        _solutionBusy = false;
    }

    /// <summary>
    /// Mutagen poured into a blood tube spends itself and rolls one gene from this round into the sample.
    /// The entity line stays, so the same tube can still be crossed once it is clean again.
    /// </summary>
    private void TryMutateSample(Entity<GeneSampleComponent> ent, Entity<SolutionComponent> soln, Solution solution)
    {
        var qty = solution.GetTotalPrototypeQuantity("UnstableMutagen");
        if (qty <= FixedPoint2.Zero)
            return;

        // A primer poured in before the mutagen aims the roll at its branch.
        GeneBranch? aimed = null;
        var sources = new List<(EntityUid Entity, string Solution)> { (ent.Owner, ent.Comp.Solution) };
        if (TryFindPrimer(sources, out var primerBranch, out var ambiguous))
            aimed = primerBranch;

        if (ambiguous)
        {
            _popup.PopupEntity(Loc.GetString("genetics-tube-mutate-primers"), ent);
            return;
        }

        _solutions.RemoveReagent(soln, "UnstableMutagen", qty);

        if (ent.Comp.Plasmid || string.IsNullOrEmpty(ent.Comp.SourcePrototype))
        {
            _popup.PopupEntity(Loc.GetString("genetics-tube-mutate-refuse"), ent);
            return;
        }

        if (!_genetics.TryPickTubeMutation(out var geneId, aimed))
        {
            _popup.PopupEntity(Loc.GetString("genetics-tube-mutate-empty"), ent);
            return;
        }

        var recipe = _genetics.GetRecipe(geneId);
        if (recipe.Count == 0)
        {
            _popup.PopupEntity(Loc.GetString("genetics-tube-mutate-empty"), ent);
            return;
        }

        if (aimed != null)
            ConsumePrimer(soln, solution, aimed.Value);

        ent.Comp.Fragments.RemoveAll(fragment => !fragment.GeneId.StartsWith("entity:"));
        ent.Comp.Fragments.Add(new GeneFragment
        {
            GeneId = geneId,
            Branch = _genetics.GetRoundBranch(geneId),
            Offset = _genetics.GetRecipeOffset(geneId),
            Copies = 1,
            Sequence = new List<string>(recipe),
        });
        ent.Comp.Purity = Math.Max(0.15f, ent.Comp.Purity - 0.22f);
        ent.Comp.StickyEnd = string.Empty;
        _popup.PopupEntity(aimed == null
            ? Loc.GetString("genetics-tube-mutated")
            : Loc.GetString("genetics-tube-mutated-branch", ("branch", BranchName(aimed.Value))), ent);
    }

    private void ConsumePrimer(Entity<SolutionComponent> soln, Solution solution, GeneBranch branch)
    {
        foreach (var (reagent, primerBranch) in Primers)
        {
            if (primerBranch != branch)
                continue;

            var have = solution.GetTotalPrototypeQuantity(reagent);
            _solutions.RemoveReagent(soln, reagent, FixedPoint2.Min(have, FixedPoint2.New(1)));
            return;
        }
    }

    private static bool HasGeneFragment(GeneSampleComponent sample)
    {
        foreach (var fragment in sample.Fragments)
        {
            if (!fragment.GeneId.StartsWith("entity:"))
                return true;
        }

        return false;
    }

    private void ApplyCut(Entity<GeneSampleComponent> ent, string site)
    {
        if (ent.Comp.Plasmid && ent.Comp.Fragments.Count == 0)
        {
            ent.Comp.StickyEnd = site;
            _popup.PopupEntity(Loc.GetString("genetics-cut-open", ("codon", site)), ent);
            return;
        }

        var hit = false;
        foreach (var fragment in ent.Comp.Fragments)
        {
            if (fragment.Sequence.Contains(site))
            {
                hit = true;
                break;
            }
        }

        if (!hit)
        {
            ent.Comp.Purity = Math.Max(0f, ent.Comp.Purity - 0.25f);
            _popup.PopupEntity(Loc.GetString("genetics-cut-miss"), ent);
            return;
        }

        ent.Comp.StickyEnd = site;
        _popup.PopupEntity(Loc.GetString("genetics-cut-hit", ("codon", site)), ent);
    }

    private void OnSampleInteract(Entity<GeneSampleComponent> ent, ref AfterInteractEvent args)
    {
        if (args.Handled || !args.CanReach || args.Target is not { } target)
            return;

        if (TryComp<CulturePlateComponent>(target, out var plate))
        {
            StartCulture((ent, ent.Comp), (target, plate), args.User);
            args.Handled = true;
            return;
        }

        if (!TryComp<GeneSampleComponent>(target, out var other))
            return;

        if (!ent.Comp.Plasmid && !other.Plasmid
            && !string.IsNullOrEmpty(ent.Comp.SourcePrototype)
            && !string.IsNullOrEmpty(other.SourcePrototype))
        {
            TryCross((ent, ent.Comp), (target, other), args.User);
            args.Handled = true;
            return;
        }

        TryLigate((ent, ent.Comp), (target, other), args.User);
        args.Handled = true;
    }

    private void TryCross(Entity<GeneSampleComponent> used, Entity<GeneSampleComponent> target, EntityUid user)
    {
        if (used.Comp.SourcePrototype == target.Comp.SourcePrototype)
        {
            _popup.PopupEntity(Loc.GetString("genetics-cross-same"), used, user);
            return;
        }

        if (used.Comp.Purity < CleanPurity || target.Comp.Purity < CleanPurity)
        {
            _popup.PopupEntity(Loc.GetString("genetics-cross-dirty"), used, user);
            return;
        }

        if (!EntityLineIntact(used.Comp) || !EntityLineIntact(target.Comp))
        {
            _popup.PopupEntity(Loc.GetString("genetics-cross-damaged"), used, user);
            return;
        }

        if (!_genetics.TryMatchCross(used.Comp.SourcePrototype, target.Comp.SourcePrototype, out var geneId))
        {
            var usedFits = _genetics.IsCrossParent(used.Comp.SourcePrototype);
            var targetFits = _genetics.IsCrossParent(target.Comp.SourcePrototype);
            var hint = (usedFits, targetFits) switch
            {
                (true, true) => "genetics-cross-none-both",
                (false, false) => "genetics-cross-none",
                _ => "genetics-cross-none-one",
            };
            _popup.PopupEntity(Loc.GetString(hint,
                ("entity", _genetics.EntityName(usedFits ? used.Comp.SourcePrototype : target.Comp.SourcePrototype))), used, user);
            return;
        }

        var recipe = _genetics.GetRecipe(geneId);
        if (recipe.Count == 0)
            return;

        var donor = Loc.GetString("genetics-cross-pair",
            ("a", _genetics.EntityName(used.Comp.SourcePrototype)),
            ("b", _genetics.EntityName(target.Comp.SourcePrototype)));

        // Both bloods end up in the tube that was touched, the one in hand is left empty.
        MergeBlood(used, target);

        var hybrid = target.Comp;
        ResetSample(hybrid);
        hybrid.Donor = donor;
        hybrid.StickyEnd = recipe[^1];
        hybrid.Fragments.Add(new GeneFragment
        {
            GeneId = geneId,
            Branch = _genetics.GetRoundBranch(geneId),
            Copies = CopiesNeeded,
            Sequence = new List<string>(recipe),
        });
        _popup.PopupEntity(Loc.GetString("genetics-cross-done", ("codon", hybrid.StickyEnd)), target, user);
    }

    private static bool EntityLineIntact(GeneSampleComponent sample)
    {
        foreach (var fragment in sample.Fragments)
        {
            if (!fragment.GeneId.StartsWith("entity:"))
                continue;

            if (fragment.Sequence.Count != sample.EntityCode.Count)
                return false;

            for (var i = 0; i < fragment.Sequence.Count; i++)
            {
                if (fragment.Sequence[i] != sample.EntityCode[i])
                    return false;
            }

            return true;
        }

        return false;
    }

    private void TryLigate(Entity<GeneSampleComponent> used, Entity<GeneSampleComponent> target, EntityUid user)
    {
        Entity<GeneSampleComponent> plasmid;
        Entity<GeneSampleComponent> insert;
        if (used.Comp.Plasmid && !target.Comp.Plasmid)
        {
            plasmid = used;
            insert = target;
        }
        else if (!used.Comp.Plasmid && target.Comp.Plasmid)
        {
            plasmid = target;
            insert = used;
        }
        else
        {
            _popup.PopupEntity(Loc.GetString("genetics-ligate-need-pair"), used, user);
            return;
        }

        if (plasmid.Comp.Fragments.Count > 0)
        {
            _popup.PopupEntity(Loc.GetString("genetics-ligate-loaded"), plasmid, user);
            return;
        }

        if (string.IsNullOrEmpty(plasmid.Comp.StickyEnd) || string.IsNullOrEmpty(insert.Comp.StickyEnd))
        {
            _popup.PopupEntity(Loc.GetString("genetics-ligate-sticky"), used, user);
            return;
        }

        if (plasmid.Comp.StickyEnd != insert.Comp.StickyEnd)
        {
            _popup.PopupEntity(Loc.GetString("genetics-ligate-mismatch"), used, user);
            return;
        }

        GeneFragment? chosen = null;
        GeneFragment? dilute = null;
        foreach (var fragment in insert.Comp.Fragments)
        {
            if (fragment.GeneId.StartsWith("entity:"))
                continue;

            if (!fragment.Sequence.Contains(insert.Comp.StickyEnd))
                continue;

            if (fragment.Copies >= CopiesNeeded)
            {
                chosen = fragment;
                break;
            }

            dilute ??= fragment;
        }

        if (chosen == null)
        {
            _popup.PopupEntity(dilute != null
                ? Loc.GetString("genetics-ligate-dilute", ("needed", CopiesNeeded), ("copies", dilute.Copies))
                : Loc.GetString("genetics-ligate-none"), used, user);
            return;
        }

        if (!TryConsumeReagent(plasmid, plasmid.Comp.Solution, "GeneLigase", FixedPoint2.New(1))
            && !TryConsumeReagent(insert, insert.Comp.Solution, "GeneLigase", FixedPoint2.New(1)))
        {
            _popup.PopupEntity(Loc.GetString("genetics-ligate-enzyme"), used, user);
            return;
        }

        var bonus = _random.Next(3) switch
        {
            0 => 0,
            1 => 12,
            _ => 28,
        };

        plasmid.Comp.Fragments.Add(CloneFragment(chosen));
        plasmid.Comp.Purity = Math.Min(plasmid.Comp.Purity, insert.Comp.Purity);
        plasmid.Comp.Donor = insert.Comp.Donor;
        plasmid.Comp.PromoterBonus = bonus;
        plasmid.Comp.StickyEnd = string.Empty;
        insert.Comp.Fragments.Remove(chosen);
        insert.Comp.StickyEnd = string.Empty;

        _popup.PopupEntity(Loc.GetString("genetics-ligate-done", ("promoter", PromoterName(bonus))), plasmid, user);
    }

    private void StartCulture(Entity<GeneSampleComponent> sample, Entity<CulturePlateComponent> plate, EntityUid user)
    {
        if (!sample.Comp.Plasmid)
        {
            _popup.PopupEntity(Loc.GetString("genetics-culture-need-plasmid"), plate, user);
            return;
        }

        if (sample.Comp.Fragments.Count == 0)
        {
            _popup.PopupEntity(Loc.GetString("genetics-culture-empty"), plate, user);
            return;
        }

        if (plate.Comp.IsCulturing)
        {
            _popup.PopupEntity(Loc.GetString("genetics-culture-busy"), plate, user);
            return;
        }

        plate.Comp.IsCulturing = true;
        plate.Comp.FinishAt = _timing.CurTime + TimeSpan.FromSeconds(plate.Comp.Duration);
        plate.Comp.Purity = sample.Comp.Purity;
        plate.Comp.Donor = sample.Comp.Donor;
        plate.Comp.PromoterBonus = sample.Comp.PromoterBonus;
        plate.Comp.Fragments.Clear();
        foreach (var fragment in sample.Comp.Fragments)
            plate.Comp.Fragments.Add(CloneFragment(fragment));

        QueueDel(sample.Owner);
        _popup.PopupEntity(Loc.GetString("genetics-culture-start"), plate, user);
    }

    private void FinishCulture(EntityUid uid, CulturePlateComponent plate)
    {
        plate.IsCulturing = false;
        var contaminated = plate.Purity < ContaminationFloor || _random.Prob(ContaminationRisk(plate.Purity));
        var fragment = plate.Fragments.Count > 0 ? plate.Fragments[0] : null;
        plate.Fragments.Clear();

        if (contaminated || fragment == null || fragment.Sequence.Count == 0)
        {
            _popup.PopupEntity(Loc.GetString("genetics-culture-fail"), uid);
            return;
        }

        var coords = Transform(uid).Coordinates;
        for (var i = 0; i < 3; i++)
        {
            var dose = Spawn("GeneCassetteInjector", coords);
            var cassette = EnsureComp<GeneCassetteComponent>(dose);
            cassette.GeneId = fragment.GeneId;
            cassette.Sequence = new List<string>(fragment.Sequence);
            cassette.InstabilityBonus = plate.PromoterBonus;
            cassette.LoadCut = LoadCut(fragment.GeneId, fragment.Tuning);
        }

        _popup.PopupEntity(Loc.GetString("genetics-culture-done"), uid);
    }

    private void OnPlateExamined(Entity<CulturePlateComponent> ent, ref ExaminedEvent args)
    {
        if (!args.IsInDetailsRange)
            return;

        if (!ent.Comp.IsCulturing)
        {
            args.PushMarkup(Loc.GetString("genetics-culture-idle"));
            return;
        }

        var left = Math.Max(0, (int)(ent.Comp.FinishAt - _timing.CurTime).TotalSeconds);
        args.PushMarkup(Loc.GetString("genetics-culture-examine", ("time", left)));
    }

    private List<string> DirtyRead(List<string> sequence)
    {
        var shown = new List<string>(sequence);
        if (shown.Count == 0)
            return shown;

        var errors = _random.Prob(0.5f) ? 2 : 1;
        for (var n = 0; n < errors; n++)
        {
            var index = _random.Next(shown.Count);
            shown[index] = DnaSequence.NextCodon(shown[index]);
        }

        return shown;
    }

    private bool MatchesRecipe(GeneFragment fragment)
    {
        if (fragment.GeneId.StartsWith("entity:") || !_genetics.IsGeneInRound(fragment.GeneId))
            return false;

        var recipe = _genetics.GetRecipe(fragment.GeneId);
        if (recipe.Count != fragment.Sequence.Count)
            return false;

        for (var i = 0; i < recipe.Count; i++)
        {
            if (recipe[i] != fragment.Sequence[i])
                return false;
        }

        return true;
    }

    private void OnPcrInit(Entity<PcrCyclerComponent> ent, ref ComponentInit args)
    {
        ent.Comp.Slot = _containers.EnsureContainer<ContainerSlot>(ent, PcrCyclerComponent.SlotId);
        UpdatePcrAppearance(ent);
    }

    private void OnPcrMapInit(Entity<PcrCyclerComponent> ent, ref MapInitEvent args)
    {
        if (ent.Comp.NextCycle == TimeSpan.Zero)
            ent.Comp.NextCycle = _timing.CurTime + TimeSpan.FromSeconds(8);
    }

    private void OnPcrInteract(Entity<PcrCyclerComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled || !TryComp<GeneSampleComponent>(args.Used, out var tube))
            return;

        if (ent.Comp.Slot is not { } slot)
            return;

        // A vial with nothing left of its sample is just glass with a reagent, let it pour.
        if (tube.Drawn && tube.Fragments.Count == 0)
            return;

        if (slot.ContainedEntity != null)
        {
            _popup.PopupEntity(Loc.GetString("genetics-pcr-full"), ent, args.User);
            return;
        }

        if (!_containers.Insert(args.Used, slot))
            return;

        UpdatePcrAppearance(ent);
        _popup.PopupEntity(Loc.GetString("genetics-pcr-inserted"), ent, args.User);
        args.Handled = true;
    }

    private void OnPcrVerbs(Entity<PcrCyclerComponent> ent, ref GetVerbsEvent<AlternativeVerb> args)
    {
        if (!args.CanAccess || !args.CanInteract)
            return;

        var setting = ent.Comp.TemperatureSetting;
        var user = args.User;
        args.Verbs.Add(new AlternativeVerb
        {
            Text = Loc.GetString("genetics-pcr-verb-temp", ("setting", Loc.GetString($"genetics-pcr-setting-{setting}"))),
            Act = () =>
            {
                ent.Comp.TemperatureSetting = (ent.Comp.TemperatureSetting + 1) % CycleTemperatures.Length;
                ApplyTemperature(ent, ent.Comp);
                _popup.PopupEntity(Loc.GetString($"genetics-pcr-setting-{ent.Comp.TemperatureSetting}"), ent, user);
            },
        });

        if (ent.Comp.Slot?.ContainedEntity != null)
        {
            args.Verbs.Add(new AlternativeVerb
            {
                Text = Loc.GetString("genetics-pcr-eject"),
                Category = VerbCategory.Eject,
                Priority = 1,
                Act = () => Eject(ent),
            });
        }
    }

    private void OnPcrExamined(Entity<PcrCyclerComponent> ent, ref ExaminedEvent args)
    {
        if (!args.IsInDetailsRange)
            return;

        var loaded = ent.Comp.Slot?.ContainedEntity != null
            ? Loc.GetString("genetics-pcr-loaded")
            : Loc.GetString("genetics-pcr-empty-slot");
        args.PushMarkup(Loc.GetString("genetics-pcr-examine",
            ("setting", Loc.GetString($"genetics-pcr-setting-{ent.Comp.TemperatureSetting}")),
            ("loaded", loaded)));
    }

    private void OnPcrDestroyed(Entity<PcrCyclerComponent> ent, ref DestructionEventArgs args)
    {
        Eject(ent);
    }

    private void Eject(Entity<PcrCyclerComponent> ent)
    {
        if (ent.Comp.Slot is not { } slot || slot.ContainedEntity is not { } vial)
            return;

        _containers.Remove(vial, slot);
        UpdatePcrAppearance(ent);
    }

    private void UpdatePcrAppearance(Entity<PcrCyclerComponent> ent)
    {
        _appearance.SetData(ent, PcrCyclerVisuals.Loaded, ent.Comp.Slot?.ContainedEntity != null);
    }

    /// <summary>
    /// One pass of the block. Warm proofreads a dirty gene, then doubles it. Hot quadruples it but may break the recipe.
    /// Copies are built from links, so only links written in the recipe will do.
    /// </summary>
    public void RunCycle(EntityUid uid, PcrCyclerComponent cycler)
    {
        if (!_power.IsPowered(uid))
            return;

        ApplyTemperature(uid, cycler);

        if (cycler.Slot?.ContainedEntity is not { } vial || !TryComp<GeneSampleComponent>(vial, out var sample))
            return;

        if (sample.Fragments.Count == 0)
        {
            _popup.PopupEntity(Loc.GetString("genetics-pcr-nothing"), uid);
            return;
        }

        if (cycler.TemperatureSetting == 0)
        {
            if (!TryTune(uid, vial, sample))
                _popup.PopupEntity(Loc.GetString("genetics-pcr-cold"), uid);
            return;
        }

        var hot = cycler.TemperatureSetting == 2;
        if (!HasGeneFragment(sample))
        {
            HeatBlood(uid, sample, hot);
            return;
        }

        var sources = new List<(EntityUid Entity, string Solution)>
        {
            (uid, PcrCyclerComponent.SolutionName),
            (vial, sample.Solution),
        };

        if (!TryFindPrimer(sources, out var branch, out var ambiguous))
        {
            _popup.PopupEntity(Loc.GetString(ambiguous ? "genetics-pcr-primers" : "genetics-pcr-reagents"), uid);
            return;
        }

        var genes = new List<GeneFragment>();
        var matched = new List<GeneFragment>();
        foreach (var fragment in sample.Fragments)
        {
            if (IsEntityLine(fragment))
                continue;

            genes.Add(fragment);
            if (fragment.Branch == branch)
                matched.Add(fragment);
        }

        if (matched.Count == 0)
        {
            if (!TryConsumeCycle(uid, sources, branch, false))
                return;

            foreach (var gene in genes)
                Corrupt(gene);

            sample.Purity = Math.Max(0f, sample.Purity - 0.12f);
            _popup.PopupEntity(Loc.GetString("genetics-pcr-wrong"), uid);
            return;
        }

        if (!hot && sample.Purity < CleanPurity)
        {
            if (!TryConsumeCycle(uid, sources, branch, false))
                return;

            sample.Purity = Math.Min(1f, sample.Purity + CleanStep);
            _popup.PopupEntity(Loc.GetString("genetics-pcr-clean", ("purity", (int)(sample.Purity * 100))), uid);
            return;
        }

        var links = GetLinks(sources);
        if (links.Count == 0)
        {
            _popup.PopupEntity(Loc.GetString("genetics-pcr-links"), uid);
            return;
        }

        matched.RemoveAll(fragment => !links.TrueForAll(fragment.Sequence.Contains));
        if (matched.Count == 0)
        {
            _popup.PopupEntity(Loc.GetString("genetics-pcr-links-wrong"), uid);
            return;
        }

        if (matched.TrueForAll(fragment => fragment.Copies >= CopyCap))
        {
            _popup.PopupEntity(Loc.GetString("genetics-pcr-capped"), uid);
            return;
        }

        if (!TryConsumeCycle(uid, sources, branch, true))
            return;

        var factor = hot ? HotFactor : 2;
        foreach (var fragment in matched)
            fragment.Copies = Math.Min(CopyCap, Math.Max(1, fragment.Copies) * factor);

        if (!hot)
        {
            _popup.PopupEntity(Loc.GetString("genetics-pcr-double", ("copies", matched[0].Copies)), uid);
            return;
        }

        var broken = _random.Prob(HotRisk(sample.Purity));
        sample.Purity = Math.Max(0f, sample.Purity - HotPurityLoss);
        if (broken)
            Corrupt(_random.Pick(matched));

        _popup.PopupEntity(Loc.GetString(broken ? "genetics-pcr-hot-broken" : "genetics-pcr-hot",
            ("copies", matched[0].Copies)), uid);
    }

    /// <summary>
    /// Blood without a gene has nothing to copy, so plain warmth cleans it and no reagent is spent.
    /// </summary>
    private void HeatBlood(EntityUid uid, GeneSampleComponent sample, bool hot)
    {
        if (hot)
        {
            Corrupt(sample.Fragments[0]);
            _popup.PopupEntity(Loc.GetString("genetics-pcr-blood-hot"), uid);
            return;
        }

        if (sample.Purity >= CleanPurity)
        {
            _popup.PopupEntity(Loc.GetString("genetics-pcr-blood-ready"), uid);
            return;
        }

        sample.Purity = Math.Min(1f, sample.Purity + CleanStep);
        _popup.PopupEntity(Loc.GetString("genetics-pcr-clean", ("purity", (int)(sample.Purity * 100))), uid);
    }

    private void ApplyTemperature(EntityUid uid, PcrCyclerComponent cycler)
    {
        var setting = Math.Clamp(cycler.TemperatureSetting, 0, CycleTemperatures.Length - 1);
        cycler.TemperatureSetting = setting;
        if (!_solutions.TryGetSolution(uid, PcrCyclerComponent.SolutionName, out var soln, out _))
            return;

        _solutions.SetTemperature(soln.Value, CycleTemperatures[setting]);
    }

    private bool TryFindPrimer(List<(EntityUid Entity, string Solution)> sources, out GeneBranch branch, out bool ambiguous)
    {
        branch = GeneBranch.Physical;
        ambiguous = false;
        string? found = null;
        foreach (var (entity, solutionName) in sources)
        {
            if (!_solutions.TryGetSolution(entity, solutionName, out _, out var solution))
                continue;

            foreach (var (reagent, quantity) in solution.Contents)
            {
                if (quantity <= FixedPoint2.Zero)
                    continue;

                string id = reagent.Prototype;
                if (!Primers.ContainsKey(id))
                    continue;

                if (found != null && found != id)
                {
                    ambiguous = true;
                    return false;
                }

                found = id;
            }
        }

        if (found == null)
            return false;

        branch = Primers[found];
        return true;
    }

    private FixedPoint2 Quantity(List<(EntityUid Entity, string Solution)> sources, string reagent)
    {
        var total = FixedPoint2.Zero;
        foreach (var (entity, solutionName) in sources)
        {
            if (_solutions.TryGetSolution(entity, solutionName, out _, out var solution))
                total += solution.GetTotalPrototypeQuantity(reagent);
        }

        return total;
    }

    /// <summary>
    /// Letters of every link poured in.
    /// </summary>
    private List<string> GetLinks(List<(EntityUid Entity, string Solution)> sources)
    {
        var links = new List<string>();
        foreach (var codon in DnaSequence.Codons)
        {
            if (Quantity(sources, LinkPrefix + codon) > FixedPoint2.Zero)
                links.Add(codon);
        }

        return links;
    }

    /// <summary>
    /// Takes one unit of primer and replicase, and of links when copies are built. Takes nothing if any is short.
    /// </summary>
    private bool TryConsumeCycle(
        EntityUid uid,
        List<(EntityUid Entity, string Solution)> sources,
        GeneBranch branch,
        bool links)
    {
        var one = FixedPoint2.New(1);
        var primer = Primers.First(pair => pair.Value == branch).Key;
        if (Quantity(sources, "GenePolymerase") < one || Quantity(sources, primer) < one)
        {
            _popup.PopupEntity(Loc.GetString("genetics-pcr-reagents"), uid);
            return false;
        }

        if (links)
        {
            var present = GetLinks(sources);
            var total = FixedPoint2.Zero;
            foreach (var codon in present)
                total += Quantity(sources, LinkPrefix + codon);

            if (total < one)
            {
                _popup.PopupEntity(Loc.GetString("genetics-pcr-links"), uid);
                return false;
            }

            var left = one;
            foreach (var codon in present)
            {
                var take = FixedPoint2.Min(left, Quantity(sources, LinkPrefix + codon));
                if (take > FixedPoint2.Zero && ConsumeAmount(sources, LinkPrefix + codon, take))
                    left -= take;
            }
        }

        return ConsumeAmount(sources, "GenePolymerase", one) && ConsumeAmount(sources, primer, one);
    }

    private bool ConsumeAmount(List<(EntityUid Entity, string Solution)> sources, string reagent, FixedPoint2 amount)
    {
        if (Quantity(sources, reagent) < amount)
            return false;

        var left = amount;
        foreach (var (entity, solutionName) in sources)
        {
            if (left <= FixedPoint2.Zero)
                break;

            if (!_solutions.TryGetSolution(entity, solutionName, out var soln, out var solution))
                continue;

            var have = solution.GetTotalPrototypeQuantity(reagent);
            if (have <= FixedPoint2.Zero)
                continue;

            var take = have < left ? have : left;
            _solutions.RemoveReagent(soln.Value, reagent, take);
            left -= take;
        }

        return left <= FixedPoint2.Zero;
    }

    private bool TryConsumeReagent(EntityUid uid, string solutionName, string reagent, FixedPoint2 amount)
    {
        if (!_solutions.TryGetSolution(uid, solutionName, out var soln, out var solution))
            return false;

        if (solution.GetTotalPrototypeQuantity(reagent) < amount)
            return false;

        return _solutions.RemoveReagent(soln.Value, reagent, amount) > FixedPoint2.Zero;
    }

    private void Corrupt(GeneFragment fragment)
    {
        if (fragment.Sequence.Count == 0)
            return;

        var index = _random.Next(fragment.Sequence.Count);
        fragment.Sequence[index] = DnaSequence.NextCodon(fragment.Sequence[index]);
        fragment.Shown.Clear();
    }

    private void OnCassetteInteract(Entity<GeneCassetteComponent> ent, ref AfterInteractEvent args)
    {
        if (args.Handled || !args.CanReach || args.Target is not { } target)
            return;

        if (ent.Comp.Empty)
        {
            _popup.PopupEntity(Loc.GetString("genetics-cassette-used"), ent, args.User);
            return;
        }

        if (_genetics.IsSteel(target))
        {
            _popup.PopupEntity(Loc.GetString("genetics-steel-no-mutate"), target, args.User);
            return;
        }

        if (!HasComp<GenomeComponent>(target))
        {
            _popup.PopupEntity(Loc.GetString("genetics-injector-no-genome", ("target", Identity.Name(target, EntityManager, args.User))), target, args.User);
            return;
        }

        var doAfter = new DoAfterArgs(EntityManager, args.User, ent.Comp.Delay, new GeneCassetteDoAfterEvent(), ent, target, ent)
        {
            BreakOnMove = true,
            BreakOnDamage = true,
            NeedHand = true,
            BlockDuplicate = true,
        };

        if (_doAfter.TryStartDoAfter(doAfter))
            args.Handled = true;
    }

    private void OnCassetteDoAfter(Entity<GeneCassetteComponent> ent, ref GeneCassetteDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled || args.Target is not { } target || ent.Comp.Empty)
            return;

        if (!_genetics.TryImplantCassette(target, ent.Comp.GeneId, ent.Comp.Sequence, ent.Comp.InstabilityBonus - ent.Comp.LoadCut))
            return;

        ent.Comp.Used = true;
        _audio.PlayPvs("/Audio/Items/hypospray.ogg", target);
        args.Handled = true;
    }

    private void OnCassetteExamined(Entity<GeneCassetteComponent> ent, ref ExaminedEvent args)
    {
        if (!args.IsInDetailsRange)
            return;

        if (ent.Comp.Empty)
        {
            args.PushMarkup(Loc.GetString("genetics-cassette-used"));
            return;
        }

        args.PushMarkup(Loc.GetString("genetics-cassette-examine",
            ("sequence", DnaSequence.Format(ent.Comp.Sequence)),
            ("promoter", PromoterName(ent.Comp.InstabilityBonus))));

        if (ent.Comp.LoadCut > 0)
            args.PushMarkup(Loc.GetString("genetics-cassette-tuned", ("cut", ent.Comp.LoadCut)));
    }

    private static GeneFragment CloneFragment(GeneFragment src)
    {
        return new GeneFragment
        {
            GeneId = src.GeneId,
            Branch = src.Branch,
            Offset = src.Offset,
            Copies = src.Copies,
            Sequence = new List<string>(src.Sequence),
            Shown = new List<string>(src.Shown),
            Tuning = src.Tuning,
        };
    }

    private string BranchName(GeneBranch branch)
    {
        return Loc.GetString($"genetics-branch-{branch.ToString().ToLowerInvariant()}");
    }

    private string PromoterName(int bonus)
    {
        var key = bonus switch
        {
            >= 28 => "genetics-promoter-strong",
            >= 12 => "genetics-promoter-mid",
            _ => "genetics-promoter-weak",
        };
        return Loc.GetString(key);
    }
}
