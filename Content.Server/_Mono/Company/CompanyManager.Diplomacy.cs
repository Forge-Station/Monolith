using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Content.Server.Database;
using Content.Shared._Forge.Company;
using Content.Shared._Mono.Company;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Server._Mono.Company;

public sealed partial class CompanyManager
{
    private static (string A, string B) WarKey(string company, string other)
    {
        return string.CompareOrdinal(company, other) <= 0 ? (company, other) : (other, company);
    }

    private async Task SaveWarStart(string company, string other, bool war)
    {
        var key = WarKey(company, other);
        if (!war)
        {
            if (_warStarts.Remove(key))
                await _db.DeleteCompanyWarStart(key.A, key.B);
            return;
        }

        var now = DateTime.UtcNow;
        _warStarts[key] = now;
        await _db.UpsertCompanyWarStart(key.A, key.B, new DateTimeOffset(now).ToUnixTimeSeconds());
    }

    /// <summary>Seconds left before the two companies may talk peace. 0 when talks are open.</summary>
    public int PeaceLockSeconds(ProtoId<CompanyPrototype> company, ProtoId<CompanyPrototype> other)
    {
        if (!_warStarts.TryGetValue(WarKey(company.Id, other.Id), out var started))
            return 0;

        var left = started.AddMinutes(CompanyOrgLimits.PeaceTalksDelayMinutes) - DateTime.UtcNow;
        return left.TotalSeconds <= 0 ? 0 : (int)Math.Ceiling(left.TotalSeconds);
    }

    public List<CompanyRelationData> GetRelationDatas(ProtoId<CompanyPrototype> company)
    {
        var relations = _relations.GetValueOrDefault(company) ?? new List<CompanyRelation>();

        var result = new List<CompanyRelationData>();
        foreach (var rel in relations)
        {
            var otherId = rel.CompanyAId == company.Id ? rel.CompanyBId : rel.CompanyAId;
            if (!_proto.TryIndex<CompanyPrototype>(otherId, out var other))
                continue;

            var ours = _peace.GetValueOrDefault((company.Id, otherId));
            var theirs = _peace.GetValueOrDefault((otherId, company.Id));
            var data = new CompanyRelationData
            {
                OtherCompany = otherId,
                OtherCompanyName = other.Name,
                Kind = (CompanyRelationKind)rel.RelationType,
                IconId = other.Icon?.Id,
                WeOfferFreePeace = ours.Free,
                OurRansomPercent = ours.Percent,
                TheyOfferFreePeace = theirs.Free,
                TheirRansomPercent = theirs.Percent,
                TheirRansomAmount = (int)((long)GetBankBalance(company) * theirs.Percent / 100),
                PeaceLockSeconds = (CompanyRelationKind)rel.RelationType == CompanyRelationKind.War
                    ? PeaceLockSeconds(company, otherId)
                    : 0,
            };
            ApplyAllianceOffer(data, company.Id, otherId);
            result.Add(data);
        }

        foreach (var (from, to) in _allianceOffers)
        {
            var otherId = from == company.Id ? to : to == company.Id ? from : null;
            if (otherId == null || result.Any(row => row.OtherCompany.Id == otherId))
                continue;
            if (!_proto.TryIndex<CompanyPrototype>(otherId, out var other))
                continue;

            var data = new CompanyRelationData
            {
                OtherCompany = otherId,
                OtherCompanyName = other.Name,
                Kind = CompanyRelationKind.Neutral,
                IconId = other.Icon?.Id,
            };
            ApplyAllianceOffer(data, company.Id, otherId);
            result.Add(data);
        }

        return result;
    }

    private void ApplyAllianceOffer(CompanyRelationData data, string companyId, string otherId)
    {
        data.WeOfferAlliance = _allianceOffers.Contains((companyId, otherId));
        data.TheyOfferAlliance = _allianceOffers.Contains((otherId, companyId));
    }

