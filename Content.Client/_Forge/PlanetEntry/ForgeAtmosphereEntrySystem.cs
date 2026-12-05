using Content.Shared._CE.ZLevels.Core.Components;
using Content.Shared._WF.Planets;
using Content.Shared.Camera;
using Robust.Client.Graphics;
using Robust.Client.Player;
using Robust.Shared.Map.Components;
using Robust.Shared.Random;

namespace Content.Client._Forge.PlanetEntry;

/// <summary>
/// The way down to a world, for the crew of the hull, in phases by height: right under orbit the air burns around
/// the hull (glow, plasma, shaking); lower the hull drops through the world's clouds and haze, tinted by its sky;
/// near the ground the air clears. Everything is read from the networked z-level state.
/// </summary>
public sealed class ForgeAtmosphereEntrySystem : EntitySystem
{
    [Dependency] private IOverlayManager _overlays = default!;
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private SharedCameraRecoilSystem _recoil = default!;

    /// <summary>How fast each phase builds up and dies down, per second.</summary>
    private const float RiseRate = 1.2f;
    private const float FallRate = 0.6f;

    /// <summary>Descent speed, in z-levels per second, at which the phases are at full strength.</summary>
    private const float FullSpeed = 0.6f;

    /// <summary>The weakest the phases get while the hull is still dropping.</summary>
    private const float MinWhileFalling = 0.35f;

    /// <summary>Heat starts below orbit and is gone at this height (fraction of the way from ground to orbit).</summary>
    private const float HeatFloor = 0.55f;

    /// <summary>The cloud band's middle and half-width, as fractions of the height.</summary>
    private const float CloudMiddle = 0.4f;
    private const float CloudHalfWidth = 0.3f;

    /// <summary>The air's tint at the bottom of the sky.</summary>
    private const float MaxHaze = 0.18f;

    private const int MaxLayers = 16;
    private const float ShakeInterval = 0.07f;
    private const float ShakeStrength = 0.12f;

    private float _shakeAccumulator;

    /// <summary>Burning-air phase, 0 to 1, smoothed.</summary>
    public float Heat { get; private set; }

    /// <summary>Cloud phase, 0 to 1, smoothed.</summary>
    public float Cloud { get; private set; }

    /// <summary>The air's tint over the view, 0 to 1, smoothed.</summary>
    public float Haze { get; private set; }

    /// <summary>The colour of this world's sky, from the layer's light.</summary>
    public Color SkyColor { get; private set; } = Color.FromHex("#9fb4c8");

    /// <summary>How fast the hull is falling, 0 to 1, for the animation's pace.</summary>
    public float Rush { get; private set; }

    /// <summary>Seconds the effect has been running, for the overlay's animation.</summary>
    public float Time { get; private set; }

    /// <summary>Back-compat for anything reading one number: the strongest phase.</summary>
    public float Intensity => MathF.Max(Heat, MathF.Max(Cloud, Haze));

    public override void Initialize()
    {
        base.Initialize();
        _overlays.AddOverlay(new ForgeAtmosphereEntryOverlay(this));
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _overlays.RemoveOverlay<ForgeAtmosphereEntryOverlay>();
    }

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);

        Targets(out var heat, out var cloud, out var haze, out var rush);
        Heat = Approach(Heat, heat, frameTime);
        Cloud = Approach(Cloud, cloud, frameTime);
        Haze = Approach(Haze, haze, frameTime);
        Rush = Approach(Rush, rush, frameTime);

        if (Intensity <= 0f)
        {
            Time = 0f;
            _shakeAccumulator = 0f;
            return;
        }

        Time += frameTime * (0.4f + Rush);
        Shake(frameTime);
    }

    private static float Approach(float current, float target, float frameTime)
    {
        return target > current
            ? MathF.Min(target, current + RiseRate * frameTime)
            : MathF.Max(target, current - FallRate * frameTime);
    }

    /// <summary>Small random kicks on the camera while the air burns, lighter in the clouds; scaled by the player's setting.</summary>
    private void Shake(float frameTime)
    {
        var strength = MathF.Max(Heat, Cloud * 0.35f);
        if (_player.LocalEntity is not { } player || strength < 0.1f)
            return;

        _shakeAccumulator += frameTime;
        if (_shakeAccumulator < ShakeInterval)
            return;

        _shakeAccumulator = 0f;
        _recoil.KickCamera(player, _random.NextAngle().ToVec() * ShakeStrength * strength * strength);
    }

    /// <summary>What each phase should be at for the local player's hull right now.</summary>
    private void Targets(out float heat, out float cloud, out float haze, out float rush)
    {
        heat = cloud = haze = rush = 0f;

        if (_player.LocalEntity is not { } player
            || !TryComp(player, out TransformComponent? xform)
            || xform.GridUid is not { } grid
            || xform.MapUid is not { } map
            || grid == map
            || !HasComp<MapGridComponent>(grid)
            || HasComp<WFDetachedTerrainComponent>(grid)
            || !TryComp<CEZPhysicsComponent>(grid, out var zPhysics)
            || !TryGetAltitude(map, zPhysics, out var altitude, out var air))
        {
            return;
        }

        if (TryComp<MapLightComponent>(air, out var light))
            SkyColor = Color.ToSrgb(light.AmbientLightColor);

        // The sky's tint is there while the hull is in the air at all, thickest low down.
        haze = MaxHaze * Math.Clamp(1f - altitude, 0f, 1f);

        var descent = -zPhysics.Velocity;
        if (descent <= 0.01f)
            return;

        rush = Math.Clamp(descent / FullSpeed, 0f, 1f);
        var pace = MathF.Max(MinWhileFalling, rush);

        heat = Math.Clamp((altitude - HeatFloor) / (1f - HeatFloor), 0f, 1f) * pace;
        cloud = Math.Clamp(1f - MathF.Abs(altitude - CloudMiddle) / CloudHalfWidth, 0f, 1f) * pace;
    }

    /// <summary>
    /// The hull's height as a fraction of the way from the ground (0) to the orbit layer (1), and the air layer it is
    /// in or just above. False anywhere that is not a world's air.
    /// </summary>
    private bool TryGetAltitude(EntityUid map, CEZPhysicsComponent zPhysics, out float altitude, out EntityUid air)
    {
        altitude = 0f;
        air = map;

        float local;
        if (TryComp<CEZTransitMapComponent>(map, out var transit))
        {
            if (transit.LowerMap is not { } lower)
                return false;

            air = lower;
            local = Math.Clamp(zPhysics.LocalPosition, 0f, 1f);
        }
        else if (HasComp<WFPlanetLayerComponent>(map)
                 && !HasComp<WFOrbitLayerComponent>(map)
                 && !HasComp<CEZGroundLayerComponent>(map))
        {
            local = 0f;
        }
        else
        {
            return false;
        }

        if (!TryComp<CEZMapComponent>(air, out var layerZ) || layerZ.Depth < 0)
            return false;

        var current = layerZ;
        for (var i = 0; i < MaxLayers; i++)
        {
            if (current.MapAbove is not { } above || !TryComp<CEZMapComponent>(above, out var aboveZ))
                return false;

            if (HasComp<WFOrbitLayerComponent>(above))
            {
                if (aboveZ.Depth <= 0)
                    return false;

                altitude = Math.Clamp((layerZ.Depth + local) / aboveZ.Depth, 0f, 1f);
                return true;
            }

            current = aboveZ;
        }

        return false;
    }
}
