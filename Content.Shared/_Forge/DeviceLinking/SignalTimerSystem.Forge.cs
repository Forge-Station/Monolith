using Content.Shared.DeviceLinking.Components;
using Content.Shared.TextScreen;

namespace Content.Shared.DeviceLinking.Systems;

public sealed partial class SignalTimerSystem
{
    /// <summary>Sets how long the timer runs, up to its own limit, and what its screen says when it is idle.</summary>
    public void Configure(Entity<SignalTimerComponent> ent, TimeSpan delay, string label)
    {
        ent.Comp.Delay = delay < ent.Comp.MaxDuration ? delay : ent.Comp.MaxDuration;
        ent.Comp.Label = label[..Math.Min(ent.Comp.MaxLength, label.Length)];
        DirtyField(ent.AsNullable(), nameof(SignalTimerComponent.Delay));
        DirtyField(ent.AsNullable(), nameof(SignalTimerComponent.Label));

        if (_appearanceQuery.TryComp(ent, out var appearance))
            _appearance.SetData(ent, TextScreenVisuals.DefaultText, ent.Comp.Label, appearance);
    }

    public bool IsRunning(EntityUid uid)
    {
        return _activeTimerQuery.HasComp(uid);
    }
}