    /// <summary>
    /// Every non-neutral relation in the sector, each pair once. Feeds the diplomacy map.
    /// </summary>
    public List<CompanyWorldRelationData> GetWorldRelations()
    {
        var seen = new HashSet<(string, string)>();
        var result = new List<CompanyWorldRelationData>();
        foreach (var relations in _relations.Values)
        {
            foreach (var rel in relations)
            {
                var kind = (CompanyRelationKind) rel.RelationType;
                if (kind == CompanyRelationKind.Neutral)
                    continue;

                var key = WarKey(rel.CompanyAId, rel.CompanyBId);
                if (!seen.Add(key))
                    continue;

                result.Add(new CompanyWorldRelationData
                {
                    CompanyA = key.Item1,
                    CompanyB = key.Item2,
                    Kind = kind,
                });
            }
        }

        return result;
    }

    public CompanyRelationKind GetRelation(ProtoId<CompanyPrototype> company, ProtoId<CompanyPrototype> other)
    {
        if (!_relations.TryGetValue(company, out var relations))
            return CompanyRelationKind.Neutral;

        foreach (var rel in relations)
        {
            var otherId = rel.CompanyAId == company.Id ? rel.CompanyBId : rel.CompanyAId;
            if (otherId == other.Id)
                return (CompanyRelationKind)rel.RelationType;
        }

        return CompanyRelationKind.Neutral;
    }

    public bool AutoJoinsAllyWars(ProtoId<CompanyPrototype> company)
    {
        return !_noAutoJoinAllyWars.Contains(company.Id);
    }

    public async Task SetAutoJoinAllyWars(ProtoId<CompanyPrototype> company, bool enabled)
    {
        if (enabled)
            _noAutoJoinAllyWars.Remove(company.Id);
        else
            _noAutoJoinAllyWars.Add(company.Id);

        await _db.SetCompanyAllyWar(company.Id, enabled);
    }

    public async Task<CompanyRelationResult> SetRelation(ProtoId<CompanyPrototype> company, ProtoId<CompanyPrototype> other, CompanyRelationKind kind, NetUserId? actor = null)
    {
        if (kind == CompanyRelationKind.Alliance)
            return new(false, Array.Empty<string>());

        await _diplomacy.WaitAsync();
        try
        {
            if (!await SetRelationUnlocked(company, other, kind, actor))
                return new(false, Array.Empty<string>());

            if (kind != CompanyRelationKind.War)
                return new(true, Array.Empty<string>());

            return new(true, await PullAlliesIntoWar(other, company));
        }
        finally
        {
            _diplomacy.Release();
        }
    }

    /// <summary>
    /// Allies of <paramref name="victim"/> that still have automatic defense enter the war against <paramref name="aggressor"/>.
    /// This wave does not pull anyone else in.
    /// </summary>
    private async Task<IReadOnlyList<string>> PullAlliesIntoWar(ProtoId<CompanyPrototype> victim, ProtoId<CompanyPrototype> aggressor)
    {
        var allies = new List<string>();
        foreach (var proto in _proto.EnumeratePrototypes<CompanyPrototype>())
        {
            if (proto.Hidden || proto.ID is "None" || proto.ID == victim.Id || proto.ID == aggressor.Id)
                continue;
            if (GetRelation(victim, proto.ID) != CompanyRelationKind.Alliance)
                continue;
            if (!AutoJoinsAllyWars(proto.ID))
                continue;
            if (GetRelation(proto.ID, aggressor) == CompanyRelationKind.War)
                continue;

            allies.Add(proto.ID);
        }

        var victimName = _proto.TryIndex(victim, out var victimProto) ? victimProto.Name : victim.Id;
        var aggressorName = _proto.TryIndex(aggressor, out var aggressorProto) ? aggressorProto.Name : aggressor.Id;
        var joined = new List<string>();
        foreach (var ally in allies)
        {
            if (!await SetRelationUnlocked(
                    ally,
                    aggressor,
                    CompanyRelationKind.War,
                    null,
                    skipCooldown: true,
                    logMessage: $"Joined the war against {aggressorName} after the attack on {victimName}"))
                continue;

            joined.Add(ally);
        }

        return joined;
    }

