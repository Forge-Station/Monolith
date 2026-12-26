using Content.Shared._WF.Augments;

namespace Content.Client._WF.Augments;

/// <summary>Stops the shooter's predicted shot at a raised hand shield; the server removes the real one.</summary>
public sealed class WFHandShieldSystem : SharedWFHandShieldSystem
{
    protected override void ProjectileBlocked(Entity<WFHandShieldUserComponent> ent, WFHandShieldComponent shield,
        EntityUid projectile, float damage)
    {
        if (IsClientSide(projectile))
            QueueDel(projectile);
    }
}
