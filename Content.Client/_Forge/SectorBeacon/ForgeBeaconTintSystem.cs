using Content.Shared._Forge.SectorBeacon;
using Robust.Client.GameObjects;

namespace Content.Client._Forge.SectorBeacon;

public sealed partial class ForgeBeaconTintSystem : EntitySystem
{
    [Dependency] private SpriteSystem _sprite = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<ForgeBeaconTintComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<ForgeBeaconTintComponent, AfterAutoHandleStateEvent>(OnState);
    }

    private void OnStartup(Entity<ForgeBeaconTintComponent> ent, ref ComponentStartup args)
    {
        Apply(ent);
    }

    private void OnState(Entity<ForgeBeaconTintComponent> ent, ref AfterAutoHandleStateEvent args)
    {
        Apply(ent);
    }

    private void Apply(Entity<ForgeBeaconTintComponent> ent)
    {
        if (TryComp<SpriteComponent>(ent, out var sprite))
            _sprite.LayerSetColor((ent.Owner, sprite), ForgeBeaconVisualLayers.Screen, ent.Comp.Color);
    }
}
