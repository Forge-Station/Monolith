using Content.Server.DeviceLinking.Systems;
using Content.Server.Explosion.Components;
using Content.Shared.DeviceLinking.Events;
using Content.Shared.DeviceLinking.Payloads;

namespace Content.Server.Explosion.EntitySystems
{
    public sealed partial class TriggerSystem
    {
        [Dependency] private DeviceLinkSystem _signalSystem = default!;
        private void InitializeSignal()
        {
            SubscribeLocalEvent<TriggerOnSignalComponent,SignalReceivedEvent>(OnSignalReceived);
            SubscribeLocalEvent<TriggerOnSignalComponent, SignalReceivedEvent<LogicStatePayload>>(OnTriggerLogicSignalReceived);
            SubscribeLocalEvent<TriggerOnSignalComponent,ComponentInit>(OnInit);

            SubscribeLocalEvent<TimerStartOnSignalComponent,SignalReceivedEvent>(OnTimerSignalReceived);
            SubscribeLocalEvent<TimerStartOnSignalComponent, SignalReceivedEvent<LogicStatePayload>>(OnTimerLogicSignalReceived);
            SubscribeLocalEvent<TimerStartOnSignalComponent,ComponentInit>(OnTimerSignalInit);
        }

        private void OnSignalReceived(EntityUid uid, TriggerOnSignalComponent component, ref SignalReceivedEvent args)
        {
            if (args.Port != component.Port)
                return;

            Trigger(uid, args.Trigger);
        }

        private void OnTriggerLogicSignalReceived(EntityUid uid, TriggerOnSignalComponent component, ref SignalReceivedEvent<LogicStatePayload> args)
        {
            SignalReceivedEvent ev = args;
            OnSignalReceived(uid, component, ref ev);
        }

        private void OnInit(EntityUid uid, TriggerOnSignalComponent component, ComponentInit args)
        {
            _signalSystem.EnsureSinkPorts(uid, component.Port);
        }

        private void OnTimerSignalReceived(EntityUid uid, TimerStartOnSignalComponent component, ref SignalReceivedEvent args)
        {
            if (args.Port != component.Port)
                return;

            StartTimer(uid, args.Trigger);
        }

        private void OnTimerLogicSignalReceived(EntityUid uid, TimerStartOnSignalComponent component, ref SignalReceivedEvent<LogicStatePayload> args)
        {
            SignalReceivedEvent ev = args;
            OnTimerSignalReceived(uid, component, ref ev);
        }

        private void OnTimerSignalInit(EntityUid uid, TimerStartOnSignalComponent component, ComponentInit args)
        {
            _signalSystem.EnsureSinkPorts(uid, component.Port);
        }
    }
}
