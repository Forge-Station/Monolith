# Notices to a ship crossing a border; a faction may replace them with its own lines taking the same arguments
sector-control-notice-sender = Sector Watch
sector-control-notice-entered = WARNING: entering {$faction} controlled space ({$callsign}).
sector-control-notice-left = Leaving {$faction} controlled space. Now in open space at {$callsign}.

# Sector map: the top-bar button and key, the game menu entry and its window; distance is km from the sector centre
wg-sector-map-button = Sector map
wg-sector-map-button-tooltip = Open the sector map.
ui-options-function-open-sector-map = Open sector map
wg-sector-map-window-title = Sector map
wg-sector-map-centre-on-me = Centre on me
wg-sector-map-whole-sector = Whole sector
wg-sector-map-scale = {$width} km across
wg-sector-map-no-data = No territory data
wg-sector-map-hover-held = {$callsign} ({$distance} km): {$faction}
wg-sector-map-hover-open = {$callsign} ({$distance} km): open space
wg-sector-map-hover-contested = {$callsign} ({$distance} km): contested by {$faction}, {$time}
wg-sector-map-hover-challenged = {$callsign} ({$distance} km): held by {$holder}, challenged by {$faction}, {$time}
wg-sector-map-hover-disputed = {$callsign} ({$distance} km): disputed, {$faction} ships and a player ship are both there
wg-sector-map-hover-retaking = {$callsign} ({$distance} km): held by {$faction}, being retaken, {$time}
wg-sector-map-hover-clearing = {$callsign} ({$distance} km): clearing, drones return in {$time}
wg-sector-map-legend-clearing = Clearing: no drones yet
wg-sector-map-clearing-label = Clearing {$time}
wg-sector-map-legend-disputed = Disputed: timers paused
wg-sector-map-legend-retaking = Being retaken
wg-sector-map-legend-leviathan = Leviathan habitat
wg-sector-map-retake-label = Retaking {$time}

# Sector map hover card for a blip; distance and bearing are from the player, or from the origin when they are not on the map
wg-sector-map-kind-station = Station
wg-sector-map-kind-ship = Ship
wg-sector-map-category-traffic = Traffic
wg-sector-map-category-patrol = Patrol
wg-sector-map-category-threat = Threat
wg-sector-map-category-distress = Distress
wg-sector-map-card-range = {$distance} km, bearing {$bearing}
wg-sector-map-card-range-core = {$distance} km from the sector core, bearing {$bearing}
wg-sector-map-card-held = {$callsign}: held by {$faction}
wg-sector-map-card-open = {$callsign}: open space
wg-sector-map-card-contested = Contested by {$faction}, {$time}
wg-sector-map-card-challenged = {$callsign}: held by {$holder}, challenged by {$faction}, {$time}
wg-sector-map-card-disputed = Disputed with {$faction}: timers paused
wg-sector-map-card-retaking = Being retaken, {$time}
wg-sector-map-card-clearing = Clearing, drones return in {$time}

# wg_sectormap command
cmd-wg_sectormap-desc = Opens or closes the sector map.
cmd-wg_sectormap-help = Usage: {$command}

# wg_sector command
cmd-wg_sector-desc = Shows and edits faction territory on the sector map.
cmd-wg_sector-help = Usage: {$command} status | claim <faction> <q> <r> | free <q> <r> | contest <faction> <q> <r> <minutes> | challenge <faction> <q> <r> <minutes> | clear [faction] | callsign <x> <y>
cmd-wg_sector-hint-sub = Subcommand
cmd-wg_sector-hint-faction = Faction id
cmd-wg_sector-hint-q = Cell q
cmd-wg_sector-hint-r = Cell r
cmd-wg_sector-hint-minutes = Minutes until the contest ends
cmd-wg_sector-hint-challenge-minutes = Minutes until the challenge ends
cmd-wg_sector-hint-x = Map x in metres
cmd-wg_sector-hint-y = Map y in metres
cmd-wg_sector-status-header = Sector control: enabled {$enabled}, map {$map}, cell size {$size} m.
cmd-wg_sector-status-faction = {$faction} ({$name}): {$cells} cells {$callsigns}
cmd-wg_sector-status-contest = Contested {$callsign} by {$faction}, {$seconds} s left.
cmd-wg_sector-status-challenge = Challenged {$callsign} by {$faction}, held by {$holder}, {$seconds} s left.
cmd-wg_sector-status-retake = Retaking {$callsign}, {$seconds} s left.
cmd-wg_sector-claimed = {$faction} now holds {$callsign}.
cmd-wg_sector-claim-failed = {$faction} cannot claim {$callsign}.
cmd-wg_sector-freed = {$callsign} is free.
cmd-wg_sector-not-held = {$callsign} is not held or contested.
cmd-wg_sector-contested = {$faction} contests {$callsign}.
cmd-wg_sector-contest-failed = {$faction} cannot contest {$callsign}.
cmd-wg_sector-challenged = {$faction} challenges {$callsign}.
cmd-wg_sector-challenge-failed = {$faction} cannot challenge {$callsign}.
cmd-wg_sector-bad-minutes = Not a number of minutes: {$arg}
cmd-wg_sector-cleared = Cleared {$count} cells.
cmd-wg_sector-bad-position = Not a position: {$x} {$y}
cmd-wg_sector-callsign = {$callsign} is cell ({$q}, {$r}), centre at {$x} {$y}.
cmd-wg_sector-unknown-faction = Unknown faction: {$faction}
cmd-wg_sector-bad-cell = Not a cell: {$q} {$r}

