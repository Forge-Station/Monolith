# Planets

Planets you can fly to, land on and crash into. Each world of the sector's star system that has a Wolfgate surface is
a stack of CE z-levels: an orbit layer, air layers and the ground. Ships hop into orbit from the sector with the
shuttle console's orbit button (an unsanctioned world asks first), descend through the atmosphere on landing
thrusters, lift off again, and land hard, skid, break up or crash when lift is lost. Hulls that stop keeping station
fall out of orbit, and a world's gravity well pulls adrift hulls in from the sector.

The shuttle console's flight panel (`WGOrbitButton`, fed by `WGConsoleOrbitTargetComponent`) shows the flight
phase, lift and power against what flight needs, what holds a landed hull down, and how many thrusters to convert
or add (`CEZLevelsSystem.WgGetLiftAdvice`). Holding ascend on the ground lifts off and holding descend in orbit enters
the atmosphere when no confirm is needed; the buttons do the same. Ordinary thrusters give half thrust below orbit
and landing thrusters full thrust; power draw is the same as in space. The ship previewer estimates the strongest
gravity a vessel lifts off in (`ShipPreviewLift`). The guidebook page is Planet Flight, under Piloting.

Rideable vehicles use the same z-level physics as loose objects, so a hoverbike and its buckled rider leaving a
descending ship move onto the planet layers before the temporary flight map is deleted.

Worlds have day and night, phased weather with thunder, fauna, ambience, terrain on the orbit radar and an approach
cinematic on the hop in; Carcinoma is a quarantined flesh world whose tendrils hold landed hulls down. Lower layers of a planet are drawn smaller
(`WGPlanetView`, the perspective Monolith turned off for other z-levels). Jetpacks only
work in orbit and lattice goes straight onto natural ground. A room built on a planet holds its own air once it has a
floor: bare ground counts as outdoors and keeps the planet's air. Players use landing thruster kits, parachutes and the
planet timepiece. Admins get the Planet Control panel in the Wolfgate admin tab (`planetcontrol`) for sanction, time
of day, weather and gravity, and `wgplanet` to build a star system's worlds.

Entry points: `WGPlanetNetworkSystem` and `WGPlanetRegistrySystem` (the z-level stack per world), `WGOrbitEntrySystem`
(hops in and out of orbit), `WGFlightSystem` with the `CEZLevelsSystem.WG*` partials (flight, liftoff, landing and
crashes), `WGOrbitDecaySystem`, `WGGravityWellSystem`, `WGPlanetWeatherSystem`, `WGParachuteSystem` and
`PlanetControlSystem`. Upstream systems are extended through partials in this module (`CEZLevelsSystem.WG*`,
`ThrusterSystem.WG*`, `ShuttleSystem.WGOrbit`). `WGTerrainAtmosphereSystem` gives every layer with ground a grid
atmosphere that `AtmosphereSystem.WGTerrain` keeps sparse: tiles the layer's biome lays (and what digging turns them
into) are bare ground, treated like tiles off the grid and never tracked until something is built beside them, so
loading terrain costs atmos nothing; `WGTerrainOpenTilesEvent` lets a module name more ground.
`BiomeSystem.WGUnload` unloads planet terrain nobody is near, in place of upstream's unloader, which let go of
almost none of it: untouched biome entities go with their chunk, and the ground under a hull, beside a build or
loaded by hand stays. Ground that is only unloaded still holds up whatever was left on it. `BiomeSystem.WGRoll`
makes a planet's rock spawner rolls in the loader, seeded from the tile, so surface rock unloads too and the same
rock comes back. `BiomeSystem.WGLoad` puts off the far part of a planet load area and loads it nearest first over
the next passes, so an arrival or a flight does not load it all in one tick. A hull that sets down flattens what is
under it as an FTL arrival does, breaks the trees and rock it would rest against (`WgClearLandingObstacles`), and
hurts a mob under it and shoves it clear instead of gibbing it (`ShuttleSystem.WGSetDown`).
Settings are in `PlanetCVars` (`wg.planet_networks`, `wg.planet_terrain_atmos`, `wg.planet_terrain_unload`,
`wg.planet_terrain_load_budget`); ecology and
landing notes and the playtest checklist are in `Docs/_WG/Planets`. `WGBiomeNoiseCacheSystem` keeps one seeded copy
of each biome layer's noise for `SharedBiomeSystem.GetNoise`, which copied it for every tile planets and caverns
generate or sample.

Other modules build on it through `WGDetachedTerrainComponent` (a grid that is ground, not a hull),
`WGLiftoffAttemptEvent`, `WGGridLiftLoadEvent`, `WGPlanetGroundSpawnedEvent`, `WGPlanetLowerLayersEvent` and
`WGPlanetNetworkBuiltEvent` (maps below the ground, kept in `WGPlanetNetworkComponent.LowerLayers`, which
`CEZLevelsSystem.WgClosedToHulls` keeps every hull out of and where an orbital faller is maimed as on the ground) and
`WGOrbitLayerComponent.RadarScars`.

Jetpacks in the atmosphere: a gas jetpack refuses below a world's orbit layer and cuts out if carried down. The
atmospheric jetpack (`WGJetpackAtmospheric`, `WGAtmosphericJetpackComponent`) is the reverse: it burns welding fuel,
flies on the ground and air layers, climbs and descends half a layer a second on the jetpack's ascend and descend
keys, and refuses in orbit, where there is no air to burn. It holds 100 units, burns one a second hovering and two
moving, a quarter more above 1 g, and refuels from any welding fuel tank the way a welder does. Above 1.5 g it will
not lift anyone, so a 3 g world grounds it. An empty tank switches it off mid-air and the wearer falls; a parachute
takes it from there. It flies in a cavern too, and up or down through a hole in the ground, but nowhere else: the
ground overhead is a ceiling (the Caverns `WgSealedAbove`). `WGAtmosphericJetpackSystem` (shared) decides where it lights and refuels it,
`WGAtmosphericJetpackFuelSystem` burns the fuel. John Wolfgate stocks it.

The descent warning raises `WGLiftWarningEvent` with the rigid set's hull and cargo mass, so a module that can restore
lift (CargoLoad, by dropping crates) adds its hint from the same set lift weighs, and `WGGridLiftLoadEvent` carries
cargo weight into lift and gravgen support. The flight panel shows a cargo row with the rigid set's load
(`WGConsoleOrbitTargetComponent.CargoLoad`).

<!-- WOLFGATE-GENERATED START -->
<!-- Generated by python Tools/_WG/Ci/modules.py --write. Don't edit by hand. -->

## Files

### Server

