using System.Numerics;
using Content.Client._FarHorizons.StarSystem;
using Content.Client.Parallax;
using Content.Shared._FarHorizons.StarSystem;
using Content.Shared._FarHorizons.StarSystem.Helpers;
using Content.Shared._WF.Planets;
using Robust.Client.Graphics;
using Robust.Shared.Enums;
using Robust.Shared.Prototypes;

namespace Content.Client._Forge.PlanetExpeditions;

/// <summary>
/// In open space, a landable world the eye is closing on is drawn as a distant globe in its direction: small and at
/// the edge of the view from far out, swelling and sliding in behind the ship as the ship reaches its orbit zone.
/// The globe is the world's own shader (palette, atmosphere, clouds), the same the sector draws.
/// </summary>
public sealed class ForgeSectorPlanetOverlay : Robust.Client.Graphics.Overlay
{
    private readonly IEntityManager _entMan;
    private readonly IPrototypeManager _proto;
    private readonly SharedTransformSystem _transform;
    private readonly PlanetOverlay _planets;

    /// <summary>Beyond this many orbit ranges a world is not drawn at all.</summary>
    private const float VisibleRanges = 4.5f;

    /// <summary>The globe's radius at the orbit zone's edge, in viewport diagonals.</summary>
    private const float EdgeRadius = 0.32f;

    /// <summary>The globe's radius right over the world, in viewport diagonals.</summary>
    private const float OverheadRadius = 0.9f;

    /// <summary>The globe's radius at the farthest it is drawn, in viewport diagonals.</summary>
    private const float FarRadius = 0.04f;

    private readonly Dictionary<EntityUid, (Planet Planet, ShaderInstance Shader)> _shaders = new();
    private readonly List<(EntityUid Body, float Distance)> _visible = new();
    private object? _builtFrom;

    public override OverlaySpace Space => OverlaySpace.WorldSpaceBelowWorld;

    public ForgeSectorPlanetOverlay(IEntityManager entMan, IPrototypeManager proto)
    {
        // Over the sector's own tiny planets, under the world.
        ZIndex = ParallaxSystem.ParallaxZIndex + 2;
        _entMan = entMan;
        _proto = proto;
        _transform = entMan.System<SharedTransformSystem>();
        _planets = new PlanetOverlay(entMan, proto);
    }

    protected override bool BeforeDraw(in OverlayDrawArgs args)
    {
        _visible.Clear();

        if (!_entMan.TryGetComponent<StarSystemMapComponent>(args.MapUid, out var system) || system.StarSystem is not { } stars)
            return false;

        if (!ReferenceEquals(_builtFrom, stars))
        {
            _shaders.Clear();
            _builtFrom = stars;
        }

        var eye = args.Viewport.Eye?.Position.Position ?? args.WorldAABB.Center;
        var query = _entMan.AllEntityQueryEnumerator<WFSectorPlanetComponent, TransformComponent>();
        while (query.MoveNext(out var body, out var sector, out var xform))
        {
            if (xform.MapUid != args.MapUid || sector.Surface is not { } surfaceId
                || !_proto.TryIndex(surfaceId, out WFPlanetSurfacePrototype? surface))
            {
                continue;
            }

            var distance = (_transform.GetWorldPosition(xform) - eye).Length();
            if (distance > surface.OrbitRange * VisibleRanges)
                continue;

            if (!_shaders.ContainsKey(body) && Build(body, xform, stars) is { } built)
                _shaders[body] = built;

            if (_shaders.ContainsKey(body))
                _visible.Add((body, distance));
        }

        // Farthest first, so the nearest world is on top.
        _visible.Sort((a, b) => b.Distance.CompareTo(a.Distance));
        return _visible.Count > 0;
    }

    protected override void Draw(in OverlayDrawArgs args)
    {
        var handle = args.WorldHandle;
        var bounds = args.WorldAABB;
        var eye = args.Viewport.Eye?.Position.Position ?? bounds.Center;
        var diagonal = bounds.Size.Length();
        var halfDiagonal = diagonal / 2f;

        foreach (var (body, distance) in _visible)
        {
            var (planet, shader) = _shaders[body];
            var sector = _entMan.GetComponent<WFSectorPlanetComponent>(body);
            if (sector.Surface is not { } surfaceId || !_proto.TryIndex(surfaceId, out WFPlanetSurfacePrototype? surface))
                continue;

            var range = surface.OrbitRange;
            var toward = _transform.GetWorldPosition(body) - eye;
            var direction = distance > 0.01f ? toward / distance : Vector2.UnitY;

            // 0 at the farthest it is drawn, 1 at the zone's edge, 2 right over the world.
            var closeness = distance >= range
                ? 1f - (distance - range) / (range * (VisibleRanges - 1f))
                : 1f + (range - distance) / range;
            closeness = Math.Clamp(closeness, 0f, 2f);

            float radius;
            if (closeness <= 1f)
            {
                // Closing at constant speed reads as exponential growth.
                radius = FarRadius * MathF.Pow(EdgeRadius / FarRadius, closeness * closeness);
            }
            else
            {
                var inside = closeness - 1f;
                radius = EdgeRadius + (OverheadRadius - EdgeRadius) * inside * inside;
            }

            radius *= diagonal;

            // Out by the edge of the view from far off; sliding in behind the ship over the world.
            var reach = closeness <= 1f
                ? halfDiagonal * (1.05f - 0.35f * closeness)
                : halfDiagonal * 0.7f * (2f - closeness);
            var offset = direction * reach;

            shader.SetParameter("planetRadius", MathF.Max(radius, planet.Radius));
            shader.SetParameter("parallaxCenter", planet.Position);
            shader.SetParameter("viewportMin", planet.Position - offset - bounds.Size / 2f);
            shader.SetParameter("viewportSize", bounds.Size);
            handle.UseShader(shader);
            handle.DrawRect(bounds, Color.White);
        }

        handle.UseShader(null);
    }

    private (Planet, ShaderInstance)? Build(EntityUid body, TransformComponent xform, PlanetarySystem stars)
    {
        Planet? match = null;
        foreach (var planet in stars.Planets)
        {
            if ((planet.Position - xform.LocalPosition).LengthSquared() < 1f)
                match = planet;
        }

        if (match == null || _planets.SetupPlanetShader(match, stars.Star) is not { } shader)
            return null;

        return (match, shader);
    }
}
