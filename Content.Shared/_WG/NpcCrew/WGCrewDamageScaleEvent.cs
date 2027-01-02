using Content.Shared.Damage;

namespace Content.Shared._WG.NpcCrew;

/// <summary>
/// Raised from the one <see cref="DamageModifyEvent"/> subscriber so crew skill can scale a hit
/// without a second subscription on <c>DamageableComponent</c>.
/// </summary>
[ByRefEvent]
public record struct WGCrewDamageScaleEvent
{
    public EntityUid? Origin;
    public DamageSpecifier Damage;

    public WGCrewDamageScaleEvent(EntityUid? origin, DamageSpecifier damage)
    {
        Origin = origin;
        Damage = damage;
    }
}