- [`Content.Server/_WG/Planets/Administration/PlanetControlCommand.cs`](Administration/PlanetControlCommand.cs)
- [`Content.Server/_WG/Planets/Administration/PlanetControlSystem.cs`](Administration/PlanetControlSystem.cs)
- [`Content.Server/_WG/Planets/Atmosphere/AtmosphereSystem.WGTerrain.cs`](Atmosphere/AtmosphereSystem.WGTerrain.cs)
- [`Content.Server/_WG/Planets/Atmosphere/WGTerrainAtmosphereComponent.cs`](Atmosphere/WGTerrainAtmosphereComponent.cs)
- [`Content.Server/_WG/Planets/Atmosphere/WGTerrainAtmosphereSystem.cs`](Atmosphere/WGTerrainAtmosphereSystem.cs)
- [`Content.Server/_WG/Planets/Atmosphere/WGTerrainOpenTilesEvent.cs`](Atmosphere/WGTerrainOpenTilesEvent.cs)
- [`Content.Server/_WG/Planets/BiomeSystem.WGLoad.cs`](BiomeSystem.WGLoad.cs)
- [`Content.Server/_WG/Planets/BiomeSystem.WGRoll.cs`](BiomeSystem.WGRoll.cs)
- [`Content.Server/_WG/Planets/BiomeSystem.WGUnload.cs`](BiomeSystem.WGUnload.cs)
- [`Content.Server/_WG/Planets/BiomeSystem.Wolfgate.cs`](BiomeSystem.Wolfgate.cs)
- [`Content.Server/_WG/Planets/CEZLevelsSystem.WGTerrain.cs`](CEZLevelsSystem.WGTerrain.cs)
- [`Content.Server/_WG/Planets/CEZLevelsSystem.Wolfgate.cs`](CEZLevelsSystem.Wolfgate.cs)
- [`Content.Server/_WG/Planets/Commands/WGPlanetCommand.cs`](Commands/WGPlanetCommand.cs)
- [`Content.Server/_WG/Planets/Flight/CEZLevelsSystem.WGFlight.cs`](Flight/CEZLevelsSystem.WGFlight.cs)
- [`Content.Server/_WG/Planets/Flight/CEZLevelsSystem.WGGravityCache.cs`](Flight/CEZLevelsSystem.WGGravityCache.cs)
- [`Content.Server/_WG/Planets/Flight/CEZLevelsSystem.WGLandingClearance.cs`](Flight/CEZLevelsSystem.WGLandingClearance.cs)
- [`Content.Server/_WG/Planets/Flight/CEZLevelsSystem.WGLiftAdvice.cs`](Flight/CEZLevelsSystem.WGLiftAdvice.cs)
- [`Content.Server/_WG/Planets/Flight/CEZLevelsSystem.WGLiftoff.cs`](Flight/CEZLevelsSystem.WGLiftoff.cs)
- [`Content.Server/_WG/Planets/Flight/CEZLevelsSystem.WGVirtualMass.cs`](Flight/CEZLevelsSystem.WGVirtualMass.cs)
- [`Content.Server/_WG/Planets/Flight/MoverController.WGAtmosphere.cs`](Flight/MoverController.WGAtmosphere.cs)
- [`Content.Server/_WG/Planets/Flight/ShuttleSystem.WGSetDown.cs`](Flight/ShuttleSystem.WGSetDown.cs)
- [`Content.Server/_WG/Planets/Flight/ThrusterSystem.WGAtmosphere.cs`](Flight/ThrusterSystem.WGAtmosphere.cs)
- [`Content.Server/_WG/Planets/Flight/ThrusterSystem.WGCrashThrust.cs`](Flight/ThrusterSystem.WGCrashThrust.cs)
- [`Content.Server/_WG/Planets/Flight/ThrusterSystem.WGPowerPulses.cs`](Flight/ThrusterSystem.WGPowerPulses.cs)
- [`Content.Server/_WG/Planets/Flight/WGAtmosphereThrusterComponent.cs`](Flight/WGAtmosphereThrusterComponent.cs)
- [`Content.Server/_WG/Planets/Flight/WGCrashApcFaultComponent.cs`](Flight/WGCrashApcFaultComponent.cs)
- [`Content.Server/_WG/Planets/Flight/WGCrashApcFaultSystem.cs`](Flight/WGCrashApcFaultSystem.cs)
- [`Content.Server/_WG/Planets/Flight/WGCrashFractures.cs`](Flight/WGCrashFractures.cs)
- [`Content.Server/_WG/Planets/Flight/WGCrashImpactComponent.cs`](Flight/WGCrashImpactComponent.cs)
- [`Content.Server/_WG/Planets/Flight/WGCrashThrustComponent.cs`](Flight/WGCrashThrustComponent.cs)
- [`Content.Server/_WG/Planets/Flight/WGFlightAmbienceComponent.cs`](Flight/WGFlightAmbienceComponent.cs)
- [`Content.Server/_WG/Planets/Flight/WGFlightAmbienceSystem.cs`](Flight/WGFlightAmbienceSystem.cs)
- [`Content.Server/_WG/Planets/Flight/WGFlightSystem.Breakup.cs`](Flight/WGFlightSystem.Breakup.cs)
- [`Content.Server/_WG/Planets/Flight/WGFlightSystem.cs`](Flight/WGFlightSystem.cs)
- [`Content.Server/_WG/Planets/Flight/WGFlightSystem.GroundContact.cs`](Flight/WGFlightSystem.GroundContact.cs)
- [`Content.Server/_WG/Planets/Flight/WGFlightSystem.Lattice.cs`](Flight/WGFlightSystem.Lattice.cs)
- [`Content.Server/_WG/Planets/Flight/WGFlightSystem.Scar.cs`](Flight/WGFlightSystem.Scar.cs)
- [`Content.Server/_WG/Planets/Flight/WGFlightSystem.Skid.cs`](Flight/WGFlightSystem.Skid.cs)
- [`Content.Server/_WG/Planets/Flight/WGGridLiftLoadEvent.cs`](Flight/WGGridLiftLoadEvent.cs)
- [`Content.Server/_WG/Planets/Flight/WGLandingThrusterKitComponent.cs`](Flight/WGLandingThrusterKitComponent.cs)
- [`Content.Server/_WG/Planets/Flight/WGLandingThrusterKitSystem.cs`](Flight/WGLandingThrusterKitSystem.cs)
- [`Content.Server/_WG/Planets/Flight/WGLiftoffComponent.cs`](Flight/WGLiftoffComponent.cs)
- [`Content.Server/_WG/Planets/Flight/WGOrbitalMobFallSystem.cs`](Flight/WGOrbitalMobFallSystem.cs)
- [`Content.Server/_WG/Planets/Flight/WGPlanetDragComponent.cs`](Flight/WGPlanetDragComponent.cs)
- [`Content.Server/_WG/Planets/Flight/WGPlanetDragSystem.cs`](Flight/WGPlanetDragSystem.cs)
- [`Content.Server/_WG/Planets/Flight/WGSkidComponent.cs`](Flight/WGSkidComponent.cs)
- [`Content.Server/_WG/Planets/Flight/WGThrustAmbienceSystem.cs`](Flight/WGThrustAmbienceSystem.cs)
- [`Content.Server/_WG/Planets/Infestation/WGCarcinomaInfestationComponent.cs`](Infestation/WGCarcinomaInfestationComponent.cs)
- [`Content.Server/_WG/Planets/Infestation/WGCarcinomaInfestationSystem.cs`](Infestation/WGCarcinomaInfestationSystem.cs)
- [`Content.Server/_WG/Planets/Jetpack/WGAtmosphericJetpackFuelSystem.cs`](Jetpack/WGAtmosphericJetpackFuelSystem.cs)
- [`Content.Server/_WG/Planets/ShuttleSystem.WGOrbit.cs`](ShuttleSystem.WGOrbit.cs)
- [`Content.Server/_WG/Planets/StarSystemMapSystem.Wolfgate.cs`](StarSystemMapSystem.Wolfgate.cs)
- [`Content.Server/_WG/Planets/WGBiomeGrownComponent.cs`](WGBiomeGrownComponent.cs)
- [`Content.Server/_WG/Planets/WGGravityWellSystem.cs`](WGGravityWellSystem.cs)
- [`Content.Server/_WG/Planets/WGGridAudienceSystem.cs`](WGGridAudienceSystem.cs)
- [`Content.Server/_WG/Planets/WGLooseDebrisComponent.cs`](WGLooseDebrisComponent.cs)
- [`Content.Server/_WG/Planets/WGLooseDebrisSystem.cs`](WGLooseDebrisSystem.cs)
- [`Content.Server/_WG/Planets/WGOrbitDecayComponent.cs`](WGOrbitDecayComponent.cs)
- [`Content.Server/_WG/Planets/WGOrbitDecaySystem.cs`](WGOrbitDecaySystem.cs)
- [`Content.Server/_WG/Planets/WGOrbitEntrySystem.Approach.cs`](WGOrbitEntrySystem.Approach.cs)
- [`Content.Server/_WG/Planets/WGOrbitEntrySystem.Atmosphere.cs`](WGOrbitEntrySystem.Atmosphere.cs)
- [`Content.Server/_WG/Planets/WGOrbitEntrySystem.cs`](WGOrbitEntrySystem.cs)
- [`Content.Server/_WG/Planets/WGOrbitEntrySystem.Liftoff.cs`](WGOrbitEntrySystem.Liftoff.cs)
- [`Content.Server/_WG/Planets/WGPlanetBiomassSystem.cs`](WGPlanetBiomassSystem.cs)
- [`Content.Server/_WG/Planets/WGPlanetFaunaSpawnerComponent.cs`](WGPlanetFaunaSpawnerComponent.cs)
- [`Content.Server/_WG/Planets/WGPlanetFaunaSystem.cs`](WGPlanetFaunaSystem.cs)
- [`Content.Server/_WG/Planets/WGPlanetGroundSpawnedEvent.cs`](WGPlanetGroundSpawnedEvent.cs)
- [`Content.Server/_WG/Planets/WGPlanetLowerLayersEvent.cs`](WGPlanetLowerLayersEvent.cs)
- [`Content.Server/_WG/Planets/WGPlanetNetworkBuiltEvent.cs`](WGPlanetNetworkBuiltEvent.cs)
- [`Content.Server/_WG/Planets/WGPlanetNetworkComponent.cs`](WGPlanetNetworkComponent.cs)
- [`Content.Server/_WG/Planets/WGPlanetNetworkSystem.cs`](WGPlanetNetworkSystem.cs)
- [`Content.Server/_WG/Planets/WGPlanetRegistrySystem.cs`](WGPlanetRegistrySystem.cs)
- [`Content.Server/_WG/Planets/WGPlanetTimepieceSystem.cs`](WGPlanetTimepieceSystem.cs)
- [`Content.Server/_WG/Planets/WGPlanetWeatherComponent.cs`](WGPlanetWeatherComponent.cs)
- [`Content.Server/_WG/Planets/WGPlanetWeatherSystem.Admin.cs`](WGPlanetWeatherSystem.Admin.cs)
- [`Content.Server/_WG/Planets/WGPlanetWeatherSystem.cs`](WGPlanetWeatherSystem.cs)
- [`Content.Server/_WG/Planets/WGPlanetWeatherSystem.Daylight.cs`](WGPlanetWeatherSystem.Daylight.cs)
- [`Content.Server/_WG/Planets/WGPlanetWeatherSystem.Storms.cs`](WGPlanetWeatherSystem.Storms.cs)
- [`Content.Server/_WG/Planets/WGPlanetWildlifeComponent.cs`](WGPlanetWildlifeComponent.cs)