    private async Task<bool> SetRelationUnlocked(ProtoId<CompanyPrototype> company, ProtoId<CompanyPrototype> other, CompanyRelationKind kind, NetUserId? actor, bool skipCooldown = false, string? logMessage = null)
    {
        if (!TryValidateRelationTarget(company, other))
            return false;

        if (!skipCooldown && actor != null && !CheckCooldown(_relationCooldowns, company, actor.Value.UserId, RelationCooldownSeconds(company)))
            return false;

        if (kind == CompanyRelationKind.Neutral)
            return await ClearRelationInternal(company, other, actor, skipCooldown: true);

        await _db.SetCompanyRelation(company, other, (int)kind);
        await SaveWarStart(company.Id, other.Id, kind == CompanyRelationKind.War);
        _relations[company] = await _db.GetCompanyRelations(company);
        _relations[other.Id] = await _db.GetCompanyRelations(other);

        var logType = kind == CompanyRelationKind.War ? CompanyLogType.WarDeclared : CompanyLogType.AllianceDeclared;
        var otherName = _proto.TryIndex(other, out var proto) ? proto.Name : other.Id;
        await AddLog(company, logType, logMessage ?? $"{kind} with {otherName}", actor);
        await ClearPeaceTerms(company, other);
        await ClearAllianceOffers(company, other);
        BroadcastCompanyAccess();
        return true;
    }

    public async Task<bool> ClearRelation(ProtoId<CompanyPrototype> company, ProtoId<CompanyPrototype> other, NetUserId? actor = null)
    {
        await _diplomacy.WaitAsync();
        try
        {
            return await ClearRelationUnlocked(company, other, actor);
        }
        finally
        {
            _diplomacy.Release();
        }
    }

    private async Task<bool> ClearRelationUnlocked(ProtoId<CompanyPrototype> company, ProtoId<CompanyPrototype> other, NetUserId? actor)
    {
        if (!TryValidateRelationTarget(company, other))
            return false;

        if (actor != null && !CheckCooldown(_relationCooldowns, company, actor.Value.UserId, RelationCooldownSeconds(company)))
            return false;

        return await ClearRelationInternal(company, other, actor, skipCooldown: true);
    }

    private async Task<bool> ClearRelationInternal(ProtoId<CompanyPrototype> company, ProtoId<CompanyPrototype> other, NetUserId? actor, bool skipCooldown)
    {
        await _db.ClearCompanyRelation(company, other);
        await SaveWarStart(company.Id, other.Id, false);
        _relations[company] = await _db.GetCompanyRelations(company);
        _relations[other.Id] = await _db.GetCompanyRelations(other);
        var otherName = _proto.TryIndex(other, out var proto) ? proto.Name : other.Id;
        await AddLog(company, CompanyLogType.RelationCleared, $"Cleared relation with {otherName}", actor);
        await ClearPeaceTerms(company, other);
        await ClearAllianceOffers(company, other);
        BroadcastCompanyAccess();
        return true;
    }

