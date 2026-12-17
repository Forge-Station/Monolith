using Content.Client._WF.Wolfmed.Overlays;
using Content.Shared._Onyx.Wounds;
using Content.Shared.FixedPoint;
using Content.Shared.Mobs;
using Content.Shared.Traits.Assorted;

namespace Content.Client.UserInterface.Systems.DamageOverlays.Overlays;

public sealed partial class DamageOverlay
{
    /// <summary>
    /// True once Wolfmed draws this player's damage view itself: the grey dead screen after death, or, for
    /// a mechanical body, the synthetic diagnostics readout, which replaces the vignette outright (HUD).
    /// </summary>
    private bool WolfmedOwnsScreen()
    {
        if (_playerManager.LocalEntity is { } local &&
            _entityManager.System<WolfmedSyntheticHudOverlaySystem>().OwnsView(local))
            return true;

        return _entityManager.System<WolfmedDyingEffectsSystem>().OwnsDeadScreen;
    }

    /// <summary>Drives the red vignette from Wolfmed pain on wound hosts.</summary>
    private void TryApplyWolfmedPain()
    {
        // Onyx replaces the brute-damage vignette with a pain vignette
        // (ONYX Content.Shared/DamageOverlay/SharedDamageOverlaySystem.cs:93-97). Wolfgate has no shared damage
        // overlay and RT 277 has no [SubscribeLocalEvent], so this reads the networked PainComponent directly -
        // PainSystem.GetPain is a pure read of AutoNetworkedFields. The system is resolved here, not in a
        // constructor: the overlay is built from DamageOverlayUiController.Initialize(), which can run before
        // entity systems exist.
        if (State == MobState.Dead ||
            _playerManager.LocalEntity is not { } local ||
            !_entityManager.TryGetComponent(local, out PainComponent? pain) ||
            pain.SoftPainCap <= FixedPoint2.Zero)
            return;

        if (_entityManager.HasComponent<PainNumbnessComponent>(local))
        {
            BruteLevel = 0f;
            return;
        }

        var painLevel = FixedPoint2
            .Min(1f, _entityManager.System<PainSystem>().GetPain((local, pain)) / pain.SoftPainCap)
            .Float();

        // Wound hosts use their own pain scale; legacy body damage thresholds do not describe their condition.
        BruteLevel = painLevel < 0.04f ? 0f : MathF.Pow(painLevel, 0.6f);
    }
}
