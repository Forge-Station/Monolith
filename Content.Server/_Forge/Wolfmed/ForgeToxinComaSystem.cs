using Content.Server._WF.Wolfmed.Life;
using Content.Shared._Forge.CCVars;
using Content.Shared._WF.Wolfmed.Consciousness;
using Robust.Shared.Configuration;
using Robust.Shared.Timing;

namespace Content.Server._Forge.Wolfmed;

/// <summary>
/// A long toxic coma counts as dying: after forge.wolfmed.toxin_coma_dying_seconds unconscious from poison the player
/// is offered Succumb, the way a stopped heart offers it, instead of lying there for an hour.
/// </summary>
public sealed class ForgeToxinComaSystem : EntitySystem
{
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private WolfmedDyingActionsSystem _dying = default!;

    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);
    private TimeSpan _next;

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        if (now < _next)
            return;
        _next = now + Interval;

        var seconds = _config.GetCVar(ForgeCCVars.ToxinComaDyingSeconds);
        var query = EntityQueryEnumerator<WolfmedConsciousnessComponent>();
        while (query.MoveNext(out var uid, out var consciousness))
        {
            var inComa = seconds > 0f &&
                         consciousness.State == WolfmedConsciousness.Unconscious &&
                         consciousness.Cause == WolfmedCause.Toxin;

            if (!inComa)
            {
                if (RemComp<ForgeToxinComaComponent>(uid))
                    _dying.Revoke(uid);
                continue;
            }

            var coma = EnsureComp<ForgeToxinComaComponent>(uid);
            if (coma.Since == TimeSpan.Zero)
                coma.Since = now;

            if (!coma.Dying && now - coma.Since >= TimeSpan.FromSeconds(seconds))
                coma.Dying = true;

            if (coma.Dying && !HasComp<WolfmedDyingActionsComponent>(uid))
                _dying.Grant(uid);
        }
    }

    /// <summary>Whether this body's toxic coma has lasted long enough to count as dying.</summary>
    public bool IsToxinDying(EntityUid body) =>
        TryComp(body, out ForgeToxinComaComponent? coma) && coma.Dying;
}

/// <summary>A body in a toxic coma: since when, and whether it has lasted long enough to count as dying.</summary>
[RegisterComponent, Access(typeof(ForgeToxinComaSystem))]
public sealed partial class ForgeToxinComaComponent : Component
{
    [ViewVariables]
    public TimeSpan Since;

    [ViewVariables]
    public bool Dying;
}
