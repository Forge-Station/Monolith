#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Content.Server._Forge.Genetics;
using Content.Server._Forge.Genetics.Components;
using Content.Server._NF.Shipyard.Systems;
using Content.Server.GameTicking;
using Content.Server.Power.Components;
using Content.Shared._Forge.Genetics;
using Content.Shared._Forge.Genetics.Mutations;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.FixedPoint;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Humanoid;
using Content.Shared.Inventory;
using Robust.Shared.Containers;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Forge.Genetics;

[TestFixture]
[TestOf(typeof(GeneFoundrySystem))]
public sealed class GeneFoundryTest
{
    /// <summary>
    /// Every gene can be found each round, on its own branch, with a recipe an enzyme can cut.
    /// </summary>
    [Test]
    public async Task RecipesTest()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;

        await server.WaitAssertion(() =>
        {
            var genetics = server.System<GeneticsSystem>();
            var genes = server.ResolveDependency<IPrototypeManager>().EnumeratePrototypes<GenePrototype>()
                .Where(gene => gene.SpeciesTarget == null || !genetics.IsSteelSpecies(gene.SpeciesTarget.Value))
                .ToList();

            Assert.That(genes, Is.Not.Empty);
            Assert.Multiple(() =>
            {
                foreach (var gene in genes)
                {
                    Assert.That(genetics.IsGeneInRound(gene.ID), $"{gene.ID} is missing from the round");
                    Assert.That(genetics.GetRoundBranch(gene.ID), Is.EqualTo(gene.Branch), gene.ID);
                    Assert.That(genetics.GetRecipe(gene.ID).Intersect(DnaSequence.CutSites), Is.Not.Empty,
                        $"{gene.ID} cannot be cut out");
                }
            });
        });

