using Content.Server.Atmos.Piping.Binary.Components;
using Content.Server.DeviceLinking.Systems;
using Content.Shared.Atmos.Piping.Binary.Components;
using Content.Shared.DeviceLinking;
using Content.Shared.DeviceLinking.Events;
using Content.Shared.DeviceLinking.Payloads;
using Content.Shared.DeviceLinking.Systems;

namespace Content.Server.Atmos.Piping.Binary.EntitySystems;

public sealed partial class SignalControlledValveSystem : EntitySystem
{
    [Dependency] private DeviceLinkSystem _signal = default!;
    [Dependency] private GasValveSystem _valve = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<SignalControlledValveComponent, ComponentInit>(OnInit);
        SubscribeLocalEvent<SignalControlledValveComponent, SignalReceivedEvent>(OnSignalReceived);
        SubscribeLocalEvent<SignalControlledValveComponent, SignalReceivedEvent<LogicStatePayload>>(OnLogicSignalReceived);
    }

    private void OnInit(EntityUid uid, SignalControlledValveComponent comp, ComponentInit args)
    {
        _signal.EnsureSinkPorts(uid, comp.OpenPort, comp.ClosePort, comp.TogglePort);
    }

    private void OnSignalReceived(EntityUid uid, SignalControlledValveComponent comp, ref SignalReceivedEvent args)
    {
        if (!TryComp<GasValveComponent>(uid, out var valve))
            return;

        if (args.Port == comp.OpenPort)
        {
            _valve.Set(uid, valve, true);
        }
        else if (args.Port == comp.ClosePort)
        {
            _valve.Set(uid, valve, false);
        }
        else if (args.Port == comp.TogglePort)
        {
            _valve.Toggle(uid, valve);
        }
    }

    private void OnLogicSignalReceived(EntityUid uid, SignalControlledValveComponent comp, ref SignalReceivedEvent<LogicStatePayload> args)
    {
        if (!TryComp<GasValveComponent>(uid, out var valve))
            return;

        var state = args.Data.State;
        if (args.Port == comp.OpenPort)
        {
            if (state == SignalState.Low)
                return;

            _valve.Set(uid, valve, true);
        }
        else if (args.Port == comp.ClosePort)
        {
            if (state == SignalState.Low)
                return;

            _valve.Set(uid, valve, false);
        }
        else if (args.Port == comp.TogglePort)
        {
            if (state != SignalState.Low)
                _valve.Toggle(uid, valve);
        }
    }
}
