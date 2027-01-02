using System.Linq;
using Content.Server._WG.ReaverCampaign.Components;
using Content.Shared._WG.ReaverCampaign;
using Content.Shared._WG.SectorControl;

namespace Content.Server._WG.ReaverCampaign.Systems;

public sealed partial class WGReaverCampaignSystem
{
    /// <summary>The highest tier.</summary>
    public const int MaxTier = 5;

    /// <summary>The sector's radius, against which a held cell's nearness to the origin is scored.</summary>
    private static readonly float SectorRadius = WGSectorHex.SectorRadius * 0.9f;

    /// <summary>The most the nearness of held space to the origin adds to the score.</summary>
    private const float NearnessScore = 20f;

    private const float StrongholdScore = 10f;

    /// <summary>How long the score must stay under a tier before the tier falls.</summary>
    private static readonly TimeSpan FallDelay = TimeSpan.FromMinutes(10);

    /// <summary>The least time between a tier announcement and a fall.</summary>
    private static readonly TimeSpan AnnounceGap = TimeSpan.FromMinutes(10);

    /// <summary>Scores the campaign, moves the tier (a rise at once, a fall after a delay) and updates the legend.</summary>
    public void Recompute()
    {
        if (Campaign is not { } campaign || State(true) is not { } state)
            return;

        var now = _timing.CurTime;
        var held = _territory.Held(_territory.SectorMap, campaign.Faction);
        var standing = Strongholds();
        var strongholds = standing.Count;
        var citadels = standing.Count(stronghold => stronghold.Comp1.Citadel);
        var nearest = float.MaxValue;
        foreach (var cell in held)
        {
            nearest = MathF.Min(nearest, WGSectorHex.Centre(cell, _territory.CellSize).Length());
        }

        var nearness = held.Count == 0 ? 0f : Math.Clamp(NearnessScore * (1f - nearest / SectorRadius), 0f, NearnessScore);
        // A citadel scores as a stronghold and as much again, so Overrun holds while it stands.
        state.Score = (strongholds + citadels) * StrongholdScore + held.Count + nearness;
        state.PeakCells = Math.Max(state.PeakCells, held.Count);

        var tier = TierFor(campaign, state.Score);
        if (tier > state.Tier)
        {
            ChangeTier(campaign, state, tier);
        }
        else if (tier < state.Tier)
        {
            state.BelowSince ??= now;
            if (now - state.BelowSince >= FallDelay && (state.TierAnnounced is not { } last || now - last >= AnnounceGap))
                ChangeTier(campaign, state, tier);
        }
        else
        {
            state.BelowSince = null;
        }

        SetLegend(campaign, state, strongholds, held.Count);
    }

    /// <summary>Forces the tier, announcing the change. The score moves it again as usual.</summary>
    public void SetTier(int tier)
    {
        if (Campaign is not { } campaign || State(true) is not { } state)
            return;

        tier = Math.Clamp(tier, 0, MaxTier);
        if (tier != state.Tier)
            ChangeTier(campaign, state, tier);

        SetLegend(campaign, state, Strongholds().Count, _territory.Held(_territory.SectorMap, campaign.Faction).Count);
    }

    /// <summary>The tier a score reaches: how many thresholds it meets.</summary>
    public static int TierFor(WGReaverCampaignPrototype campaign, float score)
    {
        var tier = 0;
        foreach (var threshold in campaign.TierThresholds)
        {
            if (score >= threshold)
                tier++;
        }

        return Math.Min(tier, MaxTier);
    }

    /// <summary>A tier's name.</summary>
    public string TierName(int tier)
    {
        return Loc.GetString($"wg-reaver-tier-{Math.Clamp(tier, 0, MaxTier)}");
    }

    private void ChangeTier(WGReaverCampaignPrototype campaign, WGReaverCampaignComponent state, int tier)
    {
        var rising = tier > state.Tier;
        state.Tier = tier;
        state.BelowSince = null;
        if (tier >= MaxTier)
            state.OverrunSince ??= _timing.CurTime;
        else
            state.OverrunSince = null;

        // A finished campaign never announces a rise again.
        if (rising && state.Finished)
            return;

        state.TierAnnounced = _timing.CurTime;

        Announce(campaign, Loc.GetString(rising ? "wg-reaver-tier-rising" : "wg-reaver-tier-falling",
            ("tier", TierName(tier)),
            ("strongholds", Strongholds().Count),
            ("cells", _territory.Held(_territory.SectorMap, campaign.Faction).Count),
            ("bounty", ByTier(campaign.StrongholdBounty, tier, 0))), rising);
    }

    /// <summary>Sends the campaign's legend line for the sector map.</summary>
    private void SetLegend(WGReaverCampaignPrototype campaign, WGReaverCampaignComponent state, int strongholds, int cells)
    {
        if (_legend is { } shown && shown != campaign.Faction)
            _sync.SetStatus(shown, null);

        // Nothing to show before the first founding.
        if (state.Founded == 0 && cells == 0)
        {
            ClearLegend();
            return;
        }

        var faction = _prototypes.TryIndex(campaign.Faction, out var prototype) ? Loc.GetString(prototype.Name) : campaign.Faction.Id;
        if (state.Finished)
        {
            _sync.SetStatus(campaign.Faction, Loc.GetString("wg-reaver-legend-finished", ("faction", faction), ("strongholds", strongholds), ("cells", cells)));
            _legend = campaign.Faction;
            return;
        }

        if (state.Defeated && strongholds == 0)
        {
            _sync.SetStatus(campaign.Faction, Loc.GetString("wg-reaver-legend-broken", ("faction", faction), ("cells", cells)));
            _legend = campaign.Faction;
            return;
        }

        _sync.SetStatus(campaign.Faction, Loc.GetString("wg-reaver-legend",
            ("faction", faction),
            ("tier", TierName(state.Tier)),
            ("strongholds", strongholds),
            ("cells", cells),
            ("bounty", ByTier(campaign.StrongholdBounty, state.Tier, 0)),
            ("levels", LevelsText()),
            ("citadel", CitadelText())));
        _legend = campaign.Faction;
    }

    private void ClearLegend()
    {
        if (_legend is not { } shown)
            return;

        _sync.SetStatus(shown, null);
        _legend = null;
    }
}