        await pair.CleanReturnAsync();
    }

    /// <summary>
    /// A primer aims the mutagen at its branch. Without one the roll never turns into a body form.
    /// </summary>
    [Test]
    public async Task PrimerAimsMutagenTest()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            Assert.Multiple(() =>
            {
                foreach (var branch in Enum.GetValues<GeneBranch>())
                {
                    for (var i = 0; i < 5; i++)
                        Assert.That(Mutate(server.EntMan, map.GridCoords, $"GenePrimer{branch}").Branch, Is.EqualTo(branch));
                }

                for (var i = 0; i < 40; i++)
                    Assert.That(Mutate(server.EntMan, map.GridCoords, null).Branch, Is.Not.EqualTo(GeneBranch.Morphology));
            });
        });

        await pair.CleanReturnAsync();
    }

    /// <summary>
    /// The console reads the tube in its slot, names the next step, and prints a journaled gene for mutagen.
    /// </summary>
    [Test]
    public async Task ConsoleTest()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var entMan = server.EntMan;
            var foundry = server.System<GeneFoundrySystem>();
            var genetics = server.System<GeneticsSystem>();
            var solutions = server.System<SharedSolutionContainerSystem>();
            var slots = server.System<ItemSlotsSystem>();
            var loc = server.ResolveDependency<ILocalizationManager>();
            const string gene = "GeneNightVision";

            var console = entMan.SpawnEntity("ComputerGeneticsConsole", map.GridCoords);
            var consoleComp = entMan.GetComponent<GeneticsConsoleComponent>(console);
            entMan.GetComponent<ApcPowerReceiverComponent>(console).Powered = true;
            var scanner = entMan.SpawnEntity("DnaModifierScanner", map.GridCoords);
            consoleComp.Scanner = scanner;
            consoleComp.Servers.Add(entMan.SpawnEntity("MachineGeneticsServer", map.GridCoords));

            var tube = foundry.SpawnFragment(console, gene);
            var sample = entMan.GetComponent<GeneSampleComponent>(tube);
            Assert.That(genetics.IsDiscovered(console, gene), Is.False);
            Assert.That(slots.TryInsert(console, GeneticsConsoleComponent.TubeSlot, tube, null));
            Assert.That(genetics.IsDiscovered(console, gene));

            var branch = loc.GetString("genetics-branch-vision");
            var links = string.Join(", ", sample.Fragments[0].Sequence.Distinct());
            var amplify = loc.GetString("genetics-step-amplify", ("branch", branch), ("copies", 1), ("needed", 4),
                ("links", links), ("risk", 0), ("passes", 2));
            Assert.That(foundry.DescribeSample(console, sample).Fragments.Single().Step, Is.EqualTo(amplify));

            sample.Fragments[0].Copies = 4;
            var cut = foundry.DescribeSample(console, sample).Fragments.Single().Step;
            Assert.That(sample.Fragments[0].Sequence.Any(codon => DnaSequence.CutSites.Contains(codon) && cut.Contains($"({codon})")),
                $"no enzyme named: {cut}");

            // Printing needs mutagen in the linked scanner, and spends it.
            var message = new GeneticsConsoleActionMessage(GeneticsConsoleAction.Print, gene) { Actor = console };
            var before = entMan.Count<GeneSampleComponent>();
            entMan.EventBus.RaiseLocalEvent(console, message);
            Assert.That(entMan.Count<GeneSampleComponent>(), Is.EqualTo(before));

            Assert.That(solutions.TryGetSolution(scanner, DnaModifierScannerComponent.MutagenSolution, out var soln, out var solution));
            solutions.TryAddReagent(soln!.Value, "UnstableMutagen", FixedPoint2.New(15));
            entMan.EventBus.RaiseLocalEvent(console, message);
            Assert.That(entMan.Count<GeneSampleComponent>(), Is.EqualTo(before + 1));
            Assert.That(solution!.Volume, Is.EqualTo(FixedPoint2.New(15) - consoleComp.PrintCost));
        });

        await pair.CleanReturnAsync();
    }

    /// <summary>
    /// The block cleans plain blood for free, builds copies only from links of the recipe,
    /// and ruins a gene fed with the wrong primer.
    /// </summary>
    [Test]
    public async Task ThermalBlockTest()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var entMan = server.EntMan;
            var foundry = server.System<GeneFoundrySystem>();
            var recipe = server.System<GeneticsSystem>().GetRecipe("GeneNightVision").ToList();
            var right = $"Nucleotide{recipe[0]}";
            var wrong = $"Nucleotide{DnaSequence.Codons.First(codon => !recipe.Contains(codon))}";

            var blood = Load(null, out var block, out var cycler);
            blood.SourcePrototype = "MobHuman";
            blood.Purity = 0.5f;
            blood.Fragments.Add(new GeneFragment { GeneId = "entity:MobHuman", Sequence = new List<string> { "AA", "CC", "GG" } });
            foundry.RunCycle(block, cycler);
            Assert.That(blood.Purity, Is.EqualTo(0.75f).Within(0.001f));

            var good = Load(recipe, out block, out cycler, "GenePrimerVision", "GenePolymerase", right);
            foundry.RunCycle(block, cycler);
            Assert.That(good.Fragments[0].Copies, Is.EqualTo(2));
            foundry.RunCycle(block, cycler);
            foundry.RunCycle(block, cycler);
            Assert.That(good.Fragments[0].Copies, Is.EqualTo(4), "two units feed two passes");

            var foreign = Load(recipe, out block, out cycler, "GenePrimerVision", "GenePolymerase", right, wrong);
            foundry.RunCycle(block, cycler);
            Assert.That(foreign.Fragments[0].Copies, Is.EqualTo(1));
            Assert.That(foreign.Fragments[0].Sequence, Is.EqualTo(recipe));

            var hot = Load(recipe, out block, out cycler, "GenePrimerVision", "GenePolymerase", right);
            cycler.TemperatureSetting = 2;
            foundry.RunCycle(block, cycler);
            Assert.That(hot.Fragments[0].Copies, Is.EqualTo(4));
            Assert.That(hot.Fragments[0].Sequence, Is.EqualTo(recipe), "a pure sample never breaks");

            var ruined = Load(recipe, out block, out cycler, "GenePrimerNeural", "GenePolymerase");
            foundry.RunCycle(block, cycler);
            Assert.That(ruined.Fragments[0].Sequence, Is.Not.EqualTo(recipe));

            var raw = Load(recipe, out block, out cycler, "GeneNuclease");
            cycler.TemperatureSetting = 0;
            foundry.RunCycle(block, cycler);
            Assert.That(raw.Fragments[0].Tuning, Is.Zero, "one copy is not a finished gene");
            Assert.That(raw.Fragments[0].Sequence, Is.EqualTo(recipe));

            var resting = Load(recipe, out block, out cycler);
            resting.Fragments[0].Copies = 4;
            cycler.TemperatureSetting = 0;
            foundry.RunCycle(block, cycler);
            Assert.That(resting.Fragments[0].Tuning, Is.Zero, "the cold block only rests without leach");

            var tuned = Load(recipe, out block, out cycler, "GeneNuclease");
            tuned.Fragments[0].Copies = 4;
            cycler.TemperatureSetting = 0;
            foundry.RunCycle(block, cycler);
            var kept = tuned.Fragments[0].Sequence.SequenceEqual(recipe);
            Assert.That(tuned.Fragments[0].Tuning, Is.EqualTo(kept ? 1 : 0), "a pass either cuts the load or breaks the gene");

            GeneSampleComponent Load(List<string>? gene, out EntityUid uid, out PcrCyclerComponent comp, params string[] reagents)
            {
                uid = entMan.SpawnEntity("PcrCycler", map.GridCoords);
                comp = entMan.GetComponent<PcrCyclerComponent>(uid);
                entMan.GetComponent<ApcPowerReceiverComponent>(uid).Powered = true;
                var solutions = server.System<SharedSolutionContainerSystem>();
                Assert.That(solutions.TryGetSolution(uid, PcrCyclerComponent.SolutionName, out var soln, out _));
                foreach (var reagent in reagents)
                    solutions.TryAddReagent(soln!.Value, reagent, FixedPoint2.New(2));

                var vial = entMan.SpawnEntity("GeneSampleVial", map.GridCoords);
                var sample = entMan.GetComponent<GeneSampleComponent>(vial);
                if (gene != null)
                {
                    sample.Fragments.Add(new GeneFragment
                    {
                        GeneId = "GeneNightVision",
                        Branch = GeneBranch.Vision,
                        Sequence = new List<string>(gene),
                    });
                }

                Assert.That(server.System<SharedContainerSystem>().Insert(vial, comp.Slot!));
                return sample;
            }
        });

        await pair.CleanReturnAsync();
    }

    /// <summary>
    /// A console buys a whole ordered cassette once. A broken one stays with its owner.
    /// </summary>
    [Test]
    public async Task OrdersTest()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Dirty = true });
        var server = pair.Server;
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var entMan = server.EntMan;
            var orders = server.System<GeneOrderSystem>();
            var genetics = server.System<GeneticsSystem>();
            var console = entMan.SpawnEntity(null, map.GridCoords);

            Assert.That(orders.GetOrders(), Has.Count.EqualTo(3));
            Assert.That(orders.GetOrders().Select(entry => entry.GeneId).Distinct().Count(), Is.EqualTo(3));
            Assert.That(orders.DescribeOrders(), Has.Count.EqualTo(3));

            var tuned = orders.GetOrders().First(entry => entry.Kind == GeneOrderKind.Load);
            Assert.That(orders.TrySell(console, Cassette(tuned.GeneId), out _), Is.False, "an untuned gene is too heavy");

            var order = orders.GetOrders().First(entry => entry.Kind == GeneOrderKind.Gene);

            foreach (var kind in Enum.GetValues<GeneOrderKind>())
            {
                var wanted = orders.RollOrder(kind)!;
                var brought = Cassette(wanted.GeneId);
                brought.Comp.LoadCut = 100;
                Assert.That(orders.Fits(wanted, brought), Is.True, "a contract takes the gene it names");
                Assert.That(orders.Fits(order, brought), Is.False, "and no other");
            }

            var broken = Cassette(order.GeneId);
            broken.Comp.Sequence.RemoveAt(0);
            Assert.That(orders.TrySell(console, broken, out _), Is.False);

            Assert.That(orders.TrySell(console, Cassette(order.GeneId), out _), Is.True);
            Assert.That(orders.GetOrders(), Has.Count.EqualTo(2));
            Assert.That(orders.TrySell(console, Cassette(order.GeneId), out _), Is.False, "a gene sells once a round");

            Entity<GeneCassetteComponent> Cassette(string geneId)
            {
                var uid = entMan.SpawnEntity("GeneCassetteInjector", map.GridCoords);
                var comp = entMan.GetComponent<GeneCassetteComponent>(uid);
                comp.GeneId = geneId;
                comp.Sequence = genetics.GetRecipe(geneId).ToList();
                return (uid, comp);
            }
        });

        await pair.CleanReturnAsync();
    }

    /// <summary>
    /// The spear and the armor of the combat skeleton come and go, and unstable DNA gives the body its looks back.
    /// </summary>
    [Test]
    public async Task BodyGenesTest()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var entMan = server.EntMan;
            var genetics = server.System<GeneticsSystem>();
            var inventory = server.System<InventorySystem>();
            var human = entMan.SpawnEntity("MobHuman", map.GridCoords);

            var bones = entMan.AddComponent<GeneticBoneWeaponComponent>(human);
            entMan.EventBus.RaiseLocalEvent(human, new GeneticBoneWeaponActionEvent());
            Assert.That(bones.SpawnedWeapon, Is.Not.Null);
            Assert.That(server.System<SharedHandsSystem>().IsHolding((human, null), bones.SpawnedWeapon), Is.True);
            entMan.EventBus.RaiseLocalEvent(human, new GeneticBoneWeaponActionEvent());
            Assert.That(bones.SpawnedWeapon, Is.Null);

            entMan.EventBus.RaiseLocalEvent(human, new GeneticBoneArmorActionEvent());
            Assert.That(bones.SpawnedArmor, Has.Count.EqualTo(2));
            Assert.That(inventory.TryGetSlotEntity(human, "head", out _), Is.True);
            entMan.EventBus.RaiseLocalEvent(human, new GeneticBoneArmorActionEvent());
            Assert.That(bones.SpawnedArmor, Is.Empty);

            var looks = entMan.GetComponent<HumanoidAppearanceComponent>(human);
            var before = looks.CustomBaseLayers.Count;
            Assert.That(genetics.TryActivateGene(human, "GeneUnstableDna", requireComplete: false), Is.True);
            Assert.That(looks.CustomBaseLayers[HumanoidVisualLayers.Chest].Id?.Id, Is.EqualTo("GeneFleshChest"));
            Assert.That(genetics.TryDeactivateGene(human, "GeneUnstableDna"), Is.True);
            Assert.That(looks.CustomBaseLayers, Has.Count.EqualTo(before));
        });

        await pair.CleanReturnAsync();
    }

    /// <summary>
    /// A ship saved and loaded again brings back an empty journal and empty tubes, cassettes and plates.
    /// </summary>
    [Test]
    public async Task SavedShipForgetsGenesTest()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Dirty = true });
        var server = pair.Server;
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var entMan = server.EntMan;
            var shipyard = server.System<ShipyardSystem>();
            var dna = entMan.SpawnEntity("MachineGeneticsServer", map.GridCoords);
            entMan.GetComponent<GeneticsServerComponent>(dna).Discovered.Add("GeneNightVision");

            var genetics = server.System<GeneticsSystem>();
            var recipe = new List<string>(genetics.GetRecipe("GeneNightVision"));
            foreach (var id in new[] { "GeneSampleVial", "EmptyPlasmid" })
            {
                var tube = entMan.GetComponent<GeneSampleComponent>(entMan.SpawnEntity(id, map.GridCoords));
                tube.SourcePrototype = "MobHuman";
                tube.StickyEnd = "AA";
                tube.Fragments.Add(new GeneFragment { GeneId = "GeneNightVision", Sequence = recipe });
            }

            var full = entMan.GetComponent<GeneCassetteComponent>(entMan.SpawnEntity("GeneCassetteInjector", map.GridCoords));
            full.GeneId = "GeneNightVision";
            full.Sequence = recipe;
            Assert.That(full.Empty, Is.False);

            var growing = entMan.GetComponent<CulturePlateComponent>(entMan.SpawnEntity("CulturePlate", map.GridCoords));
            growing.IsCulturing = true;
            growing.Fragments.Add(new GeneFragment { GeneId = "GeneNightVision", Sequence = recipe });

            Assert.That(shipyard.TrySaveShip(map.Grid, out var data));
            Assert.That(data, Does.Contain("MachineGeneticsServer"));
            Assert.That(data, Does.Not.Contain("GeneNightVision"));
            Assert.That(shipyard.TryAddSavedShip(data!, out var ship));

            var found = 0;
            var servers = entMan.EntityQueryEnumerator<GeneticsServerComponent, TransformComponent>();
            while (servers.MoveNext(out _, out var comp, out var xform))
            {
                if (xform.GridUid != ship)
                    continue;

                found++;
                Assert.That(comp.Discovered, Is.Empty);
            }

            Assert.That(found, Is.EqualTo(1));

            var tubes = 0;
            var samples = entMan.EntityQueryEnumerator<GeneSampleComponent, TransformComponent>();
            while (samples.MoveNext(out _, out var sample, out var xform))
            {
                if (xform.GridUid != ship)
                    continue;

                tubes++;
                Assert.That(sample.Fragments, Is.Empty);
                Assert.That(sample.SourcePrototype, Is.Empty);
                Assert.That(sample.StickyEnd, Is.Empty);
            }

            var cassettes = 0;
            var cassetteQuery = entMan.EntityQueryEnumerator<GeneCassetteComponent, TransformComponent>();
            while (cassetteQuery.MoveNext(out _, out var cassette, out var xform))
            {
                if (xform.GridUid != ship)
                    continue;

                cassettes++;
                Assert.That(cassette.Empty);
            }

            var plates = 0;
            var plateQuery = entMan.EntityQueryEnumerator<CulturePlateComponent, TransformComponent>();
            while (plateQuery.MoveNext(out _, out var plate, out var xform))
            {
                if (xform.GridUid != ship)
                    continue;

                plates++;
                Assert.That(plate.IsCulturing, Is.False);
                Assert.That(plate.Fragments, Is.Empty);
            }

            Assert.That((tubes, cassettes, plates), Is.EqualTo((2, 1, 1)));
        });

        await pair.CleanReturnAsync();
    }

    /// <summary>
    /// Hybrid recipes are rolled again every round, like those of ordinary genes.
    /// </summary>
    [Test]
    public async Task HybridRecipesChangeTest()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Dirty = true, DummyTicker = false }); // a dummy ticker never restarts the round
        var server = pair.Server;
        var genetics = server.System<GeneticsSystem>();
        var hybrids = server.ResolveDependency<IPrototypeManager>().EnumeratePrototypes<GenePrototype>()
            .Where(gene => gene.Complex)
            .Select(gene => gene.ID)
            .ToList();

        List<string> Read() => hybrids.Select(id => DnaSequence.Format(genetics.GetRecipe(id))).ToList();

        var before = new List<string>();
        await server.WaitPost(() => before = Read());
        await server.WaitPost(() => server.System<GameTicker>().RestartRound());
        await pair.RunTicksSync(5);
        await server.WaitAssertion(() =>
        {
            Assert.That(before, Is.Not.Empty);
            Assert.That(Read(), Is.Not.EqualTo(before));
        });

        await pair.CleanReturnAsync();
    }

    private static GeneFragment Mutate(IEntityManager entMan, EntityCoordinates coords, string? primer)
    {
        var solutions = entMan.System<SharedSolutionContainerSystem>();
        var vial = entMan.SpawnEntity("GeneSampleVial", coords);
        var sample = entMan.GetComponent<GeneSampleComponent>(vial);
        sample.SourcePrototype = "MobHuman";
        Assert.That(solutions.TryGetSolution(vial, GeneSampleComponent.SolutionName, out var soln, out _));
        if (primer != null)
            solutions.TryAddReagent(soln!.Value, primer, FixedPoint2.New(2));

        solutions.TryAddReagent(soln!.Value, "UnstableMutagen", FixedPoint2.New(1));
        return sample.Fragments.Single();
    }
}
