#nullable enable
using System.Linq;
using Content.Server._Forge.Atmos;
using Content.Server.NodeContainer.Nodes;
using Content.Shared._Forge.CCVars;
using Content.Shared.Atmos;
using Content.Shared.Atmos.Components;
using Content.Shared.NodeContainer;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Forge.Atmos;

/// <summary>A pipe held over the burst pressure bursts after a while, and holds if the pressure drops in time.</summary>
[TestFixture]
[TestOf(typeof(PipeBurstSystem))]
public sealed class PipeBurstTest
{
    private const float BurstTime = 6f;

    [TestCase("GasPipeStraight", 1.2f, false, true)]
    [TestCase("GasPipeStraight", 0.95f, false, false)]
    [TestCase("GasPipeStraight", 1.2f, true, false)]
    [TestCase("ReactorGasPipe", 1.2f, false, false)]
    [TestCase("TegCirculator", 1.2f, false, false)]
    public async Task OverloadedPipeBursts(string proto, float load, bool vent, bool bursts)
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Dirty = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var map = await pair.CreateTestMap();
        var pipe = EntityUid.Invalid;
        PipeNode node = default!;
        var limit = 0f;

        await server.WaitPost(() =>
        {
            server.CfgMan.SetCVar(ForgeCCVars.PipeBurstTime, BurstTime);
            limit = server.CfgMan.GetCVar(ForgeCCVars.PipeBurstPressure);
            entMan.EnsureComponent<GridAtmosphereComponent>(map.Grid);
            pipe = entMan.SpawnEntity(proto, map.GridCoords);
        });
        await server.WaitRunTicks(5);

        await server.WaitAssertion(() =>
        {
            var container = entMan.GetComponent<NodeContainerComponent>(pipe);
            node = container.Nodes.Values.OfType<PipeNode>().First();
            Fill(node.Air, load * limit);
        });

        await server.WaitRunTicks(pair.SecondsToTicks(BurstTime / 2));
        await server.WaitAssertion(() =>
        {
            Assert.That(entMan.EntityExists(pipe), "The pipe burst without giving anyone time to react.");
            Assert.That(entMan.HasComponent<StrainedPipeComponent>(pipe), Is.EqualTo(bursts || vent));

            if (vent)
                Fill(node.Air, 0.5f * limit);
        });

        await server.WaitRunTicks(pair.SecondsToTicks(BurstTime));
        await server.WaitAssertion(() =>
        {
            var broken = 0;
            var query = entMan.AllEntityQueryEnumerator<MetaDataComponent, TransformComponent>();

            while (query.MoveNext(out var meta, out var xform))
            {
                if (meta.EntityPrototype?.ID == "GasPipeBroken" && xform.MapUid == map.MapUid)
                    broken++;
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That(entMan.EntityExists(pipe), Is.Not.EqualTo(bursts));
                Assert.That(entMan.HasComponent<StrainedPipeComponent>(pipe), Is.False);

                if (!bursts)
                    Assert.That(broken, Is.Zero);
            }
        });

        await pair.CleanReturnAsync();
    }

    private static void Fill(GasMixture air, float pressure)
    {
        air.Clear();
        air.Temperature = Atmospherics.T20C;
        air.SetMoles(Gas.Nitrogen, pressure * air.Volume / (Atmospherics.R * Atmospherics.T20C));
    }
}
