using Content.Shared._CE.ZLevels.Core.Components;
using Content.Shared._Forge.CCVars;
using Content.Shared._Forge.PlanetExpeditions;
using Content.Shared._WF.LandingGuide;
using Content.Shared._WF.Planets;
using Content.Shared.Input;
using Robust.Client.Graphics;
using Robust.Client.Input;
using Robust.Client.Player;
using Robust.Shared.Configuration;
using Robust.Shared.Input;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Client._Forge.PlanetExpeditions;

/// <summary>
/// Pilot's hints for a crew's first flight to a world: how to find it, how to enter orbit, how to descend and land,
/// how to lift off. Each shows once per player (remembered in the client config) when the hull the player stands on
/// first reaches that stage. Also owns the sector globe overlay.
/// </summary>
public sealed class ForgePlanetHintsSystem : EntitySystem
{
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IInputManager _input = default!;
    [Dependency] private IOverlayManager _overlays = default!;
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(1);

    private TimeSpan _nextCheck;
    private ForgePlanetHintWindow? _window;

    [Flags]
    private enum Hint
    {
        Expedition = 1 << 0,
        OrbitZone = 1 << 1,
        InOrbit = 1 << 2,
        Descent = 1 << 3,
        Landed = 1 << 4,
    }

    public override void Initialize()
    {
        base.Initialize();
        _overlays.AddOverlay(new ForgeSectorPlanetOverlay(EntityManager, _proto));
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _overlays.RemoveOverlay<ForgeSectorPlanetOverlay>();
        _window?.Close();
    }

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);

        if (_timing.RealTime < _nextCheck)
            return;

        _nextCheck = _timing.RealTime + CheckInterval;

        if (_window is { IsOpen: true } || !_cfg.GetCVar(ForgeCCVars.PlanetHintsEnabled))
            return;

        if (_player.LocalEntity is not { } player
            || !TryComp(player, out TransformComponent? xform)
            || xform.GridUid is not { } hull
            || xform.MapUid is not { } map)
        {
            return;
        }

        // Walking about on a world's ground is not flying.
        if (hull == map)
            return;

        if (NextHint(hull, map) is not { } next)
            return;

        var seen = (Hint) _cfg.GetCVar(ForgeCCVars.PlanetHintsSeen);
        if ((seen & next.Hint) != 0)
            return;

        _cfg.SetCVar(ForgeCCVars.PlanetHintsSeen, (int) (seen | next.Hint));
        _cfg.SaveToFile();

        _window = new ForgePlanetHintWindow(next.Heading, next.Body);
        _window.OnDisableAll += () =>
        {
            _cfg.SetCVar(ForgeCCVars.PlanetHintsEnabled, false);
            _cfg.SaveToFile();
        };
        _window.OpenCentered();
    }

    /// <summary>The hint for where the hull is now, if there is one for it.</summary>
    private (Hint Hint, string Heading, string Body)? NextHint(EntityUid hull, EntityUid map)
    {
        var descend = Key(ContentKeyFunctions.ShuttleDescend);
        var ascend = Key(ContentKeyFunctions.ShuttleAscend);

        // On a world's layers.
        if (TryComp<WFOrbitLayerComponent>(map, out var orbit))
        {
            var world = BodyName(orbit.Planet);
            return (Hint.InOrbit,
                Loc.GetString("forge-planet-hint-orbit-heading", ("world", world)),
                Loc.GetString("forge-planet-hint-orbit-body", ("descend", descend)));
        }

        if (HasComp<CEZTransitMapComponent>(map)
            || HasComp<WFPlanetLayerComponent>(map) && !HasComp<CEZGroundLayerComponent>(map)
               && !(TryComp<CEZMapComponent>(map, out var zMap) && zMap.Depth == 0))
        {
            return (Hint.Descent,
                Loc.GetString("forge-planet-hint-descent-heading"),
                Loc.GetString("forge-planet-hint-descent-body",
                    ("descend", descend),
                    ("ascend", ascend),
                    ("guide", Key(WFLandingGuideKeys.WFToggleLandingGuide))));
        }

        if (HasComp<WFPlanetLayerComponent>(map))
        {
            return (Hint.Landed,
                Loc.GetString("forge-planet-hint-landed-heading"),
                Loc.GetString("forge-planet-hint-landed-body", ("ascend", ascend)));
        }

        // In the sector: inside a world's orbit zone, or bound for one.
        var hullPos = _transform.GetWorldPosition(hull);
        var bodies = AllEntityQuery<WFSectorPlanetComponent, TransformComponent>();
        while (bodies.MoveNext(out var body, out var sector, out var bodyXform))
        {
            if (bodyXform.MapUid != map || sector.Surface is not { } surfaceId
                || !_proto.TryIndex(surfaceId, out WFPlanetSurfacePrototype? surface))
            {
                continue;
            }

            if ((_transform.GetWorldPosition(bodyXform) - hullPos).Length() > surface.OrbitRange)
                continue;

            return (Hint.OrbitZone,
                Loc.GetString("forge-planet-hint-zone-heading", ("world", Name(body))),
                Loc.GetString("forge-planet-hint-zone-body"));
        }

        if (TryComp<ForgeExpeditionTargetComponent>(hull, out var target))
        {
            return (Hint.Expedition,
                Loc.GetString("forge-planet-hint-expedition-heading", ("world", target.World)),
                Loc.GetString("forge-planet-hint-expedition-body", ("world", target.World)));
        }

        return null;
    }

    private string BodyName(NetEntity? body)
    {
        return TryGetEntity(body, out var uid) ? Name(uid.Value) : Loc.GetString("forge-planet-hint-unknown-world");
    }

    /// <summary>
    /// The key as printed on a Latin keyboard ("R", "Shift+F"). The engine's own string follows the active layout,
    /// which on a Russian one turns R into "К".
    /// </summary>
    private string Key(BoundKeyFunction function)
    {
        if (!_input.TryGetKeyBinding(function, out var binding))
            return _input.GetKeyFunctionButtonString(function);

        var name = KeyName(binding.BaseKey);
        foreach (var mod in new[] { binding.Mod3, binding.Mod2, binding.Mod1 })
        {
            if (mod != Keyboard.Key.Unknown)
                name = KeyName(mod) + "+" + name;
        }

        return name;
    }

    private static string KeyName(Keyboard.Key key)
    {
        return key switch
        {
            Keyboard.Key.Control => "Ctrl",
            Keyboard.Key.Num0 or Keyboard.Key.Num1 or Keyboard.Key.Num2 or Keyboard.Key.Num3 or Keyboard.Key.Num4
                or Keyboard.Key.Num5 or Keyboard.Key.Num6 or Keyboard.Key.Num7 or Keyboard.Key.Num8
                or Keyboard.Key.Num9 => ((int) key - (int) Keyboard.Key.Num0).ToString(),
            _ => key.ToString(),
        };
    }
}
