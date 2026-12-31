using Content.Shared._Forge.Trade;

namespace Content.Server._Forge.Trade;

public sealed partial class NcContractSystem : EntitySystem
{
    private bool TryValidateLeviathanHuntContractForPool(
        string packId,
        NcLeviathanHuntContractPrototype proto
    )
    {
        if (string.IsNullOrWhiteSpace(proto.ID))
        {
            Sawmill.Warning(
                $"[Contracts] Pack '{packId}' contains a leviathan-hunt contract with an empty prototype id.");
            return false;
        }

        if (!TryValidateLeviathanHuntRewardsForPool(proto))
            return false;

        if (!TryValidateContractConditions(proto.ID, proto.Conditions))
            return false;

        return true;
    }

    private bool TryValidateLeviathanHuntRewardsForPool(NcLeviathanHuntContractPrototype proto)
    {
        if (proto.Reward.Count == 0)
        {
            Sawmill.Warning(
                $"[Contracts] Leviathan hunt contract '{proto.ID}' has no reward entries. " +
                "Use 'reward' as a list with type: Currency, Item or Pool. Contract skipped.");
            return false;
        }

        var valid = true;
        var hasAtLeastOneValidReward = false;

        for (var i = 0; i < proto.Reward.Count; i++)
        {
            if (TryValidateSupplyRewardEntry(proto.ID, $"reward[{i}]", proto.Reward[i]))
                hasAtLeastOneValidReward = true;
            else
                valid = false;
        }

        if (hasAtLeastOneValidReward)
            return valid;

        Sawmill.Warning(
            $"[Contracts] Leviathan hunt contract '{proto.ID}' has reward entries, but none of them are valid. Contract skipped.");
        return false;
    }
}