# Company claim beacons. A researched flatpack, anchored in the sector, paints one hex until it is destroyed.
wg-sector-beacon-name = claim beacon
wg-sector-beacon-desc = Anchor it on a hull or lattice in the sector and activate it. The hex turns your company's colour until the beacon is destroyed.
wg-sector-beacon-immortal-desc = An admin or NPC claim beacon. It ignores damage, and a player beacon cannot paint its hex.
wg-sector-beacon-flatpack-name = claim beacon flatpack
wg-sector-beacon-flatpack-desc = Unpack it with a wrench on a hull or lattice in the sector, then activate the beacon.
wg-sector-beacon-named = {$company} beacon
wg-sector-beacon-verb-activate = Activate
wg-sector-beacon-activated = {$callsign} is held by {$company}.
wg-sector-beacon-occupied = A beacon is already in this hex. Remove it first.
wg-sector-beacon-held = This hex is already held.
wg-sector-beacon-not-in-space = Anchor the beacon on a grid in the sector.
wg-sector-beacon-no-company = You need a company to claim a hex.
wg-sector-beacon-no-faction = That company cannot claim hexes.
wg-sector-beacon-refused = This hex cannot be claimed.
wg-sector-beacon-admin-only = Only an admin can activate this beacon.
wg-sector-beacon-already-on = This beacon is already on.
wg-sector-beacon-examine-on = Holding {$callsign} for {$company}.
wg-sector-beacon-examine-off = Off. Activate it in the sector to claim the hex.
wg-sector-beacon-legend = {$faction}: {$count} {$count ->
    [one] beacon
    *[other] beacons
}
research-technology-sector-beacon = Claim beacons
wg-sector-home-nt = NT sector
wg-sector-beacon-destroyed = {$company} beacon destroyed in {$callsign}.
wg-sector-toll-paid = Paid {$amount} to {$company} for passage through {$callsign}.

# Player beacon factions
wg-sector-faction-aetheriondynamics = Aetherion Dynamics
wg-sector-faction-cerberussurplusprovisions = Cerberus Surplus Provisions
wg-sector-faction-civildefensemilita = Civil Defense Militia
wg-sector-faction-colonial = NanoTrasen
wg-sector-faction-darkmatterenterprises = Dark Matter Enterprises
wg-sector-faction-drakeindustries = Drake Industries
wg-sector-faction-harmonymedicalenterprises = Harmony Medical Enterprises
wg-sector-faction-horizonenergy = Horizon Energy
wg-sector-faction-imperial = Священная Империя Вермиллионов
wg-sector-faction-md = Trauma Team International
wg-sector-faction-mmc = Mieyo Manufacturing Concern
wg-sector-faction-midnightarmsco = Midnight Arms Co.
wg-sector-faction-nexus = Nexus Star Consortium
wg-sector-faction-nosskeeienresearchanddevelopment = Nosske-Eien Research and Development
wg-sector-faction-pdv = PDV
wg-sector-faction-plxcor = PLXCOR
wg-sector-faction-redsailcorsairs = RedSail Corsairs
wg-sector-faction-renegates = Восставшие колонии Ренегатов
wg-sector-faction-steelhammermanufacturing = Steel Hammer Manufacturing
wg-sector-faction-tsf = Транс-Солнечная Федерация
wg-sector-faction-tsfhighcomm = Winter Solstice
wg-sector-faction-techniclogistic = TechnicLogistic
wg-sector-faction-thehive = Улей
wg-sector-faction-thevipergroup = Viper Group
wg-sector-faction-ussp = СССП(К)
wg-sector-faction-ullmanindustries = Ullman Industries
wg-sector-faction-universalstatesofamerica = Universal States of America
wg-sector-faction-wfads = Automated Defense System
wg-sector-faction-wfasf = Astraeus Solar Federation
wg-sector-faction-wfunderground = Underground
wg-sector-faction-blackhawkpmc = Blackhawk Military Contracting
wg-sector-faction-paycheckbratva = Paycheck Bratva
