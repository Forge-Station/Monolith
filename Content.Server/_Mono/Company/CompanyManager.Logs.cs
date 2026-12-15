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
    public async Task AddLog(ProtoId<CompanyPrototype> company, CompanyLogType type, string message, NetUserId? actor)
    {
        await _db.AddCompanyLog(new CompanyLog
        {
            CompanyId = company,
            Timestamp = DateTime.UtcNow,
            LogType = (int)type,
            Message = message,
            ActorUserId = actor?.UserId,
        });
    }

    public async Task<List<CompanyLogData>> GetLogDatas(ProtoId<CompanyPrototype> company, int limit = 100)
    {
        var logs = await _db.GetCompanyLogs(company, limit);

        // Name the actor by the character they joined with, else by their account.
        var names = new Dictionary<Guid, string>();
        foreach (var member in GetCompanyMembers(company))
        {
            var name = string.IsNullOrWhiteSpace(member.CharacterName) ? member.LastSeenUserName : member.CharacterName;
            if (!string.IsNullOrWhiteSpace(name))
                names.TryAdd(member.PlayerUserId, name);
        }

        return logs.Select(l => new CompanyLogData
        {
            Id = l.Id,
            LogType = (CompanyLogType)l.LogType,
            Message = l.Message,
            Timestamp = DateTime.SpecifyKind(l.Timestamp, DateTimeKind.Utc),
            ActorName = l.ActorUserId is { } actor ? names.GetValueOrDefault(actor) : null,
        }).ToList();
    }
}
