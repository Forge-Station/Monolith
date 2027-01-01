#nullable enable
using Content.Server.Materials;
using Content.Shared.Chemistry.Components.SolutionManager;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.FixedPoint;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Forge.Wolfmed;

/// <summary>
/// A metal limb held "Steel", a material rather than a reagent, and spilling it threw halfway through the reclaimer:
/// the materials were paid out and the limb stayed.
/// </summary>
[TestFixture]
[TestOf(typeof(MaterialReclaimerSystem))]
public sealed class ForgeLimbReclaimTest
{
    private const string Limb = "LeftHandCybernetic";

    [Test]
    public async Task MetalLimbHoldsOnlyKnownReagents()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            var limb = server.EntMan.SpawnEntity(Limb, map.GridCoords);
            var checkedReagents = 0;
            foreach (var (name, solution) in server.System<SharedSolutionContainerSystem>().EnumerateSolutions(limb))
            {
                foreach (var quantity in solution.Comp.Solution.Contents)
                {
                    checkedReagents++;
                    Assert.That(server.ProtoMan.HasIndex<ReagentPrototype>(quantity.Reagent.Prototype), Is.True,
                        $"{name} holds unknown reagent {quantity.Reagent.Prototype}.");
                }
            }

            Assert.That(checkedReagents, Is.GreaterThan(0), "The limb holds nothing; this test guards nothing.");
        });

        await pair.CleanReturnAsync();
    }

    /// <summary>Limbs on ships saved before the fix still hold the unknown reagent.</summary>
    [Test]
    public async Task UnknownReagentDoesNotStopTheReclaimer()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        EntityUid limb = default;

        await server.WaitAssertion(() =>
        {
            var solutions = server.System<SharedSolutionContainerSystem>();
            var reclaimer = server.EntMan.SpawnEntity("MaterialReclaimer", map.GridCoords);
            limb = server.EntMan.SpawnEntity(Limb, map.GridCoords);

            // A full tank makes the reclaimer spill, which is where the unknown reagent threw.
            Assert.That(solutions.TryGetSolution(reclaimer, "output", out var output, out var tank), Is.True);
            solutions.TryAddReagent(output!.Value, "Water", tank!.AvailableVolume, out _);
            Assert.That(tank.AvailableVolume, Is.EqualTo(FixedPoint2.Zero));

            Assert.That(solutions.TryGetSolution(limb, "food", out _, out var food), Is.True);
            food!.RemoveAllSolution();
            food.AddReagent("Steel", FixedPoint2.New(6));

            Assert.DoesNotThrow(() => server.System<MaterialReclaimerSystem>().Reclaim(reclaimer, limb));
        });

        await pair.RunTicksSync(2);
        await server.WaitAssertion(() => Assert.That(server.EntMan.Deleted(limb), Is.True, "The reclaimed limb is still there."));
        await pair.CleanReturnAsync();
    }
}
