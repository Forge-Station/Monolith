using Content.Shared._Forge.Trade;

namespace Content.Server._Forge.Trade;

public sealed partial class NcContractSystem : EntitySystem
{
    partial void RegisterAdditionalDefinitionHandlers()
    {
        RegisterDefinitionHandler(new LeviathanHuntContractDefinitionHandler());
    }

    private ContractServerData CreateLeviathanHuntContractData(
        EntityUid store,
        NcLeviathanHuntContractPrototype proto
    )
    {
        var rewards = BakeRewardsForContract(store, proto.ID, BuildLeviathanHuntRewardDefs(store, proto));

        var runtime = new ContractRuntimeContextData
        {
            Stage = 0,
            StageGoal = 1,
            Failed = false,
            FailureReason = string.Empty,
            StatusHint = string.Empty,
        };
        NormalizeRuntimeState(runtime);

        var config = new ContractObjectiveConfigData
        {
            GivePinpointer = true,
            HuntCompletionMode = NcHuntCompletionMode.ConfirmedKill,
            PreserveTargetOnComplete = true,
        };
        NormalizeObjectiveConfig(config);

        var contract = new ContractServerData
        {
            Id = proto.ID,
            Name = proto.Name,
            Icon = proto.Icon,
            Description = proto.Description,
            Repeatable = proto.Repeatable,
            Taken = false,
            ActiveTimeLimitSeconds = proto.ActiveTimeLimitSeconds,
            ObjectiveType = ContractObjectiveType.Hunt,
            ExecutionKind = ContractExecutionKind.LeviathanHuntObjective,
            Runtime = runtime,
            Config = config,
            Conditions = CloneContractConditions(proto.Conditions),
            FlowStatus = ContractFlowStatus.Available,
            MatchMode = PrototypeMatchMode.Exact,
            Targets =
            [
                new ContractTargetServerData
                {
                    TargetItem = proto.ID,
                    Required = 1,
                    Progress = 0,
                    MatchMode = PrototypeMatchMode.Exact,
                },
            ],
            TargetItem = proto.ID,
            Required = 1,
            Progress = 0,
            Rewards = rewards,
        };

        SyncContractFlowStatus(contract);
        return contract;
    }

    private List<ContractRewardDef> BuildLeviathanHuntRewardDefs(
        EntityUid store,
        NcLeviathanHuntContractPrototype proto
    )
    {
        var rewards = new List<ContractRewardDef>(proto.Reward.Count);
        for (var i = 0; i < proto.Reward.Count; i++)
        {
            TryAppendSupplyRewardEntry(store, proto.ID, $"reward[{i}]", proto.Reward[i], rewards);
        }

        return rewards;
    }

    private sealed class LeviathanHuntContractDefinitionHandler : IContractDefinitionHandler
    {
        public NcContractOfferType OfferType => NcContractOfferType.LeviathanHunt;
        public ContractPoolCandidateKind CandidateKind => ContractPoolCandidateKind.LeviathanHunt;

        public bool TryCreateCandidate(
            NcContractSystem system,
            NcContractOfferPoolPrototype pool,
            NcContractOfferEntry entry,
            ContractPoolCandidate candidate
        )
        {
            if (!system._prototypes.TryIndex<NcLeviathanHuntContractPrototype>(entry.Id, out var hunt) ||
                !system.TryValidateLeviathanHuntContractForPool(pool.ID, hunt))
                return false;

            if (!system.HasUnboundLivingLeviathan())
                return false;

            candidate.Kind = CandidateKind;
            candidate.Id = hunt.ID;
            candidate.Repeatable = hunt.Repeatable;
            candidate.LeviathanHunt = hunt;
            return true;
        }

        public ContractServerData CreateContract(
            NcContractSystem system,
            EntityUid store,
            ContractPoolCandidate candidate
        )
        {
            return candidate.LeviathanHunt != null
                ? system.CreateLeviathanHuntContractData(store, candidate.LeviathanHunt)
                : CreateInvalidContractData(candidate);
        }
    }
}
