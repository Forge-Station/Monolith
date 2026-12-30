using Content.Shared.Doors.Components;
using Content.Shared.Doors.Systems;
using Content.Shared.SprayPainter.Prototypes; /// Forge-Chane
using Robust.Client.Animations;
using Robust.Client.GameObjects;
using Robust.Client.GameStates;
using Robust.Shared.Prototypes; /// Forge-Chane

namespace Content.Client.Doors;

public sealed partial class DoorSystem : SharedDoorSystem
{
    [Dependency] private AnimationPlayerSystem _animationSystem = default!;
    // [Dependency] private IResourceCache _resourceCache = default!; /// Forge-Chane-Del
    [Dependency] private SpriteSystem _sprite = default!;
    [Dependency] private IPrototypeManager _prototypeManager = default!; /// Forge-Chane
    [Dependency] private SecretDoorSmoothingSystem _secretSmoothing = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DoorComponent, AppearanceChangeEvent>(OnAppearanceChange);
        SubscribeLocalEvent<DoorComponent, AnimationCompletedEvent>(OnAnimationCompleted); /// Forge-Chane
        SubscribeLocalEvent<DoorComponent, ReenteredPvsEvent>(OnPvsReenter); // Monolith-Station#5164
    }

    protected override void OnComponentInit(Entity<DoorComponent> ent, ref ComponentInit args)
    {
        var comp = ent.Comp;
        comp.OpenSpriteStates = new List<(Enum, string)>(2);    /// Forge-Chane
        comp.ClosedSpriteStates = new List<(Enum, string)>(2);  /// Forge-Chane

        comp.OpenSpriteStates.Add((DoorVisualLayers.Base, comp.OpenSpriteState));
        comp.ClosedSpriteStates.Add((DoorVisualLayers.Base, comp.ClosedSpriteState));

        comp.OpeningAnimation = new Animation
        {
            Length = comp.OpeningAnimationTime, /// Forge-Chane
            AnimationTracks =
            {
                new AnimationTrackSpriteFlick
                {
                    LayerKey = DoorVisualLayers.Base,
                    KeyFrames =
                    {
                        new AnimationTrackSpriteFlick.KeyFrame(comp.OpeningSpriteState, 0f),
                    },
                },
            },
        };

        comp.ClosingAnimation = new Animation
        {
            Length = comp.ClosingAnimationTime, /// Forge-Chane
            AnimationTracks =
            {
                new AnimationTrackSpriteFlick
                {
                    LayerKey = DoorVisualLayers.Base,
                    KeyFrames =
                    {
                        new AnimationTrackSpriteFlick.KeyFrame(comp.ClosingSpriteState, 0f),
                    },
                },
            },
        };

        comp.EmaggingAnimation = new Animation
        {
            Length = comp.EmaggingAnimationTime, /// Forge-Chane
            AnimationTracks =
            {
                new AnimationTrackSpriteFlick
                {
                    LayerKey = DoorVisualLayers.BaseEmagging,
                    KeyFrames =
                    {
                        new AnimationTrackSpriteFlick.KeyFrame(comp.EmaggingSpriteState, 0f),
                    },
                },
            },
        };
    }

    /// Forge-Chane-Start
    private void OnAnimationCompleted(Entity<DoorComponent> ent, ref AnimationCompletedEvent args)
    {
        if (args.Key != DoorComponent.OpenKey && args.Key != DoorComponent.CloseKey)
            return;

        if (!TryComp(ent, out SpriteComponent? sprite))
            return;

        switch (ent.Comp.State)
        {
            case DoorState.Open:
                foreach (var (layer, layerState) in ent.Comp.OpenSpriteStates)
                {
                    if (!_sprite.TryGetLayer(ent.Owner, layer, out _, false))
                        continue;

                    _sprite.LayerSetRsiState((ent.Owner, sprite), layer, layerState);
                }

                break;
            case DoorState.Closed:
                foreach (var (layer, layerState) in ent.Comp.ClosedSpriteStates)
                {
                    if (!_sprite.TryGetLayer(ent.Owner, layer, out _, false))
                        continue;

                    _sprite.LayerSetRsiState((ent.Owner, sprite), layer, layerState);
                }

                break;
        }
    }
    /// Forge-Chane-End

    private void OnAppearanceChange(Entity<DoorComponent> entity, ref AppearanceChangeEvent args)
    {
        if (args.Sprite == null)
            return;

        if (!AppearanceSystem.TryGetData<DoorState>(entity, DoorVisuals.State, out var state, args.Component))
            state = DoorState.Closed;

        if (AppearanceSystem.TryGetData<string>(entity, PaintableVisuals.Prototype, out var prototype, args.Component)) /// Forge-Chane
            UpdateSpriteLayers((entity.Owner, args.Sprite), prototype);                                                 /// Forge-Chane

        // We are checking beforehand since some doors may not have an emagging visual layer, and we don't want LayerSetVisible to throw an error.
        if (_sprite.TryGetLayer(entity.Owner, DoorVisualLayers.BaseEmagging, out var _, false))
            _sprite.LayerSetVisible(entity.Owner, DoorVisualLayers.BaseEmagging, state == DoorState.Emagging);

        UpdateAppearanceForDoorState(entity, args.Sprite, state);
        _secretSmoothing.OnDoorAppearance(entity, args.Component);
    }

    private void UpdateAppearanceForDoorState(Entity<DoorComponent> entity, SpriteComponent sprite, DoorState state)
    {
        _sprite.SetDrawDepth((entity.Owner, sprite), state is DoorState.Open ? entity.Comp.OpenDrawDepth : entity.Comp.ClosedDrawDepth);

        switch (state)
        {
            case DoorState.Open:
                /// Forge-Chane-Start
                if (_animationSystem.HasRunningAnimation(entity, DoorComponent.OpenKey))
                    return;

                if (_animationSystem.HasRunningAnimation(entity, DoorComponent.CloseKey))
                {
                    _animationSystem.Stop(entity, null, DoorComponent.CloseKey);
                    _animationSystem.Play(entity, (Animation)entity.Comp.OpeningAnimation, DoorComponent.OpenKey);
                }

                foreach (var (layer, layerState) in entity.Comp.OpenSpriteStates)
                {
                    if (!_sprite.TryGetLayer(entity.Owner, layer, out _, false))
                        continue;

                    // Allow animations to play while it's open (e.g., pinion);
                    // the animation unsets this so we gotta set it again.
                    _sprite.LayerSetAutoAnimated((entity.Owner, sprite), layer, true);
                /// Forge-Chane-End
                    _sprite.LayerSetRsiState((entity.Owner, sprite), layer, layerState);
                }

                return;
            case DoorState.Closed:
            /// Forge-Chane-Start
                if (_animationSystem.HasRunningAnimation(entity, DoorComponent.CloseKey))
                    return;

                if (_animationSystem.HasRunningAnimation(entity, DoorComponent.OpenKey))
                {
                    _animationSystem.Stop(entity, null, DoorComponent.OpenKey);
                    _animationSystem.Play(entity, (Animation)entity.Comp.ClosingAnimation, DoorComponent.CloseKey);
                }
            /// Forge-Chane-End
                foreach (var (layer, layerState) in entity.Comp.ClosedSpriteStates)
                {
                    if (!_sprite.TryGetLayer(entity.Owner, layer, out _, false))
                        continue;

                    _sprite.LayerSetAutoAnimated((entity.Owner, sprite), layer, true); /// Forge-Chane
                    _sprite.LayerSetRsiState((entity.Owner, sprite), layer, layerState);
                }

                return;
            case DoorState.Opening:
            /// Forge-Chane-Start
                if (entity.Comp.OpeningAnimationTime == TimeSpan.Zero)
                    return;

                if (_animationSystem.HasRunningAnimation(entity, DoorComponent.OpenKey))
            /// Forge-Chane-End
                    return;

                _animationSystem.Play(entity, (Animation)entity.Comp.OpeningAnimation, DoorComponent.OpenKey); /// Forge-Chane

                return;
            case DoorState.Closing:
            /// Forge-Chane-Start
                if (entity.Comp.ClosingAnimationTime == TimeSpan.Zero)
                    return;

                if (_animationSystem.HasRunningAnimation(entity, DoorComponent.CloseKey))
            /// Forge-Chane-End
                    return;

                _animationSystem.Play(entity, (Animation)entity.Comp.ClosingAnimation, DoorComponent.CloseKey); /// Forge-Chane

                return;
            case DoorState.Denying:
            /// Forge-Chane-Start
                if (_animationSystem.HasRunningAnimation(entity, DoorComponent.DenyKey))
                    return;

                _animationSystem.Play(entity, (Animation)entity.Comp.DenyingAnimation, DoorComponent.DenyKey);
            /// Forge-Chane-End

                return;
            case DoorState.Emagging:
            /// Forge-Chane-Start
                if (_animationSystem.HasRunningAnimation(entity, DoorComponent.EmagKey))
                    return;
            /// Forge-Chane-End
                // We are checking beforehand since some doors may not have an emagging visual layer.
                if (_sprite.TryGetLayer(entity.Owner, DoorVisualLayers.BaseEmagging, out var _, false))
                    _animationSystem.Play(entity, (Animation)entity.Comp.EmaggingAnimation, DoorComponent.EmagKey); /// Forge-Chane

                return;
        }
    }

/// Forge-Chane-Start
    private void UpdateSpriteLayers(Entity<SpriteComponent> sprite, string targetProto)
    {
        if (!_prototypeManager.TryIndex(targetProto, out EntityPrototype? target))
            return;

        if (!target.TryGetComponent(out SpriteComponent? targetSprite, Factory))
            return;

        if (targetSprite.BaseRSI != null)
            _sprite.SetBaseRsi(sprite.AsNullable(), targetSprite.BaseRSI);
    }

    /// <summary>Reset fixture collision after PVS full-state / re-enter (Robust 298).</summary>
    private void OnPvsReenter(Entity<DoorComponent> ent, ref ReenteredPvsEvent ev) // Monolith-Station#5164
    {
        SetCollidable(ent, IsDoorSolid(ent.Comp), ent.Comp);
    }
}
/// Forge-Chane-End
///
