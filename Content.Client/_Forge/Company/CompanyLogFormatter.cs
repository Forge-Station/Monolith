using System.Text.RegularExpressions;
using Content.Shared._Forge.Company;
using Content.Shared._Mono.Company;
using Robust.Shared.Prototypes;

namespace Content.Client._Forge.Company;

public enum CompanyLogCategory : byte
{
    All,
    Money,
    People,
    Diplomacy,
    Roles,
    Work,
}

/// <summary>
/// Turns stored company log entries into player text. The server writes English lines into the database,
/// so old and new entries alike are matched against the known shapes here and re-told through Fluent.
/// An unknown shape falls back to the raw line with its numbers grouped.
/// </summary>
public sealed class CompanyLogFormatter
{
    private readonly IPrototypeManager _proto;

    private readonly List<(Regex Pattern, string LocId, string[] Args)> _rules = new();

    private static readonly Regex Digits = new(@"\d{4,}");

    public CompanyLogFormatter(IPrototypeManager proto)
    {
        _proto = proto;

        // Args name the Fluent variables in capture order. A name starting with '$' is a sum of credits,
        // with '@' a prototype id to resolve, '-' a capture to drop.
        Add(@"^Deposited (\d+)$", "company-log-msg-deposit", "$amount");
        Add(@"^Withdrew (\d+)$", "company-log-msg-withdraw", "$amount");
        Add(@"^Bulletin updated$", "company-log-msg-bulletin");
        Add(@"^Recruiting opened$", "company-log-msg-recruiting-open");
        Add(@"^Recruiting closed$", "company-log-msg-recruiting-closed");
        Add(@"^Role '(.+)' created$", "company-log-msg-role-created", "role");
        Add(@"^Role '(.+)' updated$", "company-log-msg-role-updated", "role");
        Add(@"^Role '(.+)' deleted$", "company-log-msg-role-deleted", "role");
        Add(@"^(.+) assigned role '(.+)'$", "company-log-msg-role-assigned", "name", "role");
        Add(@"^Kicked (.+)$", "company-log-msg-kicked", "name");
        Add(@"^(.+) left the company$", "company-log-msg-left", "name");
        Add(@"^(.+) joined company$", "company-log-msg-joined", "name");
        Add(@"^Invited (.+)$", "company-log-msg-invited", "name");
        Add(@"^(.+) became owner$", "company-log-msg-owner", "name");
        Add(@"^(.+) lost ownership$", "company-log-msg-owner-lost", "name");
        Add(@"^Joined the war against (.+) after the attack on (.+)$", "company-log-msg-war-joined", "@enemy", "@victim");
        Add(@"^War with (.+)$", "company-log-msg-war", "@other");
        Add(@"^Alliance with (.+)$", "company-log-msg-alliance", "@other");
        Add(@"^Cleared relation with (.+)$", "company-log-msg-cleared", "@other");
        Add(@"^Offered alliance to (.+)$", "company-log-msg-alliance-offered", "@other");
        Add(@"^Withdrew alliance offer to (.+)$", "company-log-msg-alliance-withdrawn", "@other");
        Add(@"^Declined alliance offer from (.+)$", "company-log-msg-alliance-declined", "@other");
        Add(@"^Declined peace terms from (.+)$", "company-log-msg-peace-declined", "@other");
        Add(@"^Offered free peace to (.+)$", "company-log-msg-peace-offered", "@other");
        Add(@"^Set peace ransom at (\d+)% for (.+)$", "company-log-msg-ransom-set", "percent", "@other");
        Add(@"^Peace ransom (\d+) \((\d+)%\) to (.+)$", "company-log-msg-ransom-paid", "$amount", "percent", "@other");
        Add(@"^Peace ransom received (\d+)$", "company-log-msg-ransom-received", "$amount");
        Add(@"^Ordered (.+) for (\d+)$", "company-log-msg-ordered", "@item", "$amount");
        Add(@"^Ship voucher (.+) for (\d+)$", "company-log-msg-ship", "@item", "$amount");
        Add(@"^Unlocked (.+) for (\d+)$", "company-log-msg-unlocked", "@item", "$amount");
        Add(@"^Funded contract (.+) for (\d+)$", "company-log-msg-contract-funded", "@item", "$amount");
        Add(@"^Accepted market contract (.+)$", "company-log-msg-contract-market", "@item");
        Add(@"^Completed (.+): member (\d+), treasury (\d+)$", "company-log-msg-contract-done", "@item", "$member", "$treasury");
        Add(@"^Posted credit job (\d+): (.*)$", "company-log-msg-job-credits", "$amount", "text");
        Add(@"^Posted item job (\S+) x(\d+): (.*)$", "company-log-msg-job-items", "@item", "count", "text");
        Add(@"^Accepted job (\S+) from (.+)$", "company-log-msg-job-accepted", "-", "@other");
        Add(@"^Abandoned job (\S+)$", "company-log-msg-job-abandoned", "-");
        Add(@"^Cancelled job (\S+)$", "company-log-msg-job-cancelled", "-");
        Add(@"^Reported job (\S+) as done$", "company-log-msg-job-reported", "-");
        Add(@"^Confirmed job (\S+) for (.+)$", "company-log-msg-job-confirmed", "-", "@other");
        Add(@"^Rejected the report for job (\S+)$", "company-log-msg-job-rejected", "-");
        Add(@"^Finished job (\S+) from (.+)$", "company-log-msg-job-finished", "-", "@other");
    }

