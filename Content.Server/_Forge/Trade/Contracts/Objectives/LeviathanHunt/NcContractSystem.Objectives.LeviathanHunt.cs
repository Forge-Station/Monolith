using Content.Server._WF.SectorControl.Systems;
using Content.Shared._Forge.Leviathans.Components;
using Content.Shared._Forge.Trade;
using Content.Shared._WF.SectorControl;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Robust.Shared.Map;
using Robust.Shared.Random;

namespace Content.Server._Forge.Trade;

public sealed partial class NcContractSystem : EntitySystem
{
    [Dependency] private readonly MobStateSystem _leviathanHuntMobState = default!;
    [Dependency] private readonly WFSectorTerritorySystem _leviathanHuntTerritory = default!;

    private readonly List<EntityUid> _leviathanHuntCandidateScratch = new();

    partial void RegisterAdditionalObjectiveHandlers()
    {
        RegisterObjectiveHandler(new LeviathanHuntObjectiveHandler());
    }

    private bool TryInitializeLeviathanHuntObjectiveRuntimeOnTake(
        EntityUid store,
        EntityUid user,
        string contractId,
        ContractServerData contract
    )
    {
        var key = (store, contractId);
        var state = GetOrCreateObjectiveRuntimeState(key);
        state.PreserveBoundWorldTarget = true;
        state.LastKnownTargetCoordinates = null;
        state.HuntTargetWasKilled = false;

        ResetObjectiveState(contract);

        if (!TryPickUnboundLivingLeviathan(out var target, out var callsign))
        {
            Sawmill.Info(
                $"[Contracts] Leviathan hunt take failed for '{contractId}': no unbound living leviathan.");
            CleanupObjectiveRuntime(store, contractId, false);
            return false;
        }

        RegisterObjectiveTarget(key, state, target);
        state.PreserveBoundWorldTarget = true;

        if (TryComp(target, out MetaDataComponent? meta) &&
            meta.EntityPrototype is { } proto)
        {
            contract.Config.TargetPrototype = proto.ID;
            contract.TargetItem = proto.ID;
            if (contract.Targets.Count > 0)
                contract.Targets[0].TargetItem = proto.ID;
        }

        contract.Description = Loc.GetString(
            "nc-store-contract-leviathan-hunt-description-bound",
            ("name", Name(target)),
            ("callsign", callsign));
        contract.Runtime.StatusHint = Loc.GetString(
            "nc-store-contract-leviathan-hunt-status-progress",
            ("callsign", callsign));

        if (!contract.Config.GivePinpointer)
            return true;

        if (!TryComp(target, out TransformComponent? targetXform))
        {
            CleanupObjectiveRuntime(store, contractId, false);
            return false;
        }

        var spawnCoords = TryComp(user, out TransformComponent? userXform)
            ? userXform.Coordinates
            : targetXform.Coordinates;

        if (!TrySpawnObjectivePinpointer(user, target, key, state, contract.Config, spawnCoords))
        {
            CleanupObjectiveRuntime(store, contractId, false);
            return false;
        }

        return true;
    }

    private void SyncLeviathanHuntObjectiveProgress(
        EntityUid store,
        string contractId,
        ContractServerData contract
    )
    {
        var key = (store, contractId);
        if (!_objectiveRuntime.ByContract.TryGetValue(key, out var state))
            return;

        if (contract.Completed || contract.Runtime.Failed)
            return;

        if (state.TargetEntity is not { } target || target == EntityUid.Invalid)
            return;

        if (TryComp(target, out TransformComponent? xform))
            state.LastKnownTargetCoordinates = xform.Coordinates;

        if (TerminatingOrDeleted(target))
        {
            OnObjectiveTrackedTargetResolved(key, target);
            return;
        }

        if (TryComp(target, out MobStateComponent? mob) &&
            _leviathanHuntMobState.IsDead(target, mob))
        {
            state.HuntTargetWasKilled = true;
            OnObjectiveTrackedTargetResolved(key, target);
        }
    }

    private void HandleLeviathanHuntTargetResolved(
        (EntityUid Store, string ContractId) key,
        NcStoreComponent comp,
        ContractServerData contract
    )
    {
        if (!_objectiveRuntime.ByContract.TryGetValue(key, out var state))
            return;

        if (contract.Completed || contract.Runtime.Failed)
            return;

        var killed = state.HuntTargetWasKilled;
        state.HuntTargetWasKilled = false;

        if (!killed)
        {
            FinalizeObjectiveTerminalOutcome(
                key,
                comp,
                contract,
                Loc.GetString("nc-store-contract-leviathan-hunt-target-lost"),
                deleteTrackedEntities: false,
                deleteGuards: false);
            return;
        }

        contract.Runtime.StatusHint = Loc.GetString("nc-store-contract-leviathan-hunt-status-ready");
        FinalizeObjectiveCompletion(key, contract);
    }