    public async Task<CompanyAllianceOutcome> TryOfferAlliance(ProtoId<CompanyPrototype> company, ProtoId<CompanyPrototype> other, NetUserId? actor)
    {
        await _diplomacy.WaitAsync();
        try
        {
            if (!TryValidateRelationTarget(company, other))
                return new(false, false, false, CompanyAllianceFail.Invalid);

            var current = GetRelation(company, other);
            if (current == CompanyRelationKind.Alliance)
                return new(false, false, false, CompanyAllianceFail.Invalid);
            if (current == CompanyRelationKind.War)
                return new(false, false, false, CompanyAllianceFail.AtWar);

            var ours = _allianceOffers.Contains((company.Id, other.Id));
            var theirs = _allianceOffers.Contains((other.Id, company.Id));
            if (ours && !theirs)
                return new(true, false, true, CompanyAllianceFail.None);

            if (theirs)
            {
                var fail = await TryPayAllianceFees(company, other, actor);
                if (fail != CompanyAllianceFail.None)
                    return new(false, false, false, fail);

                if (actor != null && !CheckCooldown(_relationCooldowns, company, actor.Value.UserId, RelationCooldownSeconds(company)))
                {
                    await RefundAllianceFees(company, other, actor);
                    return new(false, false, false, CompanyAllianceFail.Cooldown);
                }

                if (!await SetRelationUnlocked(company, other, CompanyRelationKind.Alliance, actor, skipCooldown: true))
                {
                    await RefundAllianceFees(company, other, actor);
                    return new(false, false, false, CompanyAllianceFail.Invalid);
                }

                var selfName = _proto.TryIndex(company, out var self) ? self.Name : company.Id;
                await AddLog(other, CompanyLogType.AllianceDeclared, $"Alliance with {selfName}", null);
                return new(true, true, false, CompanyAllianceFail.None);
            }

            if (actor != null && !CheckCooldown(_relationCooldowns, company, actor.Value.UserId, RelationCooldownSeconds(company)))
                return new(false, false, false, CompanyAllianceFail.Cooldown);

            await SaveAllianceOffer(company, other);
            var otherName = _proto.TryIndex(other, out var offered) ? offered.Name : other.Id;
            await AddLog(company, CompanyLogType.AllianceDeclared, $"Offered alliance to {otherName}", actor);
            return new(true, false, false, CompanyAllianceFail.None);
        }
        finally
        {
            _diplomacy.Release();
        }
    }

    public async Task<bool> TryWithdrawAllianceOffer(ProtoId<CompanyPrototype> company, ProtoId<CompanyPrototype> other, NetUserId? actor)
    {
        await _diplomacy.WaitAsync();
        try
        {
            if (!TryValidateRelationTarget(company, other))
                return false;
            if (!_allianceOffers.Remove((company.Id, other.Id)))
                return false;

            await _db.DeleteCompanyAllianceOffer(company.Id, other.Id);
            var otherName = _proto.TryIndex(other, out var proto) ? proto.Name : other.Id;
            await AddLog(company, CompanyLogType.RelationCleared, $"Withdrew alliance offer to {otherName}", actor);
            return true;
        }
        finally
        {
            _diplomacy.Release();
        }
    }

    private async Task SaveAllianceOffer(ProtoId<CompanyPrototype> company, ProtoId<CompanyPrototype> other)
    {
        _allianceOffers.Add((company.Id, other.Id));
        await _db.AddCompanyAllianceOffer(company.Id, other.Id);
    }

    private async Task ClearAllianceOffers(ProtoId<CompanyPrototype> company, ProtoId<CompanyPrototype> other)
    {
        _allianceOffers.Remove((company.Id, other.Id));
        _allianceOffers.Remove((other.Id, company.Id));
        await _db.DeleteCompanyAlliancePair(company.Id, other.Id);
    }

    private async Task<CompanyAllianceFail> TryPayAllianceFees(ProtoId<CompanyPrototype> company, ProtoId<CompanyPrototype> other, NetUserId? actor)
    {
        var ourCost = ScaleDiplomacy(company, CompanyOrgLimits.AllianceCost);
        var theirCost = ScaleDiplomacy(other, CompanyOrgLimits.AllianceCost);
        if (!await TryWithdrawBank(company, ourCost, actor))
            return CompanyAllianceFail.NoFunds;
        if (await TryWithdrawBank(other, theirCost, null))
            return CompanyAllianceFail.None;

        await TryDepositBank(company, ourCost, actor);
        return CompanyAllianceFail.TheirNoFunds;
    }

    private async Task RefundAllianceFees(ProtoId<CompanyPrototype> company, ProtoId<CompanyPrototype> other, NetUserId? actor)
    {
        await TryDepositBank(company, ScaleDiplomacy(company, CompanyOrgLimits.AllianceCost), actor);
        await TryDepositBank(other, ScaleDiplomacy(other, CompanyOrgLimits.AllianceCost), null);
    }

