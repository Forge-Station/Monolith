using Content.Client._WF.CustomMarkings;
using Content.Shared._Forge.Protogen;
using Content.Shared._WF.CustomMarkings;
using Content.Shared.Humanoid;
using Robust.Client.GameObjects;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Client._Forge.Protogen;

/// <summary>
/// Lights up a Protogen's LED face and body lights and shows the face mood on them. The layers are found by the
/// rsi they come from (the LED shapes), so every frame's face and lights are covered without touching the markings.
/// In a mood the normal face gives way to the one the player drew for it, or to a stock one.
/// </summary>
public sealed class ProtogenFaceVisualsSystem : EntitySystem
{
    [Dependency] private CustomMarkingSystem _customMarkings = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SpriteSystem _sprite = default!;

    private const string LedMarker = "led_shapes";
    private const string FaceMarker = "led_shapes_face";
    private const string Unshaded = "unshaded";

    /// <summary>The layers drawing a stock mood face and the open mouth.</summary>
    private const string StockFaceLayer = "forge-protogen-stock-face";
    private const string StockMouthLayer = "forge-protogen-stock-mouth";
    private const string StockMouthState = "talk";

    private static readonly TimeSpan Step = TimeSpan.FromMilliseconds(80);
    private const double BlinkEveryMs = 4500;
    private const double BlinkLengthMs = 130;
    private const double MouthMs = 160;

    /// <summary>How long a doll in the character creator shows each of its faces.</summary>
    private const double DollFaceMs = 1800;

    private sealed class LayerMemory
    {
        public Color Base;
        public Color Applied;
        public bool HiddenByUs;
    }

    // What each layer looked like before the mood touched it. Kept by layer and not by index, as adding or removing
    // a layer moves the ones above it.
    private readonly Dictionary<EntityUid, Dictionary<SpriteComponent.Layer, LayerMemory>> _memory = new();

