using System.Linq;
using System.Text;
using Content.Server._NF.GameRule;
using Content.Server.Discord;
using Content.Server.Nutrition;
using Content.Shared._NF.Bank;
using Content.Shared.CCVar;
using Content.Shared.FixedPoint;
using Content.Shared.GameTicking;
using Content.Shared.Mobs;
using Robust.Shared.Network;
using Robust.Shared.Player;

// Partial of the upstream ticker, so the namespace deliberately does not follow the folder.
namespace Content.Server.GameTicking;

/// <summary>
///     Compact end-of-round summary for the Discord webhook: a single embed with the shift stats,
///     the top earners and losers and the crew grouped by role.
/// </summary>
public sealed partial class ServerGameTicker
{
    // Discord limits an embed field to 1024 characters and a whole embed to 6000.
    private const int SummaryFieldLimit = 1024;
    private const int SummaryCrewBudget = 4200;
    private const int SummaryTopCount = 3;

    private readonly Dictionary<(NetUserId UserId, string Role), int> _roundRoleDeaths = new();
    private int _roundDeaths;
    private FixedPoint2 _roundFoodConsumed = FixedPoint2.Zero;
    private FixedPoint2 _roundDrinkConsumed = FixedPoint2.Zero;

    private void InitializeRoundSummary()
    {
        SubscribeLocalEvent<MobStateChangedEvent>(OnSummaryMobStateChanged);
        SubscribeLocalEvent<IngestionTrackedEvent>(OnSummaryIngestion);
    }

    private void ResetRoundSummary()
    {
        _roundRoleDeaths.Clear();
        _roundDeaths = 0;
        _roundFoodConsumed = FixedPoint2.Zero;
        _roundDrinkConsumed = FixedPoint2.Zero;
    }

    private void OnSummaryMobStateChanged(MobStateChangedEvent args)
    {
        if (RunLevel != GameRunLevel.InRound ||
            args.NewMobState != MobState.Dead ||
            args.OldMobState == MobState.Dead ||
            !TryComp<ActorComponent>(args.Target, out var actor) ||
            !_mind.TryGetMind(args.Target, out var mindId, out _))
        {
            return;
        }

        var roles = _roles.MindGetAllRoleInfo(mindId);
        var roleInfo = _roles.MindIsAntagonist(mindId)
            ? roles.FirstOrDefault(role => role.Antagonist)
            : roles.FirstOrDefault();
        var role = roleInfo.Name ?? Loc.GetString("game-ticker-unknown-role");
        var key = (actor.PlayerSession.UserId, role);

        _roundDeaths++;
        _roundRoleDeaths[key] = _roundRoleDeaths.GetValueOrDefault(key) + 1;
    }

    private void OnSummaryIngestion(ref IngestionTrackedEvent args)
    {
        if (RunLevel != GameRunLevel.InRound ||
            args.Amount <= FixedPoint2.Zero ||
            !HasComp<ActorComponent>(args.Consumer))
        {
            return;
        }

        if (args.Type == IngestionTrackedType.Food)
            _roundFoodConsumed += args.Amount;
        else
            _roundDrinkConsumed += args.Amount;
    }

    private async void SendRoundSummaryDiscordMessage(RoundEndMessageEvent.RoundEndPlayerInfo[]? playerInfo)
    {
        try
        {
            var webhookUrl = _cfg.GetCVar(CCVars.DiscordCrewManifestWebhook);
            if (string.IsNullOrEmpty(webhookUrl) || playerInfo == null)
                return;

            var players = playerInfo
                .Where(p => !p.Observer && !string.IsNullOrEmpty(p.PlayerICName))
                .DistinctBy(p => (p.PlayerOOCName, p.PlayerICName, p.Role))
                .ToList();

            if (players.Count == 0)
                return;

            // Built before the first await: the round may restart while the webhook is being queried.
            var embed = BuildRoundSummaryEmbed(players);

            var webhookData = await _discord.GetWebhook(webhookUrl);
            if (webhookData == null)
                return;

            var payload = new WebhookPayload { Embeds = new List<WebhookEmbed> { embed } };
            await _discord.CreateMessage(webhookData.Value.ToIdentifier(), payload);
        }
        catch (Exception e)
        {
            Log.Error($"Error while sending round summary discord message:\n{e}");
        }
    }