### Shared

- [`Content.Shared/_WG/Planets/Administration/PlanetControlEvents.cs`](../../../Content.Shared/_WG/Planets/Administration/PlanetControlEvents.cs)
- [`Content.Shared/_WG/Planets/CESharedZLevelsSystem.Terrain.cs`](../../../Content.Shared/_WG/Planets/CESharedZLevelsSystem.Terrain.cs)
- [`Content.Shared/_WG/Planets/Flight/WGApcRepairDoAfterEvent.cs`](../../../Content.Shared/_WG/Planets/Flight/WGApcRepairDoAfterEvent.cs)
- [`Content.Shared/_WG/Planets/Flight/WGEnterAtmosphereMessage.cs`](../../../Content.Shared/_WG/Planets/Flight/WGEnterAtmosphereMessage.cs)
- [`Content.Shared/_WG/Planets/Flight/WGLandingThrusterComponent.cs`](../../../Content.Shared/_WG/Planets/Flight/WGLandingThrusterComponent.cs)
- [`Content.Shared/_WG/Planets/Flight/WGLiftLostComponent.cs`](../../../Content.Shared/_WG/Planets/Flight/WGLiftLostComponent.cs)
- [`Content.Shared/_WG/Planets/Flight/WGLiftoffAttemptEvent.cs`](../../../Content.Shared/_WG/Planets/Flight/WGLiftoffAttemptEvent.cs)
- [`Content.Shared/_WG/Planets/Jetpack/WGAtmosphericJetpackComponent.cs`](../../../Content.Shared/_WG/Planets/Jetpack/WGAtmosphericJetpackComponent.cs)
- [`Content.Shared/_WG/Planets/Jetpack/WGAtmosphericJetpackSystem.cs`](../../../Content.Shared/_WG/Planets/Jetpack/WGAtmosphericJetpackSystem.cs)
- [`Content.Shared/_WG/Planets/Parachute/WGParachuteComponents.cs`](../../../Content.Shared/_WG/Planets/Parachute/WGParachuteComponents.cs)
- [`Content.Shared/_WG/Planets/Parachute/WGParachuteSystem.cs`](../../../Content.Shared/_WG/Planets/Parachute/WGParachuteSystem.cs)
- [`Content.Shared/_WG/Planets/SharedBiomeSystem.Wolfgate.cs`](../../../Content.Shared/_WG/Planets/SharedBiomeSystem.Wolfgate.cs)
- [`Content.Shared/_WG/Planets/SharedShuttleSystem.Wolfgate.cs`](../../../Content.Shared/_WG/Planets/SharedShuttleSystem.Wolfgate.cs)
- [`Content.Shared/_WG/Planets/WGBiomeKeepComponent.cs`](../../../Content.Shared/_WG/Planets/WGBiomeKeepComponent.cs)
- [`Content.Shared/_WG/Planets/WGBiomeNoiseCacheSystem.cs`](../../../Content.Shared/_WG/Planets/WGBiomeNoiseCacheSystem.cs)
- [`Content.Shared/_WG/Planets/WGConsoleOrbitTargetComponent.cs`](../../../Content.Shared/_WG/Planets/WGConsoleOrbitTargetComponent.cs)
- [`Content.Shared/_WG/Planets/WGDetachedTerrainComponent.cs`](../../../Content.Shared/_WG/Planets/WGDetachedTerrainComponent.cs)
- [`Content.Shared/_WG/Planets/WGOrbitLayerComponent.cs`](../../../Content.Shared/_WG/Planets/WGOrbitLayerComponent.cs)
- [`Content.Shared/_WG/Planets/WGPlanetAmbiencePrototype.cs`](../../../Content.Shared/_WG/Planets/WGPlanetAmbiencePrototype.cs)
- [`Content.Shared/_WG/Planets/WGPlanetApproachComponent.cs`](../../../Content.Shared/_WG/Planets/WGPlanetApproachComponent.cs)
- [`Content.Shared/_WG/Planets/WGPlanetBuiltTilesComponent.cs`](../../../Content.Shared/_WG/Planets/WGPlanetBuiltTilesComponent.cs)
- [`Content.Shared/_WG/Planets/WGPlanetEnvironmentComponent.cs`](../../../Content.Shared/_WG/Planets/WGPlanetEnvironmentComponent.cs)
- [`Content.Shared/_WG/Planets/WGPlanetLayerComponent.cs`](../../../Content.Shared/_WG/Planets/WGPlanetLayerComponent.cs)
- [`Content.Shared/_WG/Planets/WGPlanetOrbitMessages.cs`](../../../Content.Shared/_WG/Planets/WGPlanetOrbitMessages.cs)
- [`Content.Shared/_WG/Planets/WGPlanetRadarSystem.cs`](../../../Content.Shared/_WG/Planets/WGPlanetRadarSystem.cs)
- [`Content.Shared/_WG/Planets/WGPlanetSurfacePrototype.cs`](../../../Content.Shared/_WG/Planets/WGPlanetSurfacePrototype.cs)
- [`Content.Shared/_WG/Planets/WGPlanetTimepieceComponent.cs`](../../../Content.Shared/_WG/Planets/WGPlanetTimepieceComponent.cs)
- [`Content.Shared/_WG/Planets/WGPlanetView.cs`](../../../Content.Shared/_WG/Planets/WGPlanetView.cs)
- [`Content.Shared/_WG/Planets/WGPlanetWeatherPrototype.cs`](../../../Content.Shared/_WG/Planets/WGPlanetWeatherPrototype.cs)
- [`Content.Shared/_WG/Planets/WGSectorPlanetComponent.cs`](../../../Content.Shared/_WG/Planets/WGSectorPlanetComponent.cs)

### Client