    private void Add(string pattern, string locId, params string[] args)
    {
        _rules.Add((new Regex(pattern), locId, args));
    }

    public string Message(CompanyLogData log)
    {
        foreach (var (pattern, locId, names) in _rules)
        {
            var match = pattern.Match(log.Message);
            if (!match.Success)
                continue;

            var args = new List<(string, object)>();
            for (var i = 0; i < names.Length && i + 1 < match.Groups.Count; i++)
            {
                var name = names[i];
                var value = match.Groups[i + 1].Value;
                switch (name[0])
                {
                    case '-':
                        continue;
                    case '$':
                        args.Add((name[1..], long.TryParse(value, out var sum) ? CompanyNumbers.Format(sum) : value));
                        break;
                    case '@':
                        args.Add((name[1..], ResolveName(value)));
                        break;
                    default:
                        args.Add((name, value));
                        break;
                }
            }

            return Loc.GetString(locId, args.ToArray());
        }

        return Digits.Replace(log.Message, m => long.TryParse(m.Value, out var n) ? CompanyNumbers.Format(n) : m.Value);
    }

    public string Title(CompanyLogType type)
    {
        return Loc.GetString($"company-log-type-{type.ToString().ToLowerInvariant()}");
    }

    public static CompanyLogCategory Category(CompanyLogType type)
    {
        return type switch
        {
            CompanyLogType.BankDeposit or CompanyLogType.BankWithdraw or CompanyLogType.TreasurySpent
                or CompanyLogType.ProjectUnlocked => CompanyLogCategory.Money,
            CompanyLogType.Joined or CompanyLogType.Left or CompanyLogType.Kicked or CompanyLogType.Invited
                or CompanyLogType.OwnerChanged => CompanyLogCategory.People,
            CompanyLogType.WarDeclared or CompanyLogType.AllianceDeclared
                or CompanyLogType.RelationCleared => CompanyLogCategory.Diplomacy,
            CompanyLogType.RoleCreated or CompanyLogType.RoleUpdated or CompanyLogType.RoleDeleted
                or CompanyLogType.RoleAssigned or CompanyLogType.BulletinUpdated => CompanyLogCategory.Roles,
            _ => CompanyLogCategory.Work,
        };
    }

    public static Color CategoryColor(CompanyLogType type)
    {
        if (type == CompanyLogType.WarDeclared)
            return Color.FromHex("#e06060");
        if (type == CompanyLogType.AllianceDeclared)
            return Color.FromHex("#5dba8c");

        return Category(type) switch
        {
            CompanyLogCategory.Money => Color.FromHex("#d9b44a"),
            CompanyLogCategory.People => Color.FromHex("#6aa7e0"),
            CompanyLogCategory.Diplomacy => Color.FromHex("#b58ad6"),
            CompanyLogCategory.Roles => Color.FromHex("#9a9a9a"),
            _ => Color.FromHex("#d98a4a"),
        };
    }

    public static string Time(DateTime utc)
    {
        if (utc == default)
            return string.Empty;

        var local = DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime();
        return local.Date == DateTime.Now.Date
            ? local.ToString("HH:mm")
            : local.ToString("dd.MM HH:mm");
    }

    private string ResolveName(string idOrName)
    {
        if (_proto.TryIndex<CompanyPrototype>(idOrName, out var company))
            return LocOrRaw(company.Name);
        if (_proto.TryIndex<CompanyProjectPrototype>(idOrName, out var project))
            return Loc.GetString(project.Name);
        if (_proto.TryIndex<CompanySupplyPrototype>(idOrName, out var supply))
            return Loc.GetString(supply.Name);
        if (_proto.TryIndex<CompanyContractPrototype>(idOrName, out var contract))
            return Loc.GetString(contract.Name);
        if (_proto.TryIndex<EntityPrototype>(idOrName, out var entity))
            return entity.Name;

        return LocOrRaw(idOrName);
    }

    private static string LocOrRaw(string text)
    {
        return Loc.TryGetString(text, out var localized) && !string.IsNullOrWhiteSpace(localized)
            ? localized
            : text;
    }
}