    /// <summary>Rejects an alliance offer that <paramref name="other"/> made to <paramref name="company"/>.</summary>
    public async Task<bool> TryDeclineAllianceOffer(ProtoId<CompanyPrototype> company, ProtoId<CompanyPrototype> other, NetUserId? actor)
    {
        await _diplomacy.WaitAsync();
        try
        {
            if (!TryValidateRelationTarget(company, other))
                return false;
            if (!_allianceOffers.Remove((other.Id, company.Id)))
                return false;

            await _db.DeleteCompanyAllianceOffer(other.Id, company.Id);
            var otherName = _proto.TryIndex(other, out var proto) ? proto.Name : other.Id;
            await AddLog(company, CompanyLogType.RelationCleared, $"Declined alliance offer from {otherName}", actor);
            return true;
        }
        finally
        {
            _diplomacy.Release();
        }
    }

    /// <summary>Rejects a free-peace offer or a ransom demand that <paramref name="other"/> made to <paramref name="company"/>.</summary>
    public async Task<bool> TryDeclinePeaceTerm(ProtoId<CompanyPrototype> company, ProtoId<CompanyPrototype> other, NetUserId? actor)
    {
        await _diplomacy.WaitAsync();
        try
        {
            if (!TryValidateRelationTarget(company, other) || GetRelation(company, other) != CompanyRelationKind.War)
                return false;

            var theirs = _peace.GetValueOrDefault((other.Id, company.Id));
            if (!theirs.Free && theirs.Percent <= 0)
                return false;

            var ours = _peace.GetValueOrDefault((company.Id, other.Id));
            await ClearPeaceTerms(company, other);
            // The delete above removes both sides; put our own terms back.
            if (ours.Free || ours.Percent > 0)
                await SavePeaceTerm(company, other, ours.Free, ours.Percent);

            var otherName = _proto.TryIndex(other, out var proto) ? proto.Name : other.Id;
            await AddLog(company, CompanyLogType.RelationCleared, $"Declined peace terms from {otherName}", actor);
            return true;
        }
        finally
        {
            _diplomacy.Release();
        }
    }

    public async Task<CompanyPeaceOutcome> TryOfferFreePeace(ProtoId<CompanyPrototype> company, ProtoId<CompanyPrototype> other, NetUserId? actor)
    {
        await _diplomacy.WaitAsync();
        try
        {
            if (!TryValidateRelationTarget(company, other) || GetRelation(company, other) != CompanyRelationKind.War)
                return default;
            if (PeaceLockSeconds(company, other) > 0)
                return default;

            var ours = _peace.GetValueOrDefault((company.Id, other.Id));
            var theirs = _peace.GetValueOrDefault((other.Id, company.Id));
            if (ours.Free && theirs.Free)
            {
                await ClearRelationInternal(company, other, actor, skipCooldown: true);
                return new CompanyPeaceOutcome(true, true, 0, 0);
            }

            if (actor != null && !CheckCooldown(_relationCooldowns, company, actor.Value.UserId, RelationCooldownSeconds(company)))
                return default;

            await SavePeaceTerm(company, other, free: true, percent: 0);
            if (_peace.GetValueOrDefault((other.Id, company.Id)).Free)
            {
                await ClearRelationInternal(company, other, actor, skipCooldown: true);
                return new CompanyPeaceOutcome(true, true, 0, 0);
            }

            await AddLog(company, CompanyLogType.RelationCleared, $"Offered free peace to {other.Id}", actor);
            return new CompanyPeaceOutcome(true, false, 0, 0);
        }
        finally
        {
            _diplomacy.Release();
        }
    }

    public async Task<CompanyPeaceOutcome> TrySetPeaceRansom(ProtoId<CompanyPrototype> company, ProtoId<CompanyPrototype> other, int percent, NetUserId? actor)
    {
        await _diplomacy.WaitAsync();
        try
        {
            if (percent < 1 || percent > CompanyOrgLimits.MaxPeaceRansomPercent)
                return default;
            if (!TryValidateRelationTarget(company, other) || GetRelation(company, other) != CompanyRelationKind.War)
                return default;
            if (PeaceLockSeconds(company, other) > 0)
                return default;
            if (actor != null && !CheckCooldown(_relationCooldowns, company, actor.Value.UserId, RelationCooldownSeconds(company)))
                return default;

            await SavePeaceTerm(company, other, free: false, percent: percent);
            await AddLog(company, CompanyLogType.RelationCleared, $"Set peace ransom at {percent}% for {other.Id}", actor);
            return new CompanyPeaceOutcome(true, false, percent, 0);
        }
        finally
        {
            _diplomacy.Release();
        }
    }