    private TimeSpan _next;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ProtogenFaceComponent, ComponentShutdown>(OnShutdown);
    }

    private void OnShutdown(Entity<ProtogenFaceComponent> ent, ref ComponentShutdown args)
    {
        _memory.Remove(ent);
        if (TerminatingOrDeleted(ent) || !TryComp<SpriteComponent>(ent, out var sprite))
            return;

        _sprite.RemoveLayer((ent, sprite), StockFaceLayer, false);
        _sprite.RemoveLayer((ent, sprite), StockMouthLayer, false);
    }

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

        // The character creator's dolls have no face component. They go through the moods the character has a face for.
        var dolls = EntityQueryEnumerator<HumanoidAppearanceComponent, SpriteComponent>();
        while (dolls.MoveNext(out var uid, out var humanoid, out var sprite))
        {
            if (humanoid.CustomMarkings.Count > 0 && IsClientSide(uid) && !HasComp<ProtogenFaceComponent>(uid))
                ApplyDoll(uid, sprite, humanoid);
        }
    }

    private void ApplyDoll(EntityUid uid, SpriteComponent sprite, HumanoidAppearanceComponent humanoid)
    {
        var faces = MoodFaceLayers(uid, sprite, humanoid);
        if (faces.Count == 0)
            return;

        // Real time: the lobby has no running simulation to count by.
        var turn = (int) (_timing.RealTime.TotalMilliseconds / DollFaceMs % (faces.Count + 1));
        var shown = turn == 0 ? null : faces[turn - 1].Layer;
        foreach (var (_, layer) in faces)
        {
            _sprite.LayerSetVisible(layer, layer == shown);
        }

        var normal = NormalFaceLayers(uid, sprite, humanoid);
        foreach (var iLayer in sprite.AllLayers)
        {
            if (iLayer is SpriteComponent.Layer layer && (normal.Contains(layer) || IsLedFace(layer)))
                _sprite.LayerSetVisible(layer, shown == null);
        }
    }

    private void Apply(EntityUid uid, SpriteComponent sprite, ProtogenFaceComponent face, TimeSpan now)
    {
        var state = face.State;
        if (face.Overheated && state is not (ProtogenFaceState.Off or ProtogenFaceState.Crash))
            state = ProtogenFaceState.Glitch;

        TryComp<HumanoidAppearanceComponent>(uid, out var humanoid);

        // Layers drawn by the face mood: the LED shapes, and the custom marks drawn over the hair or the clothes,
        // which is where a player draws a face of their own.
        var custom = NormalFaceLayers(uid, sprite, humanoid);
        var moods = MoodFaceLayers(uid, sprite, humanoid);

        var talking = now < face.TalkUntil && state is not (ProtogenFaceState.Off or ProtogenFaceState.Crash);
        var mouthOpen = talking && (int) (now.TotalMilliseconds / MouthMs) % 2 == 0;

        // The player's own face for the mood, if there is one.
        var wanted = ProtogenFaces.PlacementOf(state);
        if (state == ProtogenFaceState.Neutral && mouthOpen)
            wanted = CustomMarkingPlacement.FaceTalk;

        SpriteComponent.Layer? drawn = null;
        foreach (var (placement, layer) in moods)
        {
            if (placement == wanted)
                drawn = layer;
        }

        foreach (var (_, layer) in moods)
        {
            _sprite.LayerSetVisible(layer, layer == drawn);
        }

        // Otherwise a stock one, coloured like the LED face it stands in for. A face the player drew for normal is
        // only tinted, as the stock ones would not match it; the error screen covers any face.
        var led = FindLedFace(uid, sprite);
        var crashed = state == ProtogenFaceState.Crash;
        var stock = drawn == null && (crashed ? led != null || custom.Count > 0 : led != null && custom.Count == 0);
        var stockState = stock && state is not (ProtogenFaceState.Neutral or ProtogenFaceState.Off)
            ? state.ToString().ToLowerInvariant()
            : null;
        var stockMouth = stock && !crashed && mouthOpen;

        var replaced = drawn != null || stockState != null;
        var ledColor = Color.White;

        if (!_memory.TryGetValue(uid, out var memories))
            _memory[uid] = memories = new Dictionary<SpriteComponent.Layer, LayerMemory>();

        var index = 0;
        foreach (var iLayer in sprite.AllLayers)
        {
            var i = index++;
            if (iLayer is not SpriteComponent.Layer layer)
                continue;

            if (layer == drawn && layer.ShaderPrototype?.Id != Unshaded)
                sprite.LayerSetShader(i, Unshaded);

            var isCustom = custom.Contains(layer);
            var isLedFace = IsLedFace(layer);
            if (!isCustom && !isLedFace && !HasPath(layer, LedMarker))
                continue;

            var isFace = isCustom || isLedFace;

            // Glow in the dark.
            if (layer.ShaderPrototype?.Id != Unshaded)
                sprite.LayerSetShader(i, Unshaded);

            // Whatever colour the layer has that we did not set is its own.
            if (!memories.TryGetValue(layer, out var memory))
                memories[layer] = memory = new LayerMemory { Base = layer.Color, Applied = layer.Color };
            else if (layer.Color != memory.Applied)
                memory.Base = layer.Color;

            if (isLedFace)
                ledColor = memory.Base;

            var color = Tint(memory.Base, state, now, i, out var hide);

            // An occasional blink of the face, not of the body lights.
            if (state == ProtogenFaceState.Neutral)
                hide = isFace && !talking && now.TotalMilliseconds % BlinkEveryMs < BlinkLengthMs;

            // A face of the player's own has no mouth we know of, so it flickers along with the words.
            if (isCustom && mouthOpen)
                color = color.WithAlpha(color.A * 0.6f);

            if (isFace && replaced)
                hide = true;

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

        // Layers go when the markings are rebuilt; don't hold on to them.
        if (memories.Count > index)
            memories.Clear();

        var stockColor = crashed ? Color.White : Tint(ledColor, state, now, 0, out _);
        ShowStock((uid, sprite), StockFaceLayer, stockState, stockColor, face.Faces);
        ShowStock((uid, sprite), StockMouthLayer, stockMouth ? StockMouthState : null, stockColor, face.Faces);
    }

    private static Color Tint(Color color, ProtogenFaceState state, TimeSpan now, int seed, out bool hide)
    {
        hide = false;
        switch (state)
        {
            case ProtogenFaceState.Happy:
                return Color.InterpolateBetween(color, Color.FromHex("#6bff8c"), 0.7f);
            case ProtogenFaceState.Sad:
                return Color.InterpolateBetween(color, Color.FromHex("#5aa0ff"), 0.7f).WithAlpha(0.7f);
            case ProtogenFaceState.Angry:
                return Color.InterpolateBetween(color, Color.FromHex("#ff3b3b"), 0.8f);
            case ProtogenFaceState.Alert:
                return Color.InterpolateBetween(color, Color.FromHex("#ffd23b"), 0.8f);
            case ProtogenFaceState.Love:
                return Color.InterpolateBetween(color, Color.FromHex("#ff7ad1"), 0.8f);
            case ProtogenFaceState.Glitch:
            case ProtogenFaceState.Crash:
                // The same few random numbers for a short while, so it flickers rather than buzzes.
                var slot = (int) (now.TotalMilliseconds / 120);
                var r = new System.Random(slot * 31 + seed);
                hide = r.NextDouble() < 0.25;
                var other = state == ProtogenFaceState.Crash ? "#1846dc" : "#ff5a3b";
                return Color.InterpolateBetween(color, Color.FromHex(r.NextDouble() > 0.5 ? other : "#d6e0ff"), 0.6f);
            case ProtogenFaceState.Off:
                hide = true;
                return color;
            default:
                return color;
        }
    }

    /// <summary>Shows a stock face or mouth on its own layer, which is only added once there is something to show.</summary>
    private void ShowStock(Entity<SpriteComponent?> sprite, string key, string? state, Color color, ResPath faces)
    {
        if (!_sprite.LayerMapTryGet(sprite, key, out var layer, false))
        {
            if (state == null)
                return;

            layer = _sprite.AddRsiLayer(sprite, state, faces,
                _customMarkings.GetLayerIndex(sprite, CustomMarkingPlacement.FaceHappy));
            _sprite.LayerMapSet(sprite, key, layer);
            sprite.Comp!.LayerSetShader(layer, Unshaded);
        }

        _sprite.LayerSetVisible(sprite, layer, state != null);
        if (state == null)
            return;

        _sprite.LayerSetRsiState(sprite, layer, state);
        _sprite.LayerSetColor(sprite, layer, color);
    }

    private static bool HasPath(SpriteComponent.Layer layer, string marker)
    {
        return layer.ActualRsi?.Path.ToString().Contains(marker) == true;
    }

    private static bool IsLedFace(SpriteComponent.Layer layer)
    {
        return HasPath(layer, FaceMarker);
    }

    /// <summary>The LED face, unless something other than the mood hides it.</summary>
    private SpriteComponent.Layer? FindLedFace(EntityUid uid, SpriteComponent sprite)
    {
        var memories = _memory.GetValueOrDefault(uid);
        foreach (var iLayer in sprite.AllLayers)
        {
            if (iLayer is SpriteComponent.Layer layer
                && IsLedFace(layer)
                && (layer.Visible || memories?.GetValueOrDefault(layer)?.HiddenByUs == true))
                return layer;
        }

        return null;
    }

    /// <summary>The layers drawing the body's custom marks that sit over the hair or the clothes.</summary>
    private HashSet<SpriteComponent.Layer> NormalFaceLayers(EntityUid uid, SpriteComponent sprite, HumanoidAppearanceComponent? humanoid)
    {
        var result = new HashSet<SpriteComponent.Layer>();
        for (var n = 0; n < humanoid?.CustomMarkings.Count; n++)
        {
            var placement = humanoid.CustomMarkings[n].Placement;
            if (placement is CustomMarkingPlacement.Hair or CustomMarkingPlacement.Front
                && TryGetMarkLayer(uid, sprite, n, out var layer))
                result.Add(layer);
        }

        return result;
    }

    /// <summary>The layers drawing the body's own mood faces.</summary>
    private List<(CustomMarkingPlacement Placement, SpriteComponent.Layer Layer)> MoodFaceLayers(
        EntityUid uid, SpriteComponent sprite, HumanoidAppearanceComponent? humanoid)
    {
        var result = new List<(CustomMarkingPlacement, SpriteComponent.Layer)>();
        for (var n = 0; n < humanoid?.CustomMarkings.Count; n++)
        {
            var placement = humanoid.CustomMarkings[n].Placement;
            if (CustomMarkingRules.IsFace(placement) && TryGetMarkLayer(uid, sprite, n, out var layer))
                result.Add((placement, layer));
        }

        return result;
    }

    private bool TryGetMarkLayer(EntityUid uid, SpriteComponent sprite, int mark, out SpriteComponent.Layer layer)
    {
        layer = default!;
        if (!_sprite.LayerMapTryGet((uid, sprite), CustomMarkingSystem.LayerKey(mark), out var index, false)
            || sprite[index] is not SpriteComponent.Layer found)
            return false;

        layer = found;
        return true;
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _memory.Clear();
    }
}
