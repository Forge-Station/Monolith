using Content.Server._WG.NpcCrew.Components;
using Content.Server._WG.NpcCrew.Systems;
using Content.Server.NPC;
using Content.Server.NPC.Components;
using Content.Server.NPC.HTN.Preconditions;
using Content.Shared._WG.NpcCrew;
using Content.Shared.NPC.Components;
using Robust.Shared.Timing;

namespace Content.Server._WG.NpcCrew.HTN;

/// <summary>
/// Gates the fight branch. Crew set to never fight stay out of it. On-sight crew fight whenever a threat is live.
/// Crew who fight only when attacked do so while they still remember the blow.
/// </summary>
public sealed partial class WGCrewMayFightPrecondition : HTNPrecondition
{
    [Dependency] private IEntityManager _entManager = default!;
    [Dependency] private IGameTiming _timing = default!;

    public override bool IsMet(NPCBlackboard blackboard)
    {
        var owner = blackboard.GetValue<EntityUid>(NPCBlackboard.Owner);
        if (_entManager.TryGetComponent<WGCrewComponent>(owner, out var passive) && passive.Engagement == WGCrewEngagement.Never)
            return false;
        if (!_entManager.System<WGCrewWeaponSystem>().HasLiveThreat(owner))
            return false;
        if (_entManager.System<WGCrewSecuritySystem>().HasThreat(owner))
            return true;
        if (!_entManager.TryGetComponent<WGCrewComponent>(owner, out var crew)
            || crew.Engagement == WGCrewEngagement.OnSight)
            return true;

        if (_entManager.TryGetComponent<NPCRetaliationComponent>(owner, out var retaliation)
            && retaliation.AttackMemoryLength != null)
        {
            foreach (var expiry in retaliation.AttackMemories.Values)
            {
                if (_timing.CurTime < expiry)
                    return true;
            }

            return false;
        }

        return _entManager.TryGetComponent<FactionExceptionComponent>(owner, out var exceptions)
               && exceptions.Hostiles.Count > 0;
    }
}