- [`Content.Client/_WG/Planets/Administration/PlanetControlSystem.cs`](../../../Content.Client/_WG/Planets/Administration/PlanetControlSystem.cs)
- [`Content.Client/_WG/Planets/Administration/PlanetControlWindow.xaml`](../../../Content.Client/_WG/Planets/Administration/PlanetControlWindow.xaml)
- [`Content.Client/_WG/Planets/Administration/PlanetControlWindow.xaml.cs`](../../../Content.Client/_WG/Planets/Administration/PlanetControlWindow.xaml.cs)
- [`Content.Client/_WG/Planets/ContentAudioSystem.Planets.cs`](../../../Content.Client/_WG/Planets/ContentAudioSystem.Planets.cs)
- [`Content.Client/_WG/Planets/Flight/WGEnterAtmosphereConfirmWindow.xaml`](../../../Content.Client/_WG/Planets/Flight/WGEnterAtmosphereConfirmWindow.xaml)
- [`Content.Client/_WG/Planets/Flight/WGEnterAtmosphereConfirmWindow.xaml.cs`](../../../Content.Client/_WG/Planets/Flight/WGEnterAtmosphereConfirmWindow.xaml.cs)
- [`Content.Client/_WG/Planets/Parachute/WGParachuteVisualsSystem.cs`](../../../Content.Client/_WG/Planets/Parachute/WGParachuteVisualsSystem.cs)
- [`Content.Client/_WG/Planets/ShuttleNavControl.Terrain.cs`](../../../Content.Client/_WG/Planets/ShuttleNavControl.Terrain.cs)
- [`Content.Client/_WG/Planets/WGOrbitButton.cs`](../../../Content.Client/_WG/Planets/WGOrbitButton.cs)
- [`Content.Client/_WG/Planets/WGPlanetAmbienceSystem.cs`](../../../Content.Client/_WG/Planets/WGPlanetAmbienceSystem.cs)
- [`Content.Client/_WG/Planets/WGPlanetApproachOverlay.cs`](../../../Content.Client/_WG/Planets/WGPlanetApproachOverlay.cs)
- [`Content.Client/_WG/Planets/WGPlanetApproachSystem.cs`](../../../Content.Client/_WG/Planets/WGPlanetApproachSystem.cs)
- [`Content.Client/_WG/Planets/WGPlanetTimepieceHud.cs`](../../../Content.Client/_WG/Planets/WGPlanetTimepieceHud.cs)
- [`Content.Client/_WG/Planets/WGPlanetTimepieceHudSystem.cs`](../../../Content.Client/_WG/Planets/WGPlanetTimepieceHudSystem.cs)
- [`Content.Client/_WG/Planets/WGUnsanctionedOrbitConfirmWindow.xaml`](../../../Content.Client/_WG/Planets/WGUnsanctionedOrbitConfirmWindow.xaml)
- [`Content.Client/_WG/Planets/WGUnsanctionedOrbitConfirmWindow.xaml.cs`](../../../Content.Client/_WG/Planets/WGUnsanctionedOrbitConfirmWindow.xaml.cs)

### Integration tests

