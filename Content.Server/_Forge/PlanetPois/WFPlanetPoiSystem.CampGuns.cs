using Content.Server._Mono.FireControl;
using Content.Server._NF.Tools.Components;
using Content.Shared._WF.PlanetPois;

namespace Content.Server._WF.PlanetPois;

public sealed partial class WFPlanetPoiSystem
{
    /// <summary>Welds a camp's ship guns to its deck, so nobody unscrews them and carries them off.</summary>
    private void LockCampGuns(EntityUid ship, WFPlanetCampPrototype camp)
    {
        if (!camp.LockGuns)
            return;

        var guns = EntityQueryEnumerator<FireControllableComponent, TransformComponent>();
        while (guns.MoveNext(out var uid, out _, out var xform))
        {
            if (xform.GridUid != ship)
                continue;

            var tools = EnsureComp<DisableToolUseComponent>(uid);
            tools.Anchoring = true;
            tools.Prying = true;
            tools.Screwing = true;
            tools.Cutting = true;
            tools.Welding = true;
            tools.Slicing = true;
            tools.Sawing = true;
        }
    }
}
