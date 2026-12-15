using Content.IntegrationTests.Utility;
using Content.Shared.DeviceLinking.Components;
using Content.Shared.DeviceLinking.Systems;
using Content.Shared.Singularity.Components;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests.DeviceLinking;

public sealed class DeviceLinkingTest
{
    private const string PortTesterProtoId = "DeviceLinkingSinkPortTester";

    private const string PortOutputName = "Output";
    private const string PortOnName = "On";
    private const string PortPressedName = "Pressed";
    private const string PortInputAName = "InputA";

    [TestPrototypes]
    private const string Prototypes = $@"
- type: entity
  id: {PortTesterProtoId}
  components:
  - type: DeviceLinkSource
    ports:
    - {PortOutputName}
";

    private static string[] _entitiesWithDeviceLinkSink = GameDataScrounger.EntitiesWithComponent("DeviceLinkSink");

    [Test]
    [TestOf(typeof(DeviceLinkSinkComponent))]
    [TestCaseSource(nameof(_entitiesWithDeviceLinkSink))]
    [Description("Ensures all devices that can sink signals will not cause exceptions when signaled.")]
    public async Task DeviceLinkSinkAllPortsTest(string protoKey)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var protoMan = server.ProtoMan;
        var compFact = server.ResolveDependency<IComponentFactory>();
        var mapMan = server.System<SharedMapSystem>();
        var mapSys = server.System<SharedMapSystem>();
        var deviceLinkSys = server.System<DeviceLinkSystem>();

        await server.WaitAssertion(() =>
        {
            using (Assert.EnterMultipleScope())
            {
                var proto = protoMan.Index(protoKey);
                Assert.That(proto.TryGetComponent<DeviceLinkSinkComponent>(out var protoSinkComp, compFact));

                foreach (var port in protoSinkComp!.Ports)
                {
                    // Create a map for each entity/port combo so they can't interfere
                    mapSys.CreateMap(out var mapId);
                    var grid = mapMan.CreateGridEntity(mapId);
                    mapSys.SetTile(grid.Owner, grid.Comp, Vector2i.Zero, new Tile(1));
                    var coord = new EntityCoordinates(grid.Owner, 0, 0);

                    // Spawn the sink entity
                    var sinkEnt = server.EntMan.SpawnEntity(proto.ID, coord);
                    // Get the actual sink component, since the one we got from the prototype isn't initialized.
                    var sinkComp = server.EntMan.GetComponent<DeviceLinkSinkComponent>(sinkEnt);

                    // Spawn the tester
                    var sourceEnt = server.EntMan.SpawnEntity(PortTesterProtoId, coord);
                    var sourceComp = server.EntMan.GetComponent<DeviceLinkSourceComponent>(sourceEnt);

                    // Create a link from the tester's output to the target port on the sink
                    deviceLinkSys.SaveLinks(null,
                        (sourceEnt, sourceComp),
                        (sinkEnt, sinkComp),
                        [(PortOutputName, port.Id)]);

                    // Send a signal to the port
                    Assert.DoesNotThrow(() => { deviceLinkSys.InvokePort((sourceEnt, sourceComp), PortOutputName); },
                        $"Exception thrown while triggering port {port.Id} of the sink device.");

                    mapSys.DeleteMap(mapId);
                }
            }
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    [Description("Logic gate typed Output signals must level-control an emitter; signaller momentary pulses must propagate.")]
    public async Task LogicGateTypedSignalEmitterTest()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var mapSys = server.System<SharedMapSystem>();
        var deviceLinkSys = server.System<DeviceLinkSystem>();

        MapId mapId = default;
        EntityUid gate = default;
        EntityUid emitter = default;
        EntityUid signaller = default;

        await server.WaitAssertion(() =>
        {
            mapSys.CreateMap(out mapId);
            var grid = mapSys.CreateGridEntity(mapId);
            mapSys.SetTile(grid.Owner, grid.Comp, Vector2i.Zero, new Tile(1));
            var coord = new EntityCoordinates(grid.Owner, 0, 0);

            gate = entMan.SpawnEntity("LogicGateOr", coord);
            emitter = entMan.SpawnEntity("Emitter", coord);
            signaller = entMan.SpawnEntity("RemoteSignaller", coord);

            var gateSource = entMan.GetComponent<DeviceLinkSourceComponent>(gate);
            var emitterSink = entMan.GetComponent<DeviceLinkSinkComponent>(emitter);

            deviceLinkSys.SaveLinks(null,
                (gate, gateSource),
                (emitter, emitterSink),
                [(PortOutputName, PortOnName)]);

            Assert.That(entMan.GetComponent<EmitterComponent>(emitter).IsOn, Is.False,
                "Emitter must remain off when a new link replays low logic output.");
        });

        await server.WaitRunTicks(2);

        await server.WaitAssertion(() =>
        {
            var gateSource = entMan.GetComponent<DeviceLinkSourceComponent>(gate);

            deviceLinkSys.SendSignal((gate, gateSource), PortOutputName, true);
            Assert.That(entMan.GetComponent<EmitterComponent>(emitter).IsOn, Is.True,
                "High logic output should turn the emitter on.");

            deviceLinkSys.SendSignal((gate, gateSource), PortOutputName, false);
            Assert.That(entMan.GetComponent<EmitterComponent>(emitter).IsOn, Is.False,
                "Low logic output should turn the emitter off.");
        });

        await server.WaitAssertion(() =>
        {
            var gateSink = entMan.GetComponent<DeviceLinkSinkComponent>(gate);
            var signallerSource = entMan.GetComponent<DeviceLinkSourceComponent>(signaller);

            deviceLinkSys.SaveLinks(null,
                (signaller, signallerSource),
                (gate, gateSink),
                [(PortPressedName, PortInputAName)]);
        });

        await server.WaitAssertion(() =>
        {
            var signallerSource = entMan.GetComponent<DeviceLinkSourceComponent>(signaller);

            deviceLinkSys.InvokePort((signaller, signallerSource), PortPressedName);
            Assert.That(entMan.GetComponent<EmitterComponent>(emitter).IsOn, Is.True,
                "Signaller pulse into an OR gate should briefly enable the emitter.");
        });

        await server.WaitRunTicks(2);

        await server.WaitAssertion(() =>
        {
            Assert.That(entMan.GetComponent<EmitterComponent>(emitter).IsOn, Is.False,
                "After the momentary input expires, the OR output should disable the emitter.");
            mapSys.DeleteMap(mapId);
        });

        await pair.CleanReturnAsync();
    }
}
