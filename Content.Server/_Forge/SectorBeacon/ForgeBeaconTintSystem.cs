using Content.Shared._Forge.SectorBeacon;

namespace Content.Server._Forge.SectorBeacon;

public sealed partial class ForgeBeaconTintSystem : EntitySystem
{
    public void SetColor(EntityUid uid, Color color)
    {
        if (!TryComp<ForgeBeaconTintComponent>(uid, out var tint))
            return;

        tint.Color = color;
        Dirty(uid, tint);
    }
}
