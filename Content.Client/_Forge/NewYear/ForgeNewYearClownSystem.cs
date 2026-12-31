using Content.Client.Gameplay;
using Content.Shared._Forge.CCVars;
using Content.Shared.Dataset;
using Content.Shared.Random.Helpers;
using Robust.Client.Audio;
using Robust.Client.State;
using Robust.Client.UserInterface;
using Robust.Shared.Audio;
using Robust.Shared.Configuration;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Client._Forge.NewYear;

/// <summary>
/// Sends <see cref="ForgeNewYearClown"/> to every player once a year, when the clock of their own computer reaches
/// 1 January. A player who was away at midnight meets the clown on entering a round later that day.
/// </summary>
public sealed partial class ForgeNewYearClownSystem : EntitySystem
{
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IPrototypeManager _prototype = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private IStateManager _state = default!;
    [Dependency] private IUserInterfaceManager _ui = default!;
    [Dependency] private AudioSystem _audio = default!;

    private static readonly ProtoId<LocalizedDatasetPrototype> Lines = "ForgeNewYearClownLines";
    private static readonly SoundSpecifier Honk = new SoundPathSpecifier("/Audio/Items/bikehorn.ogg");

    private const float CheckInterval = 1f;
    private float _untilCheck;
    private ForgeNewYearClown? _clown;

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);

        if (_clown is { Finished: true })
            RemoveClown();

        _untilCheck -= frameTime;
        if (_untilCheck > 0)
            return;

        _untilCheck = CheckInterval;
        if (_state.CurrentState is not GameplayState)
            return;

        var now = DateTime.Now;
        if (!ForgeNewYearCalendar.ShouldGreet(now, _cfg.GetCVar(ForgeCCVars.NewYearGreeted)))
            return;

        // Saved at once: a crash or a reconnect must not bring the clown back.
        _cfg.SetCVar(ForgeCCVars.NewYearGreeted, now.Year);
        _cfg.SaveToFile();
        ShowClown(now.Year);
    }

    public override void Shutdown()
    {
        base.Shutdown();
        RemoveClown();
    }

    private void RemoveClown()
    {
        _clown?.Orphan();
        _clown = null;
    }

    /// <summary>Shows the clown right away with a random line, whatever the date.</summary>
    public void ShowClown(int year)
    {
        RemoveClown();
        _clown = new ForgeNewYearClown(year, _random.Pick(_prototype.Index(Lines)));
        _ui.PopupRoot.AddChild(_clown);
        _audio.PlayGlobal(Honk, Filter.Local(), false);
    }
}
