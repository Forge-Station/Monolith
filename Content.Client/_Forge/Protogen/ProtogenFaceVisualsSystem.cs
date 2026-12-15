using Content.Client._WF.CustomMarkings;
using Content.Shared._Forge.Protogen;
using Content.Shared._WF.CustomMarkings;
using Content.Shared.Humanoid;
using Robust.Client.GameObjects;
using Robust.Shared.Timing;

namespace Content.Client._Forge.Protogen;

/// <summary>
/// Lights up a Protogen's LED face and body lights and tints them with the face mood. The layers are found by the
/// rsi they come from (the LED shapes), so every frame's face and lights are covered without touching the markings.
/// </summary>
public sealed class ProtogenFaceVisualsSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SpriteSystem _sprite = default!;

    private const string LedMarker = "led_shapes";
    private const string FaceMarker = "led_shapes_face";
    private const string Unshaded = "unshaded";

    private static readonly TimeSpan Step = TimeSpan.FromMilliseconds(80);
    private const double BlinkEveryMs = 4500;
    private const double BlinkLengthMs = 130;

    private sealed class LayerMemory
    {
        public Color Base;
        public Color Applied;
        public bool HiddenByUs;
    }

    // What each layer looked like before the mood touched it, per entity and layer index.
    private readonly Dictionary<(EntityUid, int), LayerMemory> _memory = new();

    private TimeSpan _next;

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        // Cheap, but there is no need to do it every frame.
        var now = _timing.CurTime;
        if (now < _next)
            return;

        _next = now + Step;

        var query = EntityQueryEnumerator<ProtogenFaceComponent, SpriteComponent>();
        while (query.MoveNext(out var uid, out var face, out var sprite))
        {
            Apply(uid, sprite, face, now);
        }
    }

    private void Apply(EntityUid uid, SpriteComponent sprite, ProtogenFaceComponent face, TimeSpan now)
    {
        var state = face.Overheated && face.State != ProtogenFaceState.Off ? ProtogenFaceState.Glitch : face.State;

        // Layers drawn by the face mood: the LED shapes, and the custom marks drawn over the hair or the clothes,
        // which is where a player draws a face of their own.
        var custom = CustomFaceLayers(uid, sprite);

        var index = 0;
        foreach (var iLayer in sprite.AllLayers)
        {
            var i = index++;
            if (iLayer is not SpriteComponent.Layer layer)
                continue;

            var path = layer.ActualRsi?.Path.ToString();
            var isCustom = custom.Contains(i);
            if (!isCustom && (path == null || !path.Contains(LedMarker)))
                continue;

            var isFace = isCustom || path!.Contains(FaceMarker);

            // Glow in the dark.
            if (layer.ShaderPrototype?.Id != Unshaded)
                sprite.LayerSetShader(i, Unshaded);

            // Whatever colour the layer has that we did not set is its own.
            var key = (uid, i);
            if (!_memory.TryGetValue(key, out var memory))
                _memory[key] = memory = new LayerMemory { Base = layer.Color, Applied = layer.Color };
            else if (layer.Color != memory.Applied)
                memory.Base = layer.Color;

            var color = memory.Base;
            var hide = false;

            switch (state)
            {
                case ProtogenFaceState.Happy:
                    color = Color.InterpolateBetween(color, Color.FromHex("#6bff8c"), 0.7f);
                    break;
                case ProtogenFaceState.Sad:
                    color = Color.InterpolateBetween(color, Color.FromHex("#5aa0ff"), 0.7f).WithAlpha(0.7f);
                    break;
                case ProtogenFaceState.Angry:
                    color = Color.InterpolateBetween(color, Color.FromHex("#ff3b3b"), 0.8f);
                    break;
                case ProtogenFaceState.Alert:
                    color = Color.InterpolateBetween(color, Color.FromHex("#ffd23b"), 0.8f);
                    break;
                case ProtogenFaceState.Glitch:
                    // The same few random numbers for a short while, so it flickers rather than buzzes.
                    var slot = (int) (now.TotalMilliseconds / 120);
                    var r = new System.Random(slot * 31 + i);
                    hide = r.NextDouble() < 0.25;
                    color = Color.InterpolateBetween(color, Color.FromHex(r.NextDouble() > 0.5 ? "#ff5a3b" : "#d6e0ff"), 0.6f);
                    break;
                case ProtogenFaceState.Off:
                    hide = true;
                    break;
                default:
                    // An occasional blink of the face, not of the body lights.
                    hide = isFace && now.TotalMilliseconds % BlinkEveryMs < BlinkLengthMs;
                    break;
            }

            if (layer.Color != color)
                layer.Color = color;

            memory.Applied = color;

            // Only undo a hiding we did: the layer may be hidden for its own reasons, such as a helmet.
            if (hide && layer.Visible)
            {
                layer.Visible = false;
                memory.HiddenByUs = true;
            }
            else if (!hide && memory.HiddenByUs)
            {
                layer.Visible = true;
                memory.HiddenByUs = false;
            }
        }
    }

    /// <summary>Indices of the layers drawing the body's custom marks that sit over the hair or the clothes.</summary>
    private HashSet<int> CustomFaceLayers(EntityUid uid, SpriteComponent sprite)
    {
        var result = new HashSet<int>();
        if (!TryComp<HumanoidAppearanceComponent>(uid, out var humanoid))
            return result;

        for (var n = 0; n < humanoid.CustomMarkings.Count; n++)
        {
            var placement = humanoid.CustomMarkings[n].Placement;
            if (placement != CustomMarkingPlacement.Hair && placement != CustomMarkingPlacement.Front)
                continue;

            if (_sprite.LayerMapTryGet((uid, sprite), CustomMarkingSystem.LayerKey(n), out var layer, false))
                result.Add(layer);
        }

        return result;
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _memory.Clear();
    }
}
