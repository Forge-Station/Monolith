// hud.offer_mode_indicators_point_show -> Port From SS14 Corvax-Next

using Robust.Shared.Configuration;

namespace Content.Shared._Forge.CCVars;

/// <summary>
///     Corvax modules console variables
/// </summary>
[CVarDefs]
// ReSharper disable once InconsistentNaming
public sealed class ForgeCCVars
{
    //          Regions are listed in alphabetical order
    // but not "Other" - he is an a/outsider (blame for everything)
    //                 (/◕ヮ◕)/  [___]  \(◕ヮ◕\)

    #region Armor plates
    /// <summary>
    ///     Plate armour model: a hit lands on the plate of the struck zone whole, and what gets past it goes on to the
    ///     suit's own armour. False leaves every hit to the suit's armour alone.
    /// </summary>
    public static readonly CVarDef<bool> ArmorPlateModel =
        CVarDef.Create("forge.armor.plate_model", true, CVar.SERVER | CVar.REPLICATED);

    /// <summary>
    ///     Structural damage of a round up to this much wears a plate in full.
    /// </summary>
    public static readonly CVarDef<float> ArmorPlateStructuralCap =
        CVarDef.Create("forge.armor.plate_structural_cap", 50f, CVar.SERVER | CVar.REPLICATED);

    /// <summary>
    ///     Share of a round's Structural damage past forge.armor.plate_structural_cap that wears a plate.
    /// </summary>
    public static readonly CVarDef<float> ArmorPlateStructuralRest =
        CVarDef.Create("forge.armor.plate_structural_rest", 0.25f, CVar.SERVER | CVar.REPLICATED);

    /// <summary>
    ///     Whether a burning body takes its fire damage evenly on every part, rather than on one random part a tick.
    /// </summary>
    public static readonly CVarDef<bool> ArmorEvenFire =
        CVarDef.Create("forge.armor.even_fire", true, CVar.SERVERONLY);

    /// <summary>
    ///     Seconds an EMP knocks out a worn combat suit's electronics: shields, servos and specialisations.
    /// </summary>
    public static readonly CVarDef<float> ArmorSuitEmpSeconds =
        CVarDef.Create("forge.armor.suit_emp_seconds", 12f, CVar.SERVER | CVar.REPLICATED);
    #endregion