    public async Task<CompanyPeaceOutcome> TryAcceptPeaceRansom(ProtoId<CompanyPrototype> company, ProtoId<CompanyPrototype> other, NetUserId? actor)
    {
        await _diplomacy.WaitAsync();
        try
        {
            if (!TryValidateRelationTarget(company, other) || GetRelation(company, other) != CompanyRelationKind.War)
                return default;

            if (PeaceLockSeconds(company, other) > 0)
                return default;

            var demand = _peace.GetValueOrDefault((other.Id, company.Id));
            if (demand.Percent <= 0)
                return default;
            if (actor != null && !CheckCooldown(_relationCooldowns, company, actor.Value.UserId, RelationCooldownSeconds(company)))
                return default;

            var paid = await TryPayRansom(company, other, demand.Percent, actor);
            if (paid < 0)
                return default;

            await ClearRelationInternal(company, other, actor, skipCooldown: true);
            return new CompanyPeaceOutcome(true, true, demand.Percent, paid);
        }
        finally
        {
            _diplomacy.Release();
        }
    }

    private async Task SavePeaceTerm(ProtoId<CompanyPrototype> company, ProtoId<CompanyPrototype> other, bool free, int percent)
    {
        _peace[(company.Id, other.Id)] = (free, percent);
        await _db.UpsertCompanyPeaceTerm(company.Id, other.Id, free, percent);
    }

    private async Task ClearPeaceTerms(ProtoId<CompanyPrototype> company, ProtoId<CompanyPrototype> other)
    {
        _peace.Remove((company.Id, other.Id));
        _peace.Remove((other.Id, company.Id));
        await _db.DeleteCompanyPeaceTerms(company.Id, other.Id);
    }

    private async Task<int> TryPayRansom(ProtoId<CompanyPrototype> payer, ProtoId<CompanyPrototype> receiver, int percent, NetUserId? actor)
    {
        if (percent < 1 || percent > CompanyOrgLimits.MaxPeaceRansomPercent)
            return -1;

        var first = string.CompareOrdinal(payer.Id, receiver.Id) <= 0 ? payer.Id : receiver.Id;
        var second = first == payer.Id ? receiver.Id : payer.Id;
        var lockA = GetBankLock(first);
        var lockB = GetBankLock(second);
        await lockA.WaitAsync();
        try
        {
            await lockB.WaitAsync();
            try
            {
                var balance = GetBankBalance(payer);
                var amount = (int)((long)balance * percent / 100);
                if (amount <= 0)
                    return 0;

                balance -= amount;
                _bankBalances[payer.Id] = balance;
                await _db.SetCompanyBankBalance(payer, balance);
                await AddLog(payer, CompanyLogType.BankWithdraw, $"Peace ransom {amount} ({percent}%) to {receiver.Id}", actor);

                var receiverBalance = GetBankBalance(receiver);
                var room = CompanyOrgLimits.MaxBankBalance - receiverBalance;
                if (room > 0)
                {
                    var deposit = Math.Min(amount, room);
                    receiverBalance += deposit;
                    _bankBalances[receiver.Id] = receiverBalance;
                    await _db.SetCompanyBankBalance(receiver, receiverBalance);
                    await AddLog(receiver, CompanyLogType.BankDeposit, $"Peace ransom received {deposit}", actor);
                }

                return amount;
            }
            finally
            {
                lockB.Release();
            }
        }
        finally
        {
            lockA.Release();
        }
    }

    private bool TryValidateRelationTarget(ProtoId<CompanyPrototype> company, ProtoId<CompanyPrototype> other)
    {
        if (other == company || other == "None")
            return false;
        if (!_proto.TryIndex(other, out CompanyPrototype? proto) || proto.Hidden)
            return false;
        return true;
    }
}
