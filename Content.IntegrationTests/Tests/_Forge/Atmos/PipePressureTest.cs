#nullable enable
using System.Collections.Generic;
using Content.Server.Atmos.EntitySystems;
using Content.Server.Atmos.Piping.Binary.Components;
using Content.Server.Atmos.Piping.Trinary.Components;
using Content.Server.NodeContainer.EntitySystems;
using Content.Server.NodeContainer.Nodes;
using Content.Server.Power.Components;
using Content.Shared._Forge.BsEnergy;
using Content.Shared.Atmos;
using Content.Shared.Atmos.Components;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Forge.Atmos;

/// <summary>
/// Pumps, mixers and filters must not push a pipe past their pressure limit, whatever gas they move, and must put what
/// did not fit back.
/// </summary>
[TestFixture]
public sealed class PipePressureTest
{
    [TestPrototypes]
    private const string Prototypes = @"
- type: entity
  parent: GasMixer
  id: PipePressureTestMixer
  components:
  - type: GasMixer
    startOnMapInit: true
    targetPressure: 4500
";

    /// <summary>Cold, light gas nearly at the limit, and hot gas of a high heat capacity to push into it.</summary>
    [TestCase("GasPressurePump", Atmospherics.MaxOutputPressure)]
    [TestCase("GasVolumePump", 2 * Atmospherics.MaxOutputPressure)]
    [TestCase("PipePressureTestMixer", Atmospherics.MaxOutputPressure)]
    [TestCase("GasFilter", Atmospherics.MaxOutputPressure)]
    public async Task ADeviceStopsAtItsLimit(string proto, float limit)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var map = await pair.CreateTestMap();
        var device = EntityUid.Invalid;

        await server.WaitPost(() =>
        {
            device = entMan.SpawnEntity(proto, map.GridCoords);

            if (entMan.TryGetComponent<ApcPowerReceiverComponent>(device, out var power))
                power.NeedsPower = false;
        });
        await server.WaitRunTicks(5);

        await server.WaitAssertion(() =>
        {
            var nodes = server.System<NodeContainerSystem>();
            var inlets = new List<PipeNode>();
            var outlets = new List<PipeNode>();

            void Find(List<PipeNode> list, string name)
            {
                Assert.That(nodes.TryGetNode(device, name, out PipeNode? node), $"{proto} has no {name}.");
                list.Add(node!);
            }

            if (entMan.TryGetComponent<ApcPowerReceiverComponent>(device, out var receiver))
                receiver.Powered = true;

            if (entMan.TryGetComponent<GasPressurePumpComponent>(device, out var pump))
            {
                pump.Enabled = true;
                pump.TargetPressure = limit;
                Find(inlets, pump.InletName);
                Find(outlets, pump.OutletName);
            }
            else if (entMan.TryGetComponent<GasVolumePumpComponent>(device, out var volumePump))
            {
                volumePump.Enabled = true;
                Find(inlets, volumePump.InletName);
                Find(outlets, volumePump.OutletName);
            }
            else if (entMan.TryGetComponent<GasMixerComponent>(device, out var mixer))
            {
                Find(inlets, mixer.InletOneName);
                Find(inlets, mixer.InletTwoName);
                Find(outlets, mixer.OutletName);
            }
            else if (entMan.TryGetComponent<GasFilterComponent>(device, out var filter))
            {
                filter.Enabled = true;
                filter.TransferRate = filter.MaxTransferRate;
                filter.FilterGases = new HashSet<Gas> { Gas.Plasma };
                Find(inlets, filter.InletName);
                Find(outlets, filter.FilterName);
                Find(outlets, filter.OutletName);
            }

            foreach (var inlet in inlets)
            {
                Fill(inlet.Air, Gas.Plasma, 0.5f * limit, 1000f);
                inlet.Air.SetMoles(Gas.Nitrogen, inlet.Air.GetMoles(Gas.Plasma));
            }

            foreach (var outlet in outlets)
            {
                Fill(outlet.Air, Gas.Nitrogen, 0.9f * limit, 20f);
            }

            var before = Moles(inlets) + Moles(outlets);
            var startingOutlet = Moles(outlets);
            var ev = new AtmosDeviceUpdateEvent(0.5f, null, null);

            for (var i = 0; i < 20; i++)
            {
                entMan.EventBus.RaiseLocalEvent(device, ref ev);

                foreach (var outlet in outlets)
                {
                    Assert.That(outlet.Air.Pressure, Is.LessThanOrEqualTo(limit * 1.001f),
                        $"{proto} went past its limit on stroke {i}.");
                }
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Moles(outlets), Is.GreaterThan(startingOutlet), $"{proto} moved nothing.");
                Assert.That(Moles(inlets) + Moles(outlets), Is.EqualTo(before).Within(before * 0.0001f),
                    $"{proto} did not conserve gas.");
            }
        });

        await pair.CleanReturnAsync();
    }

    /// <summary>Unsold energy pays in full up to a point, then less and less, but never less for more power.</summary>
    [TestCase(0f, 0f)]
    [TestCase(500_000f, 2_500f)]
    [TestCase(1_000_000f, 5_000f)]
    [TestCase(4_000_000f, 10_000f)]
    [TestCase(10_000_000f, 15_811f)]
    public void PassiveEnergyIncomeFallsOff(float watts, float credits)
    {
        Assert.That(BsEnergySettings.GetPassiveIncomePerMinute(watts), Is.EqualTo(credits).Within(1f));
    }

    private static void Fill(GasMixture air, Gas gas, float pressure, float temperature)
    {
        air.Clear();
        air.Temperature = temperature;
        air.SetMoles(gas, pressure * air.Volume / (Atmospherics.R * temperature));
    }

    private static float Moles(List<PipeNode> nodes)
    {
        var moles = 0f;

        foreach (var node in nodes)
        {
            moles += node.Air.TotalMoles;
        }

        return moles;
    }
}