- [`Content.IntegrationTests/Tests/_WG/Planets/AtmosphereThrusterTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/AtmosphereThrusterTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/AtmosphericJetpackTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/AtmosphericJetpackTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/AudioExhaustionTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/AudioExhaustionTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/BiomeNoiseCacheTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/BiomeNoiseCacheTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/CarcinomaInfestationTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/CarcinomaInfestationTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/CarcinomaTendrilAttackTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/CarcinomaTendrilAttackTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/CrashApcFaultTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/CrashApcFaultTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/CrashAudioTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/CrashAudioTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/CrashBreakupFallTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/CrashBreakupFallTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/CrashThrustTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/CrashThrustTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/CrashVehicleFallTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/CrashVehicleFallTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/FlightAudioLoadTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/FlightAudioLoadTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/FlightReadinessTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/FlightReadinessTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/FlightSafetyTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/FlightSafetyTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/FlightTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/FlightTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/GroundContactTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/GroundContactTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/KyphrusPlanetsTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/KyphrusPlanetsTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/LiftoffTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/LiftoffTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/OrbitalMobFallTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/OrbitalMobFallTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/OrbitArrivalTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/OrbitArrivalTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/OrbitBeaconPinTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/OrbitBeaconPinTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/OrbitDecayTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/OrbitDecayTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/OrbitEntryTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/OrbitEntryTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/ParachuteTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/ParachuteTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/PlanetAmbiencePlaybackTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/PlanetAmbiencePlaybackTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/PlanetAmbiencePrototypeTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/PlanetAmbiencePrototypeTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/PlanetDragTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/PlanetDragTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/PlanetDroneBeltTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/PlanetDroneBeltTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/PlanetEcologyLifecycleTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/PlanetEcologyLifecycleTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/PlanetEcologyTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/PlanetEcologyTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/PlanetFixture.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/PlanetFixture.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/PlanetNetworkTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/PlanetNetworkTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/PlanetOreMarkerTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/PlanetOreMarkerTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/PlanetPopulationTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/PlanetPopulationTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/PlanetPrototypeTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/PlanetPrototypeTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/PlanetRadarDrawingTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/PlanetRadarDrawingTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/PlanetRadarTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/PlanetRadarTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/PlanetTimepieceTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/PlanetTimepieceTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/PlanetWeatherTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/PlanetWeatherTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/SectorBodyPinTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/SectorBodyPinTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/SetDownTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/SetDownTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/StructuralCrashTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/StructuralCrashTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/TerrainAtmosphereTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/TerrainAtmosphereTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/TerrainLoadTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/TerrainLoadTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/TerrainUnloadTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/TerrainUnloadTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/ThrustAmbienceTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/ThrustAmbienceTest.cs)
- [`Content.IntegrationTests/Tests/_WG/Planets/ZLevelJumpTest.cs`](../../../Content.IntegrationTests/Tests/_WG/Planets/ZLevelJumpTest.cs)

### Prototypes

- [`Resources/Prototypes/_WG/Planets/biomes.yml`](../../../Resources/Prototypes/_WG/Planets/biomes.yml)
- [`Resources/Prototypes/_WG/Planets/carcinoma.yml`](../../../Resources/Prototypes/_WG/Planets/carcinoma.yml)
- [`Resources/Prototypes/_WG/Planets/carcinoma_regions.yml`](../../../Resources/Prototypes/_WG/Planets/carcinoma_regions.yml)
- [`Resources/Prototypes/_WG/Planets/crash_effects.yml`](../../../Resources/Prototypes/_WG/Planets/crash_effects.yml)
- [`Resources/Prototypes/_WG/Planets/entities.yml`](../../../Resources/Prototypes/_WG/Planets/entities.yml)
- [`Resources/Prototypes/_WG/Planets/fauna.yml`](../../../Resources/Prototypes/_WG/Planets/fauna.yml)
- [`Resources/Prototypes/_WG/Planets/flight.yml`](../../../Resources/Prototypes/_WG/Planets/flight.yml)
- [`Resources/Prototypes/_WG/Planets/flight_alerts.yml`](../../../Resources/Prototypes/_WG/Planets/flight_alerts.yml)
- [`Resources/Prototypes/_WG/Planets/guidebook.yml`](../../../Resources/Prototypes/_WG/Planets/guidebook.yml)
- [`Resources/Prototypes/_WG/Planets/infestation.yml`](../../../Resources/Prototypes/_WG/Planets/infestation.yml)
- [`Resources/Prototypes/_WG/Planets/jetpack.yml`](../../../Resources/Prototypes/_WG/Planets/jetpack.yml)
- [`Resources/Prototypes/_WG/Planets/kyphrus_planets.yml`](../../../Resources/Prototypes/_WG/Planets/kyphrus_planets.yml)
- [`Resources/Prototypes/_WG/Planets/lathe_recipes.yml`](../../../Resources/Prototypes/_WG/Planets/lathe_recipes.yml)
- [`Resources/Prototypes/_WG/Planets/open_biomes.yml`](../../../Resources/Prototypes/_WG/Planets/open_biomes.yml)
- [`Resources/Prototypes/_WG/Planets/parachute.yml`](../../../Resources/Prototypes/_WG/Planets/parachute.yml)
- [`Resources/Prototypes/_WG/Planets/planet_ambience.yml`](../../../Resources/Prototypes/_WG/Planets/planet_ambience.yml)
- [`Resources/Prototypes/_WG/Planets/planet_surfaces.yml`](../../../Resources/Prototypes/_WG/Planets/planet_surfaces.yml)
- [`Resources/Prototypes/_WG/Planets/planet_weather.yml`](../../../Resources/Prototypes/_WG/Planets/planet_weather.yml)
- [`Resources/Prototypes/_WG/Planets/planets.yml`](../../../Resources/Prototypes/_WG/Planets/planets.yml)
- [`Resources/Prototypes/_WG/Planets/timepiece.yml`](../../../Resources/Prototypes/_WG/Planets/timepiece.yml)

### Localization

- [`Resources/Locale/en-US/_WG/Planets/carcinoma.ftl`](../../../Resources/Locale/en-US/_WG/Planets/carcinoma.ftl)
- [`Resources/Locale/en-US/_WG/Planets/flight.ftl`](../../../Resources/Locale/en-US/_WG/Planets/flight.ftl)
- [`Resources/Locale/en-US/_WG/Planets/guidebook.ftl`](../../../Resources/Locale/en-US/_WG/Planets/guidebook.ftl)
- [`Resources/Locale/en-US/_WG/Planets/infestation.ftl`](../../../Resources/Locale/en-US/_WG/Planets/infestation.ftl)
- [`Resources/Locale/en-US/_WG/Planets/jetpack.ftl`](../../../Resources/Locale/en-US/_WG/Planets/jetpack.ftl)
- [`Resources/Locale/en-US/_WG/Planets/kyphrus.ftl`](../../../Resources/Locale/en-US/_WG/Planets/kyphrus.ftl)
- [`Resources/Locale/en-US/_WG/Planets/liftoff.ftl`](../../../Resources/Locale/en-US/_WG/Planets/liftoff.ftl)
- [`Resources/Locale/en-US/_WG/Planets/parachute.ftl`](../../../Resources/Locale/en-US/_WG/Planets/parachute.ftl)
- [`Resources/Locale/en-US/_WG/Planets/planets.ftl`](../../../Resources/Locale/en-US/_WG/Planets/planets.ftl)
- [`Resources/Locale/en-US/_WG/Planets/radar.ftl`](../../../Resources/Locale/en-US/_WG/Planets/radar.ftl)
- [`Resources/Locale/en-US/_WG/Planets/timepiece.ftl`](../../../Resources/Locale/en-US/_WG/Planets/timepiece.ftl)
- [`Resources/Locale/en-US/_WG/Planets/weather.ftl`](../../../Resources/Locale/en-US/_WG/Planets/weather.ftl)

### Textures

- [`Resources/Textures/_WG/Planets/Effects/parachute_canopy.rsi/`](../../../Resources/Textures/_WG/Planets/Effects/parachute_canopy.rsi/)
- [`Resources/Textures/_WG/Planets/Effects/thunderbolt.rsi/`](../../../Resources/Textures/_WG/Planets/Effects/thunderbolt.rsi/)
- [`Resources/Textures/_WG/Planets/Effects/weather_tg.rsi/`](../../../Resources/Textures/_WG/Planets/Effects/weather_tg.rsi/)
- [`Resources/Textures/_WG/Planets/Objects/jetpack_atmospheric.rsi/`](../../../Resources/Textures/_WG/Planets/Objects/jetpack_atmospheric.rsi/)
- [`Resources/Textures/_WG/Planets/Objects/parachute.rsi/`](../../../Resources/Textures/_WG/Planets/Objects/parachute.rsi/)
- [`Resources/Textures/_WG/Planets/Structures/flesh_trees.rsi/`](../../../Resources/Textures/_WG/Planets/Structures/flesh_trees.rsi/)

### Audio

- [`Resources/Audio/_WG/Planets/Flight/atmo_wind.ogg`](../../../Resources/Audio/_WG/Planets/Flight/atmo_wind.ogg)
- [`Resources/Audio/_WG/Planets/Flight/attributions.yml`](../../../Resources/Audio/_WG/Planets/Flight/attributions.yml)
- [`Resources/Audio/_WG/Planets/Flight/crash10.ogg`](../../../Resources/Audio/_WG/Planets/Flight/crash10.ogg)
- [`Resources/Audio/_WG/Planets/Flight/crash11.ogg`](../../../Resources/Audio/_WG/Planets/Flight/crash11.ogg)
- [`Resources/Audio/_WG/Planets/Flight/crash12.ogg`](../../../Resources/Audio/_WG/Planets/Flight/crash12.ogg)
- [`Resources/Audio/_WG/Planets/Flight/crash3.ogg`](../../../Resources/Audio/_WG/Planets/Flight/crash3.ogg)
- [`Resources/Audio/_WG/Planets/Flight/crash4.ogg`](../../../Resources/Audio/_WG/Planets/Flight/crash4.ogg)
- [`Resources/Audio/_WG/Planets/Flight/dont_sink.ogg`](../../../Resources/Audio/_WG/Planets/Flight/dont_sink.ogg)
- [`Resources/Audio/_WG/Planets/Flight/fall_rumble.ogg`](../../../Resources/Audio/_WG/Planets/Flight/fall_rumble.ogg)
- [`Resources/Audio/_WG/Planets/Flight/ground_grind_loop.ogg`](../../../Resources/Audio/_WG/Planets/Flight/ground_grind_loop.ogg)
- [`Resources/Audio/_WG/Planets/Flight/hard_landing.ogg`](../../../Resources/Audio/_WG/Planets/Flight/hard_landing.ogg)
- [`Resources/Audio/_WG/Planets/Flight/lift_lost.ogg`](../../../Resources/Audio/_WG/Planets/Flight/lift_lost.ogg)
- [`Resources/Audio/_WG/Planets/Flight/pull_up.ogg`](../../../Resources/Audio/_WG/Planets/Flight/pull_up.ogg)
- [`Resources/Audio/_WG/Planets/Flight/sink_rate.ogg`](../../../Resources/Audio/_WG/Planets/Flight/sink_rate.ogg)
- [`Resources/Audio/_WG/Planets/Flight/skid.ogg`](../../../Resources/Audio/_WG/Planets/Flight/skid.ogg)
- [`Resources/Audio/_WG/Planets/Flight/takeoff.ogg`](../../../Resources/Audio/_WG/Planets/Flight/takeoff.ogg)
- [`Resources/Audio/_WG/Planets/Flight/terrain.ogg`](../../../Resources/Audio/_WG/Planets/Flight/terrain.ogg)
- [`Resources/Audio/_WG/Planets/Flight/thrust_loop.ogg`](../../../Resources/Audio/_WG/Planets/Flight/thrust_loop.ogg)
- [`Resources/Audio/_WG/Planets/Flight/too_low_terrain.ogg`](../../../Resources/Audio/_WG/Planets/Flight/too_low_terrain.ogg)
- [`Resources/Audio/_WG/Planets/Weather/attributions.yml`](../../../Resources/Audio/_WG/Planets/Weather/attributions.yml)
- [`Resources/Audio/_WG/Planets/Weather/rain_end.ogg`](../../../Resources/Audio/_WG/Planets/Weather/rain_end.ogg)
- [`Resources/Audio/_WG/Planets/Weather/rain_mid.ogg`](../../../Resources/Audio/_WG/Planets/Weather/rain_mid.ogg)
- [`Resources/Audio/_WG/Planets/Weather/rain_start.ogg`](../../../Resources/Audio/_WG/Planets/Weather/rain_start.ogg)
- [`Resources/Audio/_WG/Planets/Weather/thunder_1.ogg`](../../../Resources/Audio/_WG/Planets/Weather/thunder_1.ogg)
- [`Resources/Audio/_WG/Planets/Weather/thunder_2.ogg`](../../../Resources/Audio/_WG/Planets/Weather/thunder_2.ogg)
- [`Resources/Audio/_WG/Planets/Worlds/aerumna/aerumna_ambience_loop_1.ogg`](../../../Resources/Audio/_WG/Planets/Worlds/aerumna/aerumna_ambience_loop_1.ogg)
- [`Resources/Audio/_WG/Planets/Worlds/aerumna/aerumna_ambience_loop_2.ogg`](../../../Resources/Audio/_WG/Planets/Worlds/aerumna/aerumna_ambience_loop_2.ogg)
- [`Resources/Audio/_WG/Planets/Worlds/aerumna/aerumna_ambience_loop_3.ogg`](../../../Resources/Audio/_WG/Planets/Worlds/aerumna/aerumna_ambience_loop_3.ogg)
- [`Resources/Audio/_WG/Planets/Worlds/aerumna/aerumna_ambience_loop_4.ogg`](../../../Resources/Audio/_WG/Planets/Worlds/aerumna/aerumna_ambience_loop_4.ogg)
- [`Resources/Audio/_WG/Planets/Worlds/aerumna/aerumna_random_sound_1.ogg`](../../../Resources/Audio/_WG/Planets/Worlds/aerumna/aerumna_random_sound_1.ogg)
- [`Resources/Audio/_WG/Planets/Worlds/aerumna/aerumna_random_sound_2.ogg`](../../../Resources/Audio/_WG/Planets/Worlds/aerumna/aerumna_random_sound_2.ogg)
- [`Resources/Audio/_WG/Planets/Worlds/aerumna/aerumna_random_sound_3.ogg`](../../../Resources/Audio/_WG/Planets/Worlds/aerumna/aerumna_random_sound_3.ogg)
- [`Resources/Audio/_WG/Planets/Worlds/aerumna/aerumna_random_sound_4.ogg`](../../../Resources/Audio/_WG/Planets/Worlds/aerumna/aerumna_random_sound_4.ogg)
- [`Resources/Audio/_WG/Planets/Worlds/aerumna/attributions.yml`](../../../Resources/Audio/_WG/Planets/Worlds/aerumna/attributions.yml)
- [`Resources/Audio/_WG/Planets/Worlds/asclepiu/asclepiu_ambience_day_loop_1.ogg`](../../../Resources/Audio/_WG/Planets/Worlds/asclepiu/asclepiu_ambience_day_loop_1.ogg)
- [`Resources/Audio/_WG/Planets/Worlds/asclepiu/asclepiu_ambience_night_loop_1.ogg`](../../../Resources/Audio/_WG/Planets/Worlds/asclepiu/asclepiu_ambience_night_loop_1.ogg)
- [`Resources/Audio/_WG/Planets/Worlds/asclepiu/attributions.yml`](../../../Resources/Audio/_WG/Planets/Worlds/asclepiu/attributions.yml)
- [`Resources/Audio/_WG/Planets/Worlds/carcinoma/anchoring_tendril_loop.ogg`](../../../Resources/Audio/_WG/Planets/Worlds/carcinoma/anchoring_tendril_loop.ogg)
- [`Resources/Audio/_WG/Planets/Worlds/carcinoma/attributions.yml`](../../../Resources/Audio/_WG/Planets/Worlds/carcinoma/attributions.yml)
- [`Resources/Audio/_WG/Planets/Worlds/carcinoma/carcinoma_ambience_day_loop_2.ogg`](../../../Resources/Audio/_WG/Planets/Worlds/carcinoma/carcinoma_ambience_day_loop_2.ogg)
- [`Resources/Audio/_WG/Planets/Worlds/carcinoma/carcinoma_ambience_night_loop_1.ogg`](../../../Resources/Audio/_WG/Planets/Worlds/carcinoma/carcinoma_ambience_night_loop_1.ogg)
- [`Resources/Audio/_WG/Planets/Worlds/carcinoma/carcinoma_ambience_night_loop_2.ogg`](../../../Resources/Audio/_WG/Planets/Worlds/carcinoma/carcinoma_ambience_night_loop_2.ogg)
- [`Resources/Audio/_WG/Planets/Worlds/carcinoma/carcinoma_random_sound_1.ogg`](../../../Resources/Audio/_WG/Planets/Worlds/carcinoma/carcinoma_random_sound_1.ogg)
- [`Resources/Audio/_WG/Planets/Worlds/carcinoma/carcinoma_random_sound_2.ogg`](../../../Resources/Audio/_WG/Planets/Worlds/carcinoma/carcinoma_random_sound_2.ogg)
- [`Resources/Audio/_WG/Planets/Worlds/carcinoma/carcinoma_random_sound_3.ogg`](../../../Resources/Audio/_WG/Planets/Worlds/carcinoma/carcinoma_random_sound_3.ogg)
- [`Resources/Audio/_WG/Planets/Worlds/carcinoma/carcinoma_random_sound_night_1.ogg`](../../../Resources/Audio/_WG/Planets/Worlds/carcinoma/carcinoma_random_sound_night_1.ogg)
- [`Resources/Audio/_WG/Planets/Worlds/carcinoma/carcinoma_random_sound_night_2.ogg`](../../../Resources/Audio/_WG/Planets/Worlds/carcinoma/carcinoma_random_sound_night_2.ogg)
- [`Resources/Audio/_WG/Planets/Worlds/carcinoma/carcinoma_random_sound_night_3.ogg`](../../../Resources/Audio/_WG/Planets/Worlds/carcinoma/carcinoma_random_sound_night_3.ogg)
- [`Resources/Audio/_WG/Planets/Worlds/carcinoma/tendril_deploy_1.ogg`](../../../Resources/Audio/_WG/Planets/Worlds/carcinoma/tendril_deploy_1.ogg)
- [`Resources/Audio/_WG/Planets/Worlds/carcinoma/tendril_deploy_2.ogg`](../../../Resources/Audio/_WG/Planets/Worlds/carcinoma/tendril_deploy_2.ogg)
- [`Resources/Audio/_WG/Planets/Worlds/carcinoma/tendril_deploy_3.ogg`](../../../Resources/Audio/_WG/Planets/Worlds/carcinoma/tendril_deploy_3.ogg)
- [`Resources/Audio/_WG/Planets/Worlds/fervidus/attributions.yml`](../../../Resources/Audio/_WG/Planets/Worlds/fervidus/attributions.yml)
- [`Resources/Audio/_WG/Planets/Worlds/fervidus/fervidus_ambience_loop_1.ogg`](../../../Resources/Audio/_WG/Planets/Worlds/fervidus/fervidus_ambience_loop_1.ogg)
- [`Resources/Audio/_WG/Planets/Worlds/fervidus/fervidus_ambience_loop_2.ogg`](../../../Resources/Audio/_WG/Planets/Worlds/fervidus/fervidus_ambience_loop_2.ogg)
- [`Resources/Audio/_WG/Planets/Worlds/fervidus/fervidus_ambience_loop_3.ogg`](../../../Resources/Audio/_WG/Planets/Worlds/fervidus/fervidus_ambience_loop_3.ogg)
- [`Resources/Audio/_WG/Planets/Worlds/fervidus/fervidus_ambience_loop_4.ogg`](../../../Resources/Audio/_WG/Planets/Worlds/fervidus/fervidus_ambience_loop_4.ogg)
- [`Resources/Audio/_WG/Planets/Worlds/merak/attributions.yml`](../../../Resources/Audio/_WG/Planets/Worlds/merak/attributions.yml)
- [`Resources/Audio/_WG/Planets/Worlds/merak/merak_ambience_day_loop_1.ogg`](../../../Resources/Audio/_WG/Planets/Worlds/merak/merak_ambience_day_loop_1.ogg)
- [`Resources/Audio/_WG/Planets/Worlds/merak/merak_ambience_night_loop_1.ogg`](../../../Resources/Audio/_WG/Planets/Worlds/merak/merak_ambience_night_loop_1.ogg)
- [`Resources/Audio/_WG/Planets/Worlds/thrascias/attributions.yml`](../../../Resources/Audio/_WG/Planets/Worlds/thrascias/attributions.yml)
- [`Resources/Audio/_WG/Planets/Worlds/thrascias/thracias_ambience_loop_1.ogg`](../../../Resources/Audio/_WG/Planets/Worlds/thrascias/thracias_ambience_loop_1.ogg)
- [`Resources/Audio/_WG/Planets/Worlds/thrascias/thracias_ambience_loop_2.ogg`](../../../Resources/Audio/_WG/Planets/Worlds/thrascias/thracias_ambience_loop_2.ogg)

### Guidebook

- [`Resources/ServerInfo/_WG/Planets/Guidebook/PlanetFlight.xml`](../../../Resources/ServerInfo/_WG/Planets/Guidebook/PlanetFlight.xml)

### Tools

- [`Tools/_WG/Planets/gen_flight_placeholders.py`](../../../Tools/_WG/Planets/gen_flight_placeholders.py)

### Docs

- [`Docs/_WG/Planets/PLANET_ECOLOGY.md`](../../../Docs/_WG/Planets/PLANET_ECOLOGY.md)
- [`Docs/_WG/Planets/PLAYTEST_CHECKLIST.md`](../../../Docs/_WG/Planets/PLAYTEST_CHECKLIST.md)
- [`Docs/_WG/Planets/SHIP_LANDING_ASSESSMENT.md`](../../../Docs/_WG/Planets/SHIP_LANDING_ASSESSMENT.md)
- [`Docs/_WG/Planets/ship_landing_measurements.json`](../../../Docs/_WG/Planets/ship_landing_measurements.json)

## Non-modular edits

- [`Content.Client/_CE/ZLevels/Core/Overlays/CEZLevelShadowOverlay.cs`](../../../Content.Client/_CE/ZLevels/Core/Overlays/CEZLevelShadowOverlay.cs): orbit is above the atmosphere, not a storey up.
- [`Content.Client/_CE/ZLevels/Core/ScalingViewport.CEZLevels.cs`](../../../Content.Client/_CE/ZLevels/Core/ScalingViewport.CEZLevels.cs): a planet's layers keep the perspective Monolith turned off
- [`Content.Client/_FarHorizons/StarSystem/PlanetOverlay.cs`](../../../Content.Client/_FarHorizons/StarSystem/PlanetOverlay.cs): public (was private), so the planet approach can draw the very same body over the orbit hop.
- [`Content.Client/_Mono/Audio/AudioEchoSystem.cs`](../../../Content.Client/_Mono/Audio/AudioEchoSystem.cs)
  - a ray from a non-finite position is not cast, since a NaN crashes the client.
  - never hand MathF.Sign a NaN.
- [`Content.Client/Audio/ContentAudioSystem.AmbientMusic.cs`](../../../Content.Client/Audio/ContentAudioSystem.AmbientMusic.cs)
  - planet soundscapes replace ordinary ambient music.
  - no ordinary ambient music on a planet, whether a biome, grid, timer or combat-exit request asked.
- [`Content.Client/Light/RoofOverlay.cs`](../../../Content.Client/Light/RoofOverlay.cs)
  - the open-grating check below reads tile definitions.
  - open grating is no roof.
- [`Content.Client/Movement/Systems/FloorOcclusionSystem.cs`](../../../Content.Client/Movement/Systems/FloorOcclusionSystem.cs): a new entity's state lands before its sprite initialises; startup sets the shader.
- [`Content.Client/Shuttles/UI/NavScreen.xaml`](../../../Content.Client/Shuttles/UI/NavScreen.xaml): enter/leave planet orbit, which needs no FTL drive (xmlns:wg above).
- [`Content.Client/Shuttles/UI/NavScreen.xaml.cs`](../../../Content.Client/Shuttles/UI/NavScreen.xaml.cs)
  - the orbit button reads its state off the console entity.
  - the flight panel's phase replaces the coarse status over a planet.
- [`Content.Client/Shuttles/UI/ShuttleNavControl.xaml.cs`](../../../Content.Client/Shuttles/UI/ShuttleNavControl.xaml.cs)
  - retain the moving origin while panned.
  - a map-pinned radar must follow travel to another map.
  - terrain toggle overlays the radar, not the settings column.
  - a grid's map can change between BUI updates (FTL / planet layer travel).
  - cached planetary terrain beneath radar contacts.
- [`Content.Server/_CE/ZLevels/Core/CEZGroundFrictionController.cs`](../../_CE/ZLevels/Core/CEZGroundFrictionController.cs)
  - crash skids slide before regaining ordinary parked-hull grip.
  - detached crash sections can yaw while skidding, then regain normal parked grip.
- [`Content.Server/_CE/ZLevels/Core/CEZLevelsSystem.Gravity.cs`](../../_CE/ZLevels/Core/CEZLevelsSystem.Gravity.cs)
  - over a planet only landing thrusters lift.
  - landing thrusters are the planet-side lift.
  - grids parked on a planet orbit layer never fall.
  - sets level with each other met on an earlier tick.
  - partial landing-thruster lift slows the sink, and this is where lift lost begins.
  - the sink uses the lift-adjusted gravity.
  - planetary landings can clear, land hard, break up or skid instead of only crashing.
  - leave clearance around planetary impact wrecks.
  - a lift-lost hull that touched down slowly enough lands hard and skids instead of exploding.
  - survivable ship breakup.
  - a crash with planar speed left ploughs on instead of stopping dead.
  - one crash, one bang.
  - a comma for the added silent argument.
  - only one blast of a crash plays its sound.
  - cargo virtual mass counts against pooled lift.
  - same virtual mass the lift check uses, so the readout agrees.
- [`Content.Server/_CE/ZLevels/Core/CEZLevelsSystem.GroundFriction.cs`](../../_CE/ZLevels/Core/CEZLevelsSystem.GroundFriction.cs): a crash skid scales down the landed body's tile friction instead of adding drag.
- [`Content.Server/_CE/ZLevels/Core/CEZLevelsSystem.PilotControl.cs`](../../_CE/ZLevels/Core/CEZLevelsSystem.PilotControl.cs)
  - the liftoff latch needs the pilot.
  - grounded ascend engages liftoff; airborne input keeps CE's normal control.
  - descend from orbit enters the atmosphere only when no confirm is needed.
  - a console latch feeds the same CE takeoff spool and flight integrator.
  - the climb is scaled by the maneuvering factor below.
  - only thrust left after hovering can climb.
  - planetary lift replaces, rather than supplements, the station gravgen gate.
  - pilots can't descend below a planet's ground.
- [`Content.Server/_CE/ZLevels/Core/CEZLevelsSystem.Transit.cs`](../../_CE/ZLevels/Core/CEZLevelsSystem.Transit.cs)
  - a grid on a planet orbit layer holds its height instead of sinking.
  - hulls leave orbit through transit and never hop below ground.
  - riders' contacts with the old map must not survive the move.
  - hulls never descend below a planet's ground.
  - a held climb pops out into a planet's orbit layer instead of pinning under it.
  - a descending convoy lands on the ground instead of hopping below it.
  - a hull that sets down breaks the trees and rocks it would rest against
- [`Content.Server/_CE/ZLevels/Core/CEZLevelsSystem.View.cs`](../../_CE/ZLevels/Core/CEZLevelsSystem.View.cs): a planet's lower layers are drawn smaller, so their eyes see wider
- [`Content.Server/_CE/ZLevels/Core/CEZLevelsSystem.WallCollision.cs`](../../_CE/ZLevels/Core/CEZLevelsSystem.WallCollision.cs): a skidding hull flattens obstacles instead of bouncing.
- [`Content.Server/_FarHorizons/StarSystem/StarSystemMapSystem.cs`](../../_FarHorizons/StarSystem/StarSystemMapSystem.cs)
  - keep the star off hulls that arrive on top of it.
  - register sector bodies that have a Wolfgate surface.
- [`Content.Server/Atmos/EntitySystems/AtmosphereSystem.API.cs`](../../Atmos/EntitySystems/AtmosphereSystem.API.cs): bare planet ground nobody built on isn't tracked
- [`Content.Server/Atmos/EntitySystems/AtmosphereSystem.Processing.cs`](../../Atmos/EntitySystems/AtmosphereSystem.Processing.cs)
  - bare planet ground keeps no map tile alive
  - bare planet ground shares the map's air, like a tile off the grid
  - a tile built on a planet starts with the air around it, not a vacuum
- [`Content.Server/Atmos/EntitySystems/AtmosphereSystem.Utils.cs`](../../Atmos/EntitySystems/AtmosphereSystem.Utils.cs): bare planet ground is off the atmos grid but still carries walls
- [`Content.Server/Chemistry/TileReactions/CreateEntityTileReaction.cs`](../../Chemistry/TileReactions/CreateEntityTileReaction.cs): spilled chimera blood cannot seed an unbounded planetary hive.
- [`Content.Server/Explosion/EntitySystems/ExplosionSystem.cs`](../../Explosion/EntitySystems/ExplosionSystem.cs)
  - silent parameter, see QueuedExplosion.Silent.
  - one audible contributor is enough to make the merged blast audible.
  - carries the silent flag into the queued explosion.
  - a silent blast still carves its crater, it just does not shake, push or sound.
  - upstream sound, re-indented under the silent guard above.
- [`Content.Server/Explosion/EntitySystems/ExplosionSystem.Processing.cs`](../../Explosion/EntitySystems/ExplosionSystem.Processing.cs): silent flag, so a crash's storm of blasts makes one bang.
- [`Content.Server/Movement/Systems/JetpackSystem.cs`](../../Movement/Systems/JetpackSystem.cs)
  - an atmospheric pack burns welding fuel from a solution, not gas from a tank.
  - a wearer carried below orbit on a hull never changes parent, so the pack is cut here.
- [`Content.Server/Parallax/BiomeSystem.ChunkLoader.cs`](../../Parallax/BiomeSystem.ChunkLoader.cs): a planet's rock spawner is rolled here from its tile, so the rock unloads and comes back the same
- [`Content.Server/Parallax/BiomeSystem.ConfigManager.cs`](../../Parallax/BiomeSystem.ConfigManager.cs): the loader's spawner rolls follow reloaded entity prototypes
- [`Content.Server/Parallax/BiomeSystem.cs`](../../Parallax/BiomeSystem.cs)
  - a chunk's own entities need no bookkeeping as its unload deletes them
  - planet layers unload on their own schedule, see BiomeSystem.WGUnload.cs
  - a planet layer is left to its own unloader
  - the far part of a planet layer's load area is put off
  - what was put off loads nearest first, within the pass's budget
- [`Content.Server/Parallax/BiomeSystem.PlayerTracker.cs`](../../Parallax/BiomeSystem.PlayerTracker.cs)
  - a planet layer loads nearest its loaders first
  - less loads at once round an eye than round a body
- [`Content.Server/Physics/Controllers/MoverController.cs`](../../Physics/Controllers/MoverController.cs): planet lift and cargo load scale thrust
- [`Content.Server/Shuttles/Systems/ShuttleSystem.FasterThanLight.cs`](../../Shuttles/Systems/ShuttleSystem.FasterThanLight.cs)
  - the docking branch never calls TrySetupFTL, so it asks the same gate.
  - a planet is left from orbit, never from the surface, the air or mid-transit.
  - a hull coming down on a planet hurts a mob under it and shoves it clear, and gibs nobody
- [`Content.Server/Shuttles/Systems/ThrusterSystem.cs`](../../Shuttles/Systems/ThrusterSystem.cs)
  - show atmospheric rating and conversion status.
  - atmospheric overload recovery must survive power-change callbacks.
  - atmospheric efficiency and continuous power demand.
  - severed engines retain their last firing command while powered.
  - preserve upgraded rating across atmosphere transitions.
- [`Content.Shared/_CE/ZLevels/Core/EntitySystems/CESharedZLevelsSystem.Movement.cs`](../../../Content.Shared/_CE/ZLevels/Core/EntitySystems/CESharedZLevelsSystem.Movement.cs): planet terrain that isn't loaded is still ground
- [`Content.Shared/_CE/ZLevels/Core/EntitySystems/CESharedZLevelsSystem.Update.cs`](../../../Content.Shared/_CE/ZLevels/Core/EntitySystems/CESharedZLevelsSystem.Update.cs)
  - z-motion carried off the z-network is cleared, not kept for the next planet.
  - a thrown body stays InAir until the throw lands, or friction eats a jump at once.
- [`Content.Shared/_CE/ZLevels/Core/EntitySystems/CESharedZLevelsSystem.WallCollision.cs`](../../../Content.Shared/_CE/ZLevels/Core/EntitySystems/CESharedZLevelsSystem.WallCollision.cs): retain the contacted obstacle for crash ploughing.
- [`Content.Shared/_CE/ZLevels/Throwing/CEZLevelThrowingSystem.cs`](../../../Content.Shared/_CE/ZLevels/Throwing/CEZLevelThrowingSystem.cs): a throw only has an arc where there are levels to arc through.
- [`Content.Shared/CCVar/CCVars.Game.cs`](../../../Content.Shared/CCVar/CCVars.Game.cs): defaults to MonoStandard (was nfpirate), whose round start spawns the star system.
- [`Content.Shared/Maps/TileSystem.cs`](../../../Content.Shared/Maps/TileSystem.cs): lattice laid on a planet's ground gives the ground back, not a hole through the world.
- [`Content.Shared/Movement/Systems/SharedJetpackSystem.cs`](../../../Content.Shared/Movement/Systems/SharedJetpackSystem.cs)
  - the condition continues on the next line.
  - a jetpack cuts out below a planet's orbit layer.
  - an atmosphere refusal is said plainly, rather than the gravity line, which is not why it failed.
  - jetpacks fly on a planet's orbit layer but not in its atmosphere.
  - no jetpack below a planet's orbit layer.
- [`Content.Shared/Movement/Systems/SharedMoverController.cs`](../../../Content.Shared/Movement/Systems/SharedMoverController.cs): every species can move in air for z-levels, so a thrown mob (a jump) must not, or ground friction stops it.
- [`Content.Shared/Movement/Systems/SharedMoverController.Input.cs`](../../../Content.Shared/Movement/Systems/SharedMoverController.Input.cs): a planet surface is a map that is also a grid, and its tiles are ground, not space.
- [`Content.Shared/Parallax/Biomes/SharedBiomeSystem.cs`](../../../Content.Shared/Parallax/Biomes/SharedBiomeSystem.cs)
  - reuse one copy per source noise and seed, since callers only read it
  - keep the copy for later calls
- [`Content.Shared/Shuttles/Systems/SharedShuttleSystem.cs`](../../../Content.Shared/Shuttles/Systems/SharedShuttleSystem.cs): you only FTL out of a planet network from orbit, and never FTL into an orbit layer.
- [`Content.Shared/Tiles/FloorTileSystem.cs`](../../../Content.Shared/Tiles/FloorTileSystem.cs)
  - reads the planet ground under a tile.
  - a planet's natural ground takes lattice directly, and remembers what is under it.
  - lattice also goes straight onto planet ground.
  - the ground under lattice is kept so cutting it gives the ground back.
  - only a planet's untouched biome ground takes lattice directly.
- [`Resources/ConfigPresets/Build/development.toml`](../../../Resources/ConfigPresets/Build/development.toml): planet networks are on in development builds.
- [`Resources/Prototypes/_DV/Entities/Mobs/Species/harpy.yml`](../../../Resources/Prototypes/_DV/Entities/Mobs/Species/harpy.yml): z-level flight is back on, which Monolith#4812 turned off
- [`Resources/Prototypes/_FarHorizons/Space/systems.yml`](../../../Resources/Prototypes/_FarHorizons/Space/systems.yml)
  - orbit well kept out of lock-on range of Monolith's drone belt.
  - orbit well moved out of Monolith's drone belt, a hazard world at its edge.
  - quarantined biothreat world, unsanctioned.
- [`Resources/Prototypes/_Mono/Entities/Mobs/Chimera/biomass.yml`](../../../Resources/Prototypes/_Mono/Entities/Mobs/Chimera/biomass.yml): prevent action-spawned biomass from colonizing planets, too.
- [`Resources/Prototypes/_NF/Guidebook/nf14.yml`](../../../Resources/Prototypes/_NF/Guidebook/nf14.yml): planet flight guide under piloting
- [`Resources/Prototypes/_NF/Loadouts/contractor_loadout_groups.yml`](../../../Resources/Prototypes/_NF/Loadouts/contractor_loadout_groups.yml): planetary clock and weather HUD.
- [`Resources/Prototypes/Entities/Mobs/Species/moth.yml`](../../../Resources/Prototypes/Entities/Mobs/Species/moth.yml): z-level flight is back on, which Monolith#4812 turned off
- [`Resources/Prototypes/Entities/Objects/Vehicles/buckleable.yml`](../../../Resources/Prototypes/Entities/Objects/Vehicles/buckleable.yml): vehicles and their riders leave temporary flight maps through normal z-level physics.
- [`Resources/Prototypes/Entities/Structures/Machines/lathe.yml`](../../../Resources/Prototypes/Entities/Structures/Machines/lathe.yml): landing thruster kits and parachutes.

<!-- WOLFGATE-GENERATED END -->
