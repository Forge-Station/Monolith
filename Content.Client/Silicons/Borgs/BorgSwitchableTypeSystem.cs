using Content.Client.PDA; // DeltaV
using Content.Shared.Movement.Components;
using Content.Shared.Silicons.Borgs;
using Content.Shared.Silicons.Borgs.Components;
using Robust.Client.GameObjects;
using Robust.Client.ResourceManagement;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.TypeSerializers.Implementations;

namespace Content.Client.Silicons.Borgs;

/// <summary>
/// Client side logic for borg type switching. Sets up primarily client-side visual information.
/// </summary>
/// <seealso cref="SharedBorgSwitchableTypeSystem"/>
/// <seealso cref="BorgSwitchableTypeComponent"/>
public sealed partial class BorgSwitchableTypeSystem : SharedBorgSwitchableTypeSystem
{
    [Dependency] private BorgSystem _borgSystem = default!;
    [Dependency] private AppearanceSystem _appearance = default!;
    [Dependency] private IPrototypeManager _prototypeManager = default!;
    [Dependency] private IResourceCache _resourceCache = default!;
    [Dependency] private SpriteSystem _sprite = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BorgSwitchableTypeComponent, AfterAutoHandleStateEvent>(AfterStateHandler);
        SubscribeLocalEvent<BorgSwitchableSubtypeComponent, AfterAutoHandleStateEvent>(AfterSubtypeStateHandler); // Forge-Change
        SubscribeLocalEvent<BorgSwitchableTypeComponent, ComponentStartup>(OnComponentStartup);
    }

    private void OnComponentStartup(Entity<BorgSwitchableTypeComponent> ent, ref ComponentStartup args)
    {
        UpdateEntityAppearance(ent);
    }

    private void AfterStateHandler(Entity<BorgSwitchableTypeComponent> ent, ref AfterAutoHandleStateEvent args)
    {
        UpdateEntityAppearance(ent);
    }

    // Forge-Change-Start
    private void AfterSubtypeStateHandler(Entity<BorgSwitchableSubtypeComponent> ent, ref AfterAutoHandleStateEvent args)
    {
        // The subtype can arrive after the selected type in the same game state.
        if (TryComp<BorgSwitchableTypeComponent>(ent.Owner, out var type))
            UpdateEntityAppearance((ent.Owner, type));
    }
    // Forge-Change-End

    protected override void UpdateEntityAppearance(
        Entity<BorgSwitchableTypeComponent> entity,
        BorgTypePrototype prototype,
        BorgSubtypePrototype subtypePrototype)
    {
        // Forge-Change-Start
        var spriteStateBase = subtypePrototype.SpriteStateBase;
        var bodyState = spriteStateBase ?? prototype.SpriteBodyState;
        var toggleLightState = spriteStateBase == null ? prototype.SpriteToggleLightState : $"{spriteStateBase}_l";
        var hasMindState = spriteStateBase == null ? prototype.SpriteHasMindState : $"{spriteStateBase}_e";
        var noMindState = spriteStateBase == null ? prototype.SpriteNoMindState : $"{spriteStateBase}_e_r";

        if (TryComp(entity, out SpriteComponent? sprite))
        {
            var rsiPath = SpriteSpecifierSerializer.TextureRoot / subtypePrototype.SpritePath;
            if (_resourceCache.TryGetResource<RSIResource>(rsiPath, out var resource))
            {
                _sprite.LayerSetRsi((entity, sprite), BorgVisualLayers.Body, resource.RSI, bodyState);
                _sprite.LayerSetRsi((entity, sprite), BorgVisualLayers.Light, resource.RSI, bodyState);
                _sprite.LayerSetRsi((entity, sprite), BorgVisualLayers.LightStatus, resource.RSI, toggleLightState);
            }
            _sprite.LayerSetRsiState((entity, sprite), BorgVisualLayers.Body, bodyState);
            _sprite.LayerSetRsiState((entity, sprite), BorgVisualLayers.LightStatus, toggleLightState);
        }

        if (TryComp(entity, out BorgChassisComponent? chassis))
        {
            _borgSystem.SetMindStates(
                (entity.Owner, chassis),
                hasMindState,
                noMindState);
                // Forge-Change-End

            if (TryComp(entity, out AppearanceComponent? appearance))
            {
                // Queue update so state changes apply.
                _appearance.QueueUpdate(entity, appearance);
            }
        }

        // DeltaV - borg pdas
        if (TryComp<PdaBorderColorComponent>(entity, out var pdaBorders))
        {
            pdaBorders.BorderColor = prototype.PdaBorderColor ?? pdaBorders.BorderColor;
            pdaBorders.AccentHColor = prototype.PdaAccentHorizontalColor ?? pdaBorders.AccentHColor;
            pdaBorders.AccentVColor = prototype.PdaAccentVerticalColor ?? pdaBorders.AccentVColor;
        }
        // DeltaV - borg pdas

        if (spriteStateBase == null && prototype.SpriteBodyMovementState is { } movementState) // Forge-Change
        {
            var spriteMovement = EnsureComp<SpriteMovementComponent>(entity);
            spriteMovement.NoMovementLayers.Clear();
            spriteMovement.NoMovementLayers["movement"] = new PrototypeLayerData
            {
                State = prototype.SpriteBodyState,
            };
            spriteMovement.MovementLayers.Clear();
            spriteMovement.MovementLayers["movement"] = new PrototypeLayerData
            {
                State = movementState,
            };
        }
        else
        {
            RemComp<SpriteMovementComponent>(entity);
        }

        base.UpdateEntityAppearance(entity, prototype, subtypePrototype);
    }
}