    #region Auction
    /// <summary>
    ///     Whether players can list and buy lots on the sector auction terminals.
    /// </summary>
    public static readonly CVarDef<bool> AuctionEnabled =
        CVarDef.Create("forge.auction.enabled", true, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    ///     Share of the asking price the seller pays up front to list a lot. Not refunded.
    /// </summary>
    public static readonly CVarDef<float> AuctionListingFee =
        CVarDef.Create("forge.auction.listing_fee", 0.02f, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    ///     Smallest listing fee in spesos, whatever the price.
    /// </summary>
    public static readonly CVarDef<int> AuctionMinListingFee =
        CVarDef.Create("forge.auction.min_listing_fee", 50, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    ///     Share of the price the auction keeps when a lot sells; the seller gets the rest.
    /// </summary>
    public static readonly CVarDef<float> AuctionCommission =
        CVarDef.Create("forge.auction.commission", 0.05f, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    ///     Highest asking price of one lot.
    /// </summary>
    public static readonly CVarDef<int> AuctionMaxPrice =
        CVarDef.Create("forge.auction.max_price", 5_000_000, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    ///     Most objects (each stack or crate counts as one) in a single lot.
    /// </summary>
    public static readonly CVarDef<int> AuctionMaxItemsPerLot =
        CVarDef.Create("forge.auction.max_items_per_lot", 20, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    ///     Lot slots every player has for free: lots on sale or waiting to be taken back each take one.
    /// </summary>
    public static readonly CVarDef<int> AuctionBaseSlots =
        CVarDef.Create("forge.auction.base_slots", 3, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    ///     Most lot slots a player can have, bought ones included.
    /// </summary>
    public static readonly CVarDef<int> AuctionMaxSlots =
        CVarDef.Create("forge.auction.max_slots", 10, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    ///     Price of the first extra slot; the n-th bought slot costs n times this. Slots last the round.
    /// </summary>
    public static readonly CVarDef<int> AuctionSlotPrice =
        CVarDef.Create("forge.auction.slot_price", 15_000, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    ///     Smallest raise over the top bid, as a share of it (at least 1 speso).
    /// </summary>
    public static readonly CVarDef<float> AuctionMinBidStep =
        CVarDef.Create("forge.auction.min_bid_step", 0.05f, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    ///     A bid this many seconds or less before the end pushes the end back to this many seconds from now,
    ///     so nobody wins by bidding in the last instant. 0 turns it off.
    /// </summary>
    public static readonly CVarDef<int> AuctionAntiSnipeSeconds =
        CVarDef.Create("forge.auction.anti_snipe_seconds", 120, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    ///     Durations in minutes a seller can pick for a lot, comma separated.
    /// </summary>
    public static readonly CVarDef<string> AuctionDurations =
        CVarDef.Create("forge.auction.durations", "15,30,60,120", CVar.SERVERONLY | CVar.ARCHIVE);
    #endregion

    #region Wolfmed fixes
    /// <summary>
    ///     Whether the marrow's blood loss grows with the dose: wolfmed.rad_marrow_rate times dose over
    ///     wolfmed.rad_marrow_bleed, so a huge dose bleeds the body out in seconds instead of hours.
    /// </summary>
    public static readonly CVarDef<bool> RadiationLossScales =
        CVarDef.Create("forge.wolfmed.rad_loss_scales", true, CVar.SERVERONLY);

    /// <summary>
    ///     Radiation at which radiation sickness knocks the patient out, not just down. 0 turns it off.
    /// </summary>
    public static readonly CVarDef<float> RadiationOut =
        CVarDef.Create("forge.wolfmed.rad_out", 300f, CVar.SERVERONLY);

    /// <summary>
    ///     How much a unit of Cellular damage counts towards radiation sickness. It had no effect on a wounded body
    ///     otherwise. 0 turns it off.
    /// </summary>
    public static readonly CVarDef<float> CellularDose =
        CVarDef.Create("forge.wolfmed.cellular_dose", 1f, CVar.SERVERONLY);

    /// <summary>
    ///     Poison past the toxic-coma line (wolfmed.consc_toxin_out) that adds one more wolfmed.toxin_clearance to the
    ///     liver's rate: a heavy dose clears in minutes, not an hour. 0 keeps the flat rate.
    /// </summary>
    public static readonly CVarDef<float> ToxinClearanceExcess =
        CVarDef.Create("forge.wolfmed.toxin_clearance_excess", 10f, CVar.SERVERONLY);

    /// <summary>
    ///     Brute and burn on the torso and head that downs a body (traumatic shock). The armour rework counts body
    ///     damage after the plate: the torso and head decide the fight, limbs only hurt.
    /// </summary>
    public static readonly CVarDef<float> TraumaDown =
        CVarDef.Create("forge.wolfmed.trauma_down", 60f, CVar.SERVERONLY);

    /// <summary>
    ///     Brute and burn on the torso and head that knocks a body out (traumatic shock, the armour rework's "100 to
    ///     crit"). 0 turns traumatic shock off. Under forge.wolfmed.trauma_down the same damage only downs.
    /// </summary>
    public static readonly CVarDef<float> TraumaOut =
        CVarDef.Create("forge.wolfmed.trauma_out", 100f, CVar.SERVERONLY);

    /// <summary>
    ///     Multiplier on the chance that a shot aimed at the head lands there. The rest scatters to the neighbours as
    ///     any other miss does.
    /// </summary>
    public static readonly CVarDef<float> WolfmedAimHeadFactor =
        CVarDef.Create("forge.wolfmed.aim_head_factor", 0.6f, CVar.SERVERONLY);

    /// <summary>
    ///     Seconds of a toxic coma after which the body counts as dying: the player is offered Succumb. 0 turns it off.
    /// </summary>
    public static readonly CVarDef<float> ToxinComaDyingSeconds =
        CVarDef.Create("forge.wolfmed.toxin_coma_dying_seconds", 60f, CVar.SERVERONLY);
    #endregion

    #region Autokick
    /// <summary>
    ///     Minutes before kicking a latejoin player that has not clocked in.
    /// </summary>
    public static readonly CVarDef<float> AutoKickPendingClockInMinutes =
        CVarDef.Create("autokick.pending_clockin_minutes", 15f, CVar.SERVERONLY);

    /// <summary>
    ///     Minutes before kicking a guest without a job role for AFK.
    /// </summary>
    public static readonly CVarDef<float> AutoKickGuestAfkMinutes =
        CVarDef.Create("autokick.guest_afk_minutes", 25f, CVar.SERVERONLY);
    #endregion

    /// <summary>
    /// Selected company PDA UI palette prototype id. Colored palettes require sponsor.
    /// </summary>
    public static readonly CVarDef<string> CompanyUiPalette =
        CVarDef.Create("forge.company_ui_palette", "CompanyUiGrey", CVar.CLIENTONLY | CVar.ARCHIVE);

    #region PlanetHints
    /// <summary>
    ///     Bit set of the planet-flight hints this client has already been shown, so each appears once per player.
    ///     Zero shows them all again.
    /// </summary>
    public static readonly CVarDef<int> PlanetHintsSeen =
        CVarDef.Create("forge.planet_hints_seen", 0, CVar.CLIENTONLY | CVar.ARCHIVE);

    /// <summary>
    ///     Whether planet-flight hints are shown at all.
    /// </summary>
    public static readonly CVarDef<bool> PlanetHintsEnabled =
        CVarDef.Create("forge.planet_hints", true, CVar.CLIENTONLY | CVar.ARCHIVE);
    #endregion

    #region Discord
    public static readonly CVarDef<string> DiscordApiUrl =
        CVarDef.Create("jerry.discord_api_url", "", CVar.CONFIDENTIAL | CVar.SERVERONLY);

    public static readonly CVarDef<bool> DiscordAuthEnabled =
        CVarDef.Create("jerry.discord_auth_enabled", false, CVar.CONFIDENTIAL | CVar.SERVERONLY);

    public static readonly CVarDef<string> DiscordGuildID =
        CVarDef.Create("jerry.discord_guildId", "1222332535628103750", CVar.CONFIDENTIAL | CVar.SERVERONLY);

    public static readonly CVarDef<string> ApiKey =
        CVarDef.Create("jerry.discord_apikey", "", CVar.CONFIDENTIAL | CVar.SERVERONLY);
    #endregion

    #region Mapping
    /// <summary>
    ///     Comma-separated mapping palette favorites in the form e:ProtoId,t:TileId,d:DecalId.
    /// </summary>
    public static readonly CVarDef<string> MappingPaletteFavorites =
        CVarDef.Create("forge.mapping.palette_favorites", "", CVar.CLIENTONLY | CVar.ARCHIVE);

    /// <summary>
    ///     Comma-separated recently used mapping palette entries (same encoding as favorites).
    /// </summary>
    public static readonly CVarDef<string> MappingPaletteRecents =
        CVarDef.Create("forge.mapping.palette_recents", "", CVar.CLIENTONLY | CVar.ARCHIVE);
    #endregion

    #region Physic
    /// <summary>
    ///     Nudge entities that stay in hard contact with static geometry for a long time (anti-stuck).
    /// </summary>
    public static readonly CVarDef<bool> AutoUnstuckEnabled =
        CVarDef.Create("forge.physics.auto_unstuck", true, CVar.SERVERONLY);

    /// <summary>
    ///     Seconds of continuous static hard contact before a nudge is applied.
    /// </summary>
    public static readonly CVarDef<float> AutoUnstuckAfterSeconds =
        CVarDef.Create("forge.physics.auto_unstuck_after", 10f, CVar.SERVERONLY);

    /// <summary>
    ///     World-space displacement applied when unsticking (meters).
    /// </summary>
    public static readonly CVarDef<float> AutoUnstuckNudge =
        CVarDef.Create("forge.physics.auto_unstuck_nudge", 2f, CVar.SERVERONLY);
    #endregion

    #region POI Capture
    /// <summary>
    ///     Duration of a POI capture operation, in minutes.
    /// </summary>
    public static readonly CVarDef<float> PoiCaptureDurationMinutes =
        CVarDef.Create("forge.poi_capture.duration_minutes", 10f, CVar.SERVERONLY);

    /// <summary>
    ///     Minimum time after a completed capture before a new capture may begin, in hours.
    /// </summary>
    public static readonly CVarDef<float> PoiCaptureRecaptureCooldownHours =
        CVarDef.Create("forge.poi_capture.recapture_cooldown_hours", 1f, CVar.SERVERONLY);

    /// <summary>
    ///     Default radius (in tiles) of the captured POI overlay shown on shuttle radars.
    /// </summary>
    /// <summary>
    ///     Capture zone radius in tiles (≈ meters on radar). Default 1024 matches the
    ///     outer rings on long-range helm radar so the owned POI area is visible.
    ///     Per-grid overrides (e.g. faction bases) may use up to 2048 via YAML.
    /// </summary>
    public static readonly CVarDef<float> PoiCaptureZoneRadiusTiles =
        CVarDef.Create("forge.poi_capture.zone_radius_tiles", 1024f, CVar.SERVERONLY);

    /// <summary>
    ///     Hard cap for POI capture zone radius in tiles (YAML roundstart + marker overrides).
    /// </summary>
    public static readonly CVarDef<float> PoiCaptureZoneRadiusMaxTiles =
        CVarDef.Create("forge.poi_capture.zone_radius_max_tiles", 2048f, CVar.SERVERONLY);

    /// <summary>
    ///     Default interval between POI treasury reward rolls, in minutes.
    ///     Per-treasury override via <c>rewardIntervalMinutes</c> in YAML.
    /// </summary>
    public static readonly CVarDef<float> PoiCaptureRewardIntervalMinutes =
        CVarDef.Create("forge.poi_capture.reward_interval_minutes", 10f, CVar.SERVERONLY);

    /// <summary>
    ///     Fraction of a sale price routed to the owning POI treasury (in addition to sector taxes).
    /// </summary>
    public static readonly CVarDef<float> PoiCaptureSalesTaxRate =
        CVarDef.Create("forge.poi_capture.sales_tax_rate", 0.1f, CVar.SERVERONLY);

    /// <summary>
    ///     Cash a POI earns (reward ticks and sales tax) goes to the owning company's bank instead of the
    ///     physical treasury. Item loot still lands in the treasury.
    /// </summary>
    public static readonly CVarDef<bool> PoiCaptureCashToCompanyBank =
        CVarDef.Create("forge.poi_capture.cash_to_company_bank", true, CVar.SERVERONLY);

    /// <summary>
    ///     Spesos a company earns per held sector hex every <see cref="SectorHoldIncomeIntervalMinutes"/>. 0 disables it.
    /// </summary>
    public static readonly CVarDef<int> SectorHoldIncomePerHex =
        CVarDef.Create("forge.sector.hold_income_per_hex", 500, CVar.SERVERONLY);

    /// <summary>
    ///     Minutes between sector holding payouts.
    /// </summary>
    public static readonly CVarDef<float> SectorHoldIncomeIntervalMinutes =
        CVarDef.Create("forge.sector.hold_income_interval_minutes", 15f, CVar.SERVERONLY);
    #endregion

    #region Pricing
    /// <summary>
    ///     Enables dynamic recipe-based pricing in place of StaticPrice where applicable.
    /// </summary>
    public static readonly CVarDef<bool> DynamicPricingEnabled =
        CVarDef.Create("forge.pricing.dynamic_enabled", true, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    ///     Prototype ID of the active <c>DynamicPricingProfilePrototype</c>.
    /// </summary>
    public static readonly CVarDef<string> DynamicPricingProfile =
        CVarDef.Create("forge.pricing.profile", "ForgeDefaultPricingProfile", CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    ///     Global multiplier applied to recipe-derived base prices.
    /// </summary>
    public static readonly CVarDef<float> DynamicPricingRecipeMultiplier =
        CVarDef.Create("forge.pricing.recipe_cost_multiplier", 1.0f, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    ///     Synchronizes server-calculated dynamic item prices to open vending machine UIs.
    /// </summary>
    public static readonly CVarDef<bool> DynamicPricingVendingSyncEnabled =
        CVarDef.Create("forge.pricing.vending_sync_enabled", true, CVar.SERVERONLY | CVar.ARCHIVE);
    #endregion

    #region TTS
    /// <summary>
    /// URL of the TTS server API.
    /// </summary>
    public static readonly CVarDef<bool> TTSEnabled =
        CVarDef.Create("tts.enabled", false, CVar.SERVER | CVar.REPLICATED | CVar.ARCHIVE);

    /// <summary>
    /// URL of the TTS server API.
    /// </summary>
    public static readonly CVarDef<string> TTSApiUrl =
        CVarDef.Create("tts.api_url", "", CVar.SERVERONLY | CVar.CONFIDENTIAL | CVar.ARCHIVE);

    /// <summary>
    /// Auth token of the TTS server API.
    /// </summary>
    public static readonly CVarDef<string> TTSApiToken =
        CVarDef.Create("tts.api_token", "", CVar.SERVERONLY | CVar.CONFIDENTIAL);

    /// <summary>
    /// Amount of seconds before timeout for API
    /// </summary>
    public static readonly CVarDef<int> TTSApiTimeout =
        CVarDef.Create("tts.api_timeout", 5, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    /// Default volume setting of TTS sound
    /// </summary>
    public static readonly CVarDef<float> TTSVolume =
        CVarDef.Create("tts.volume", 2.5f, CVar.CLIENTONLY | CVar.ARCHIVE);

    /// <summary>
    /// Default volume setting of radio TTS sound
    /// </summary>
    public static readonly CVarDef<float> TTSRadioVolume =
        CVarDef.Create("tts.radio_volume", 0f, CVar.CLIENTONLY | CVar.ARCHIVE);

    /// <summary>
    /// Whether the client wants local TTS playback enabled.
    /// </summary>
    public static readonly CVarDef<bool> LocalTTSEnabled =
        CVarDef.Create("tts.local_enabled", true, CVar.CLIENT | CVar.ARCHIVE | CVar.REPLICATED);

    /// <summary>
    /// Whether the client wants local TTS playback on **Radio event** enabled.
    /// </summary>
    public static readonly CVarDef<bool> LocalRadioTTSEnabled =
        CVarDef.Create("tts.local_radio_enabled", true, CVar.CLIENT | CVar.ARCHIVE | CVar.REPLICATED);

    /// <summary>
    /// Count of in-memory cached tts voice lines.
    /// </summary>
    public static readonly CVarDef<int> TTSMaxCache =
        CVarDef.Create("tts.max_cache", 250, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    /// Tts rate limit values are accounted in periods of this size (seconds).
    /// After the period has passed, the count resets.
    /// </summary>
    public static readonly CVarDef<float> TTSRateLimitPeriod =
        CVarDef.Create("tts.rate_limit_period", 2f, CVar.SERVERONLY);

    /// <summary>
    /// How many tts preview messages are allowed in a single rate limit period.
    /// </summary>
    public static readonly CVarDef<int> TTSRateLimitCount =
        CVarDef.Create("tts.rate_limit_count", 3, CVar.SERVERONLY);
    #endregion

    #region UI
    /// <summary>
    ///     Chat log font size in pixels. Independent from the global UI scale.
    /// </summary>
    public static readonly CVarDef<int> ChatFontSize =
        CVarDef.Create("forge.ui.chat_font_size", 12, CVar.CLIENTONLY | CVar.ARCHIVE);

    /// <summary>
    ///     Examine tooltip font size in pixels. Independent from the global UI scale.
    /// </summary>
    public static readonly CVarDef<int> ExamineFontSize =
        CVarDef.Create("forge.ui.examine_font_size", 12, CVar.CLIENTONLY | CVar.ARCHIVE);

    /// <summary>
    ///     Scale for HUD chrome: hotbar slots, hand slots, and action buttons.
    ///     1 is the default 64px slot size.
    /// </summary>
    public static readonly CVarDef<float> HudScale =
        CVarDef.Create("forge.ui.hud_scale", 1f, CVar.CLIENTONLY | CVar.ARCHIVE);

    /// <summary>
    ///     Scale for bag/belt storage grid tiles. Independent from HUD scale.
    /// </summary>
    public static readonly CVarDef<float> StorageScale =
        CVarDef.Create("forge.ui.storage_scale", 1f, CVar.CLIENTONLY | CVar.ARCHIVE);

    /// <summary>
    ///     Simplified interface for weak computers: the lobby does not load or play an animated background and
    ///     console instruments drop their decorative drawing (brushed metal, fasteners, glass reflections, chamfers).
    /// </summary>
    public static readonly CVarDef<bool> UiSimplified =
        CVarDef.Create("forge.ui.simplified", false, CVar.CLIENTONLY | CVar.ARCHIVE);

    /// <summary>
    ///     Whether the lobby character card is open. Closed by default, so the centre stays clear for the lobby art.
    /// </summary>
    public static readonly CVarDef<bool> LobbyCharacterOpen =
        CVarDef.Create("forge.lobby.character_open", false, CVar.CLIENTONLY | CVar.ARCHIVE);

    /// <summary>
    ///     The last year the New Year clown has greeted this player with, so it comes once a year.
    /// </summary>
    public static readonly CVarDef<int> NewYearGreeted =
        CVarDef.Create("forge.new_year.greeted", 0, CVar.CLIENTONLY | CVar.ARCHIVE);
    #endregion

    #region Other
    /// <summary>
    ///     Controls if the connections queue is enabled
    ///     If enabled plyaers will be added to a queue instead of being kicked after SoftMaxPlayers is reached
    /// </summary>
    public static readonly CVarDef<bool> QueueEnabled =
        CVarDef.Create("queue.enabled", true, CVar.SERVERONLY);

    public static readonly CVarDef<float> StationAiSsdGracePeriod =
        CVarDef.Create("station_ai.ssd_grace_period", 300f, CVar.SERVERONLY);

    /// <summary>
    /// Client volume slider for boarding teleport countdown and arrival sounds.
    /// </summary>
    public static readonly CVarDef<float> BoardingTeleportVolume =
        CVarDef.Create("forge.boarding_teleport_volume", 1f, CVar.CLIENTONLY | CVar.ARCHIVE);

    /// <summary>
    /// Offer item.
    /// </summary>
    public static readonly CVarDef<bool> OfferModeIndicatorsPointShow =
        CVarDef.Create("hud.offer_mode_indicators_point_show", true, CVar.ARCHIVE | CVar.CLIENTONLY);
    #endregion

    #region Drone_Inner_Zone
    /// <summary>
    ///     Radius of the inner worldgen zone (meters from map origin) that procedural drones must flee.
    ///     Must stay in sync with MonoEmptyFallback distanceRange max in basic.yml (36000).
    /// </summary>
    public static readonly CVarDef<float> DroneInnerZoneRadius =
        CVarDef.Create("forge.drone.inner_zone_radius", 36000f, CVar.SERVERONLY);

    /// <summary>
    ///     Minimum seconds after flee starts before a procedural drone grid is deleted.
    /// </summary>
    public static readonly CVarDef<float> DroneInnerZoneFleeDeleteMin =
        CVarDef.Create("forge.drone.inner_zone_flee_delete_min", 10f, CVar.SERVERONLY);

    /// <summary>
    ///     Maximum seconds after flee starts before a procedural drone grid is deleted.
    /// </summary>
    public static readonly CVarDef<float> DroneInnerZoneFleeDeleteMax =
        CVarDef.Create("forge.drone.inner_zone_flee_delete_max", 15f, CVar.SERVERONLY);

    /// <summary>
    ///     Seconds between scans for procedural drones inside the inner worldgen zone.
    /// </summary>
    public static readonly CVarDef<float> DroneInnerZoneCheckInterval =
        CVarDef.Create("forge.drone.inner_zone_check_interval", 15f, CVar.SERVERONLY);

    /// <summary>
    ///     When true, faction bases (СИВ, TSF, Renegades POIs) are placed on the centre of the sector hex they land in,
    ///     so the hex they hold is centred on them instead of the base sitting at its edge.
    /// </summary>
    public static readonly CVarDef<bool> PoiSnapFactionToHex =
        CVarDef.Create("forge.poi.snap_faction_to_hex", true, CVar.SERVERONLY);
    #endregion

    #region Ship demand
    /// <summary>
    ///     Ship prices follow demand, and a bought ship sells for a share of what was paid for it.
    ///     When false, prices are the prototype's and ships sell by appraisal alone.
    /// </summary>
    public static readonly CVarDef<bool> ShipDemandEnabled =
        CVarDef.Create("forge.ship_demand.enabled", true, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    ///     How much of the base price one purchase adds to the ship's price.
    /// </summary>
    public static readonly CVarDef<float> ShipDemandPurchaseStep =
        CVarDef.Create("forge.ship_demand.purchase_step", 0.03f, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    ///     How much of the base price every ship loses at the end of a round.
    ///     Equal to the purchase step, a ship bought once a round keeps its price.
    /// </summary>
    public static readonly CVarDef<float> ShipDemandRoundDecay =
        CVarDef.Create("forge.ship_demand.round_decay", 0.03f, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    ///     Shorter rounds do not lower the prices.
    /// </summary>
    public static readonly CVarDef<float> ShipDemandMinRoundMinutes =
        CVarDef.Create("forge.ship_demand.min_round_minutes", 30f, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    ///     Lowest price of an unwanted ship, as a share of the base price.
    /// </summary>
    public static readonly CVarDef<float> ShipDemandMinMultiplier =
        CVarDef.Create("forge.ship_demand.min_multiplier", 0.75f, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    ///     Highest price of a popular ship, as a share of the base price.
    /// </summary>
    public static readonly CVarDef<float> ShipDemandMaxMultiplier =
        CVarDef.Create("forge.ship_demand.max_multiplier", 1.5f, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    ///     Share of the purchase price lost when selling the most popular ships.
    /// </summary>
    public static readonly CVarDef<float> ShipDemandMinSaleLoss =
        CVarDef.Create("forge.ship_demand.min_sale_loss", 0.15f, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    ///     Share of the purchase price lost when selling the least popular ships.
    /// </summary>
    public static readonly CVarDef<float> ShipDemandMaxSaleLoss =
        CVarDef.Create("forge.ship_demand.max_sale_loss", 0.30f, CVar.SERVERONLY | CVar.ARCHIVE);
    #endregion

    #region Hangar
    /// <summary>
    ///     Enables the account hangar on shipyard consoles: vessels stored there survive between rounds.
    /// </summary>
    public static readonly CVarDef<bool> HangarEnabled =
        CVarDef.Create("forge.hangar.enabled", true, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    ///     Hangar slots per player account (shared by all of the player's characters) without a sponsor tier.
    /// </summary>
    public static readonly CVarDef<int> HangarSlotsDefault =
        CVarDef.Create("forge.hangar.slots_default", 1, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    ///     Hangar slots for sponsors of tier 3 and above.
    /// </summary>
    public static readonly CVarDef<int> HangarSlotsSponsor =
        CVarDef.Create("forge.hangar.slots_sponsor", 2, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    ///     Hangar slots for the top sponsor tier. This tier can also download stored vessel files.
    /// </summary>
    public static readonly CVarDef<int> HangarSlotsSponsorMax =
        CVarDef.Create("forge.hangar.slots_sponsor_max", 3, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    ///     Seconds a player has to wait between two vessel file downloads.
    /// </summary>
    public static readonly CVarDef<float> HangarExportCooldown =
        CVarDef.Create("forge.hangar.export_cooldown", 30f, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>
    ///     Storing a vessel costs this many times its appraisal (the full market value the console appraises,
    ///     before the sale rate). 0 makes storing free.
    /// </summary>
    public static readonly CVarDef<float> HangarStoreFeeMultiplier =
        CVarDef.Create("forge.hangar.store_fee_multiplier", 2.5f, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>Hangar slots of a large company before its hangar project.</summary>
    public static readonly CVarDef<int> HangarCompanySlots =
        CVarDef.Create("forge.hangar.company_slots", 1, CVar.SERVERONLY | CVar.ARCHIVE);

    /// <summary>What the treasury pays to store a hull, in times its appraisal. A project lowers it.</summary>
    public static readonly CVarDef<float> HangarCompanyStoreFeeMultiplier =
        CVarDef.Create("forge.hangar.company_store_fee_multiplier", 2.0f, CVar.SERVERONLY | CVar.ARCHIVE);
    #endregion

    #region Shuttle FTL
    /// <summary>
    ///     Whether a shuttle may bluespace-jump (FTL) to a point on the map it is already on.
    ///     When false only jumps to another map work.
    /// </summary>
    public static readonly CVarDef<bool> FtlSameMapJumps =
        CVarDef.Create("forge.ftl.same_map_jumps", false, CVar.SERVER | CVar.REPLICATED | CVar.ARCHIVE);
    #endregion

    #region Company ranks
    /// <summary>
    ///     Jobs of companies with ranks are granted by their leaders instead of by playtime.
    /// </summary>
    public static readonly CVarDef<bool> CompanyRanks =
        CVarDef.Create("forge.company.ranks", true, CVar.SERVER | CVar.REPLICATED | CVar.ARCHIVE);
    #endregion

    #region Rules changes
    /// <summary>
    ///     Highest <c>forgeRulesChange</c> version this player has closed the popup on.
    /// </summary>
    public static readonly CVarDef<int> RulesChangesSeen =
        CVarDef.Create("forge.rules_changes.seen", 0, CVar.CLIENTONLY | CVar.ARCHIVE);
    #endregion

    /*
     * Xenonid ranks: hours played on a caste for each name prefix.
     */

    public static readonly CVarDef<int> XenoRankTwoHours =
        CVarDef.Create("forge.xeno_rank.bronze_hours", 10, CVar.SERVERONLY);

    public static readonly CVarDef<int> XenoRankThreeHours =
        CVarDef.Create("forge.xeno_rank.silver_hours", 25, CVar.SERVERONLY);

    public static readonly CVarDef<int> XenoRankFourHours =
        CVarDef.Create("forge.xeno_rank.gold_hours", 50, CVar.SERVERONLY);

    public static readonly CVarDef<int> XenoRankFiveHours =
        CVarDef.Create("forge.xeno_rank.platinum_hours", 70, CVar.SERVERONLY);

    public static readonly CVarDef<int> XenoRankSixHours =
        CVarDef.Create("forge.xeno_rank.ruby_hours", 100, CVar.SERVERONLY);

    /*
     * Ship workshop: players draw or pick a hull, pay its materials, and get it in the hangar after a while.
     */

    public static readonly CVarDef<bool> WorkshopEnabled =
        CVarDef.Create("forge.workshop.enabled", true, CVar.SERVERONLY);

    /// <summary>Side of the square a design is drawn in, in tiles. At most 64.</summary>
    public static readonly CVarDef<int> WorkshopMaxSize =
        CVarDef.Create("forge.workshop.max_size", 40, CVar.SERVERONLY);

    public static readonly CVarDef<int> WorkshopMaxDesigns =
        CVarDef.Create("forge.workshop.max_designs", 10, CVar.SERVERONLY);

    /// <summary>Seconds the workshop spends on every tile and entity of a ship, within the two limits below.</summary>
    public static readonly CVarDef<float> WorkshopBuildTimePerPart =
        CVarDef.Create("forge.workshop.build_time_per_part", 1f, CVar.SERVERONLY);

    public static readonly CVarDef<float> WorkshopBuildTimeMin =
        CVarDef.Create("forge.workshop.build_time_min", 60f, CVar.SERVERONLY);

    public static readonly CVarDef<float> WorkshopBuildTimeMax =
        CVarDef.Create("forge.workshop.build_time_max", 1800f, CVar.SERVERONLY);

    /// <summary>Money for a ready ship's blueprint, as a share of the ship's price.</summary>
    public static readonly CVarDef<float> WorkshopBlueprintFee =
        CVarDef.Create("forge.workshop.blueprint_fee", 0.3f, CVar.SERVERONLY);

    /// <summary>Multiplies the money genetics consoles pay for ordered cassettes. 0 turns the orders off.</summary>
    public static readonly CVarDef<float> GeneOrderRewardScale =
        CVarDef.Create("forge.genetics.order_reward_scale", 1f, CVar.SERVERONLY);

    /// <summary>
    ///     Pressure in kPa over which pipes start to give way: twice what a volume pump, the strongest one, can reach.
    ///     Reactors and turbines fill pipes to 13500. 0 turns bursting off.
    /// </summary>
    public static readonly CVarDef<float> PipeBurstPressure =
        CVarDef.Create("forge.atmos.pipe_burst_pressure", 18000f, CVar.SERVERONLY);

    /// <summary>Seconds a pipe holds over <see cref="PipeBurstPressure"/> before it bursts.</summary>
    public static readonly CVarDef<float> PipeBurstTime =
        CVarDef.Create("forge.atmos.pipe_burst_time", 30f, CVar.SERVERONLY);

    #region Living NPCs
    /// <summary>
    ///     Master switch for the Forge living NPC brain. Does not affect HTN mobs.
    /// </summary>
    public static readonly CVarDef<bool> LivingNpcEnabled =
        CVarDef.Create("forge.living_npc.enabled", true, CVar.SERVERONLY);

    /// <summary>
    ///     Maximum living NPC brains processed per tick.
    /// </summary>
    public static readonly CVarDef<int> LivingNpcMaxUpdates =
        CVarDef.Create("forge.living_npc.max_updates", 64, CVar.SERVERONLY);

    /// <summary>
    ///     Sleep living NPCs when no players are within this range.
    /// </summary>
    public static readonly CVarDef<float> LivingNpcPauseDistance =
        CVarDef.Create("forge.living_npc.pause_distance", 28f, CVar.SERVERONLY);
    #endregion
}
