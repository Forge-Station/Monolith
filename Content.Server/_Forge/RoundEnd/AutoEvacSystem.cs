using Content.Server.GameTicking.Rules;
using Content.Server.GameTicking.Rules.Components;
using Content.Server.RoundEnd;
using Content.Shared.GameTicking;
using Content.Shared.GameTicking.Components;
using Robust.Shared.Timing;

namespace Content.Server._Forge.RoundEnd;

/// <summary>
/// Lets admins hold off everything that ends a shift by the clock, so a round can go on past its usual length:
/// the evacuation auto-call of <see cref="RoundEndSystem"/> and the MaxTimeRestart game rule. Evacuation called by
/// hand, votes and game modes that end by their own goals still work. The hold lasts until the next round.
/// </summary>
public sealed partial class AutoEvacSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private MaxTimeRestartRuleSystem _maxTime = default!;
    [Dependency] private RoundEndSystem _roundEnd = default!;

    private TimeSpan _heldAt;

    /// <summary>Whether the shift is kept from ending by the clock.</summary>
    public bool Held { get; private set; }

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ => Held = false);
    }

    /// <summary>Holds the automatic end of the shift or lets it go on. False when nothing changed.</summary>
    public bool SetHeld(bool held)
    {
        if (Held == held)
            return false;

        Held = held;
        if (held)
            _heldAt = _timing.CurTime;
        else
            // The auto-call clock stood still meanwhile, or releasing a long hold would call the shuttle that instant.
            _roundEnd.AutoCallStartTime += _timing.CurTime - _heldAt;

        var query = EntityQueryEnumerator<MaxTimeRestartRuleComponent, ActiveGameRuleComponent>();
        while (query.MoveNext(out _, out var rule, out _))
        {
            if (held)
                _maxTime.StopTimer(rule);
            else
                _maxTime.RestartTimer(rule);
        }

        return true;
    }
}
