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
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.FixedPoint;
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
            var amplify = loc.GetString("genetics-step-amplify", ("branch", branch), ("copies", 1), ("needed", 4), ("passes", 2));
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
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Dirty = true });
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