    private ClaimAttemptResult TryClaimLeviathanHuntContract(
        EntityUid store,
        EntityUid user,
        string contractId,
        NcStoreComponent comp,
        ContractServerData contract
    )
    {
        EnsureObjectiveRuntimeDefaults(contract);
        SyncLeviathanHuntObjectiveProgress(store, contractId, contract);

        if (contract.Runtime.Failed)
            return ClaimAttemptResult.Fail(ClaimFailureReason.ObjectiveFailed, contract.Runtime.FailureReason);

        if (!contract.Completed)
        {
            return ClaimAttemptResult.Fail(
                ClaimFailureReason.ObjectiveNotCompleted,
                $"Objective progress {contract.Progress}/{contract.Required} for '{contractId}'.");
        }

        if (!TryValidateContractRewards(user, contract.Rewards, out var rewardFail))
            return rewardFail;

        if (!TryExecuteObjectiveClaimRewards(store, user, contractId, contract, out rewardFail))
            return rewardFail;

        FinalizeClaim(store, comp, contractId, contract.Repeatable, deleteTrackedEntities: false);
        return ClaimAttemptResult.Ok();
    }

    private bool HasUnboundLivingLeviathan()
    {
        return TryPickUnboundLivingLeviathan(out _, out _, dryRun: true);
    }

    private bool TryPickUnboundLivingLeviathan(
        out EntityUid target,
        out string callsign,
        bool dryRun = false
    )
    {
        target = EntityUid.Invalid;
        callsign = string.Empty;

        _leviathanHuntCandidateScratch.Clear();
        var query = EntityQueryEnumerator<LeviathanSectorHabitatComponent, TransformComponent, MobStateComponent>();
        while (query.MoveNext(out var uid, out _, out var xform, out var mob))
        {
            if (TerminatingOrDeleted(uid))
                continue;

            if (_leviathanHuntMobState.IsDead(uid, mob) || _leviathanHuntMobState.IsCritical(uid, mob))
                continue;

            if (_objectiveRuntime.ByTarget.ContainsKey(uid))
                continue;

            if (xform.MapID == MapId.Nullspace)
                continue;

            _leviathanHuntCandidateScratch.Add(uid);
        }

        if (_leviathanHuntCandidateScratch.Count == 0)
            return false;

        if (dryRun)
            return true;

        target = _random.Pick(_leviathanHuntCandidateScratch);
        callsign = ResolveLeviathanSectorCallsign(target);
        return true;
    }

    private string ResolveLeviathanSectorCallsign(EntityUid target)
    {
        if (!TryComp(target, out TransformComponent? xform))
            return Loc.GetString("nc-store-contract-leviathan-hunt-callsign-unknown");

        var map = _leviathanHuntTerritory.SectorMap;
        if (map == MapId.Nullspace || xform.MapID != map)
            return Loc.GetString("nc-store-contract-leviathan-hunt-callsign-unknown");

        var cell = WFSectorHex.CellOf(_xform.GetWorldPosition(xform), _leviathanHuntTerritory.CellSize);
        return WFSectorHex.Callsign(cell);
    }

    private sealed class LeviathanHuntObjectiveHandler : ContractObjectiveHandlerBase
    {
        public override ContractExecutionKind Kind => ContractExecutionKind.LeviathanHuntObjective;

        public override ClaimAttemptResult TryClaim(
            NcContractSystem system,
            EntityUid store,
            EntityUid user,
            string contractId,
            NcStoreComponent comp,
            ContractServerData contract
        )
        {
            return system.TryClaimLeviathanHuntContract(store, user, contractId, comp, contract);
        }

        public override bool TryInitializeRuntimeOnTake(
            NcContractSystem system,
            EntityUid store,
            EntityUid user,
            string contractId,
            ContractServerData contract
        )
        {
            return system.TryInitializeLeviathanHuntObjectiveRuntimeOnTake(store, user, contractId, contract);
        }

        public override bool TryUpdateProgress(
            NcContractSystem system,
            EntityUid store,
            string contractId,
            ContractServerData contract,
            IReadOnlyList<EntityUid> userItems,
            IReadOnlyList<EntityUid>? crateItems
        )
        {
            system.UpdateObjectiveContractProgress(store, contractId, contract);
            return true;
        }

        public override void RefreshObjectiveProgress(
            NcContractSystem system,
            EntityUid store,
            string contractId,
            ContractServerData contract
        )
        {
            system.SyncLeviathanHuntObjectiveProgress(store, contractId, contract);
            SyncObjectiveProgressFromRuntime(contract);
        }

        public override void OnTrackedTargetResolved(
            NcContractSystem system,
            (EntityUid Store, string ContractId) key,
            NcStoreComponent comp,
            ContractServerData contract
        )
        {
            system.HandleLeviathanHuntTargetResolved(key, comp, contract);
        }
    }
}