    private WebhookEmbed BuildRoundSummaryEmbed(List<RoundEndMessageEvent.RoundEndPlayerInfo> players)
    {
        var adventure = EntityManager.System<NFAdventureRuleSystem>();
        var bank = players
            .Where(p => p.PlayerGuid != null)
            .Select(p => adventure.GetBankDataInfo(p.PlayerGuid!.Value, p.PlayerICName!))
            .OfType<BankData>()
            .Distinct()
            .ToList();

        var duration = RoundDuration();
        var description = Loc.GetString("forge-round-summary-stats",
            ("hours", (int) duration.TotalHours),
            ("minutes", duration.Minutes),
            ("characters", players.Count),
            ("deaths", _roundDeaths));

        var fields = new List<WebhookEmbedField>();
        var total = bank.Sum(p => (long) p.Profit);

        if (bank.Count > 0)
        {
            var amount = FormatSummaryMoney((int) Math.Clamp(total, -int.MaxValue, int.MaxValue));
            description += "\n" + Loc.GetString("forge-round-summary-balance", ("amount", amount));

            AddSummaryTop(fields,
                "forge-round-summary-top-profit",
                bank.Where(p => p.Profit > 0).OrderByDescending(p => p.Profit).ToList());
            AddSummaryTop(fields,
                "forge-round-summary-top-loss",
                bank.Where(p => p.Profit < 0).OrderBy(p => p.Profit).ToList());
        }

        AddSummaryCrew(fields, players);

        return new WebhookEmbed
        {
            Title = Loc.GetString("forge-round-summary-title", ("id", RoundId.ToString())),
            Description = description,
            Color = total switch
            {
                > 0 => 0x2ECC71,
                < 0 => 0xE74C3C,
                _ => 0x3498DB,
            },
            Fields = fields,
            Footer = new WebhookEmbedFooter
            {
                Text = Loc.GetString("forge-round-summary-footer",
                    ("serverName", _baseServer.ServerName),
                    ("food", _roundFoodConsumed.Int().ToString()),
                    ("drink", _roundDrinkConsumed.Int().ToString())),
            },
            Timestamp = DateTimeOffset.UtcNow.ToString("O"),
        };
    }

    private void AddSummaryTop(List<WebhookEmbedField> fields, string titleId, List<BankData> entries)
    {
        if (entries.Count == 0)
            return;

        string[] medals = ["🥇", "🥈", "🥉"];
        var lines = entries
            .Take(SummaryTopCount)
            .Select((data, i) =>
                $"{medals[i]} {EscapeSummaryText(data.PlayerName)} **{FormatSummaryMoney(data.Profit)}**");

        fields.Add(new WebhookEmbedField
        {
            Name = Loc.GetString(titleId, ("count", entries.Count)),
            Value = string.Join("\n", lines),
            Inline = true,
        });
    }

    /// <summary>
    ///     One line per role, antagonists first, packed into as few embed fields as fit.
    /// </summary>
    private void AddSummaryCrew(List<WebhookEmbedField> fields, List<RoundEndMessageEvent.RoundEndPlayerInfo> players)
    {
        var groups = players
            .GroupBy(p => (p.Antag, p.Role))
            .OrderByDescending(g => g.Key.Antag)
            .ThenByDescending(g => g.Count());

        var chunks = new List<string>();
        var chunk = new StringBuilder();
        var used = 0;
        var shown = 0;

        foreach (var group in groups)
        {
            var icon = group.Key.Antag ? "🎭" : "🔹";
            var header = $"{icon} **{Loc.GetString(group.Key.Role)}:** ";
            var separator = header;

            foreach (var player in group.OrderBy(p => p.PlayerICName))
            {
                var entry = $"{EscapeSummaryText(player.PlayerICName!)} ({EscapeSummaryText(player.PlayerOOCName)})";

                if (player.PlayerGuid != null &&
                    _roundRoleDeaths.TryGetValue((player.PlayerGuid.Value, player.Role), out var deaths))
                {
                    entry += $" ☠{deaths}";
                }

                if (used + separator.Length + entry.Length + 1 > SummaryCrewBudget)
                    break;

                if (chunk.Length + separator.Length + entry.Length + 1 > SummaryFieldLimit)
                {
                    chunks.Add(chunk.ToString());
                    chunk.Clear();

                    // Repeat the role header when a group continues in the next field.
                    separator = header;
                }
                else if (separator == header && chunk.Length > 0)
                {
                    chunk.Append('\n');
                    used++;
                }

                chunk.Append(separator).Append(entry);
                used += separator.Length + entry.Length;
                separator = ", ";
                shown++;
            }
        }

        if (shown < players.Count)
        {
            var more = Loc.GetString("forge-round-summary-crew-more", ("count", players.Count - shown));
            if (chunk.Length + more.Length + 1 > SummaryFieldLimit)
            {
                chunks.Add(chunk.ToString());
                chunk.Clear();
            }

            chunk.Append('\n').Append(more);
        }

        if (chunk.Length > 0)
            chunks.Add(chunk.ToString());

        for (var i = 0; i < chunks.Count; i++)
        {
            fields.Add(new WebhookEmbedField
            {
                // A zero-width space keeps continuation fields without a visible title.
                Name = i == 0 ? Loc.GetString("forge-round-summary-crew") : "\u200b",
                Value = chunks[i],
                Inline = false,
            });
        }
    }

    private static string FormatSummaryMoney(int amount)
    {
        var sign = amount switch
        {
            > 0 => "+",
            < 0 => "−",
            _ => "",
        };

        return sign + BankSystemExtensions.ToSpesoString(Math.Abs(amount));
    }

    private static string EscapeSummaryText(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var c in text)
        {
            if (c is '\\' or '*' or '_' or '~' or '`' or '|')
                builder.Append('\\');

            builder.Append(c);
        }

        return builder.ToString();
    }
}
