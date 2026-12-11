# Augments

Cyberware a character carries from round to round, after the augments panel on Meridian Rift (Nova Sector). Every
cybernetic part, organ and upgrading autosurgeon in the game is a `wfAugment` in `augments.yml`: plain styled limbs,
hands and feet (free), J.W.L arms, S.P.E.E.D legs, D.E.X hands, cyber eyes, IAS lungs, the faction hearts and
Sandevistans, mantis blades, dermal armor and muscle fibers. A piece of cyberware missing from it is lost at the
end of every round.

A character gets an augment three ways:

- **The creator.** The Augments tab draws the character as a doll (`WFAugmentDoll`); hovering a part outlines it
  and clicking it lists that part's limb, organs and implants as cards (`WFAugmentCard`), each with its icon, what it
  does and its price, greyed out where it can't go. An icon (`WFAugmentIcons`) is the augment's `icon`, else the sprite
  of the entity it installs; implants name one because autosurgeons all look alike. A styled limb's style is picked
  from a dropdown that draws the limb in each (`WFAugmentStylePicker`). The loadout beside it totals what confirming
  buys and pays back. The tab takes its colors and fonts from the player's Wolfgate skin (`WFAugmentTheme`) and
  folds from three columns to two where it is narrow. A `price` is taken once from the character's bank
  when it is saved with the augment (`ServerPreferencesManager.SettleAugments`), and the character owns it
  (`AugmentUnlocks`); one it no longer picks is sold back for `WFAugmentRules.RefundPercent` (half) of its price
  if it was paid for here. Only the server adds unlocks. Nothing is gated by
  faction: any character can buy the faction hearts and implants here.

  The value follows the bought hardware, so it can be stolen and sold (`WFAugmentSystem.Paid.cs`). A part a
  character spawns with and paid for carries a `WFAugmentPaidComponent` mark naming that character. Cut out of that
  body, the part is priced at its own price plus what its augments sell back for, so a cargo depot, a trader or
  anything else that pays by appraised price buys it as loot; inside the body it is worth no more than any part,
  so a corpse has to be cut open first. Whoever's body holds the marked part when it is saved instead owns the
  augment as paid for. Either way the character it was taken from loses the unlock and the pick, online or not,
  and is told in chat: when the part is sold or destroyed during the round, or when the taker's body is saved.
  A purchase has one mark: a printed or cloned copy has none, is priced like any part and ends with the round; selling
  in the creator removes the mark from the part still in the body; and a character can't sell a part that has left
  its body. A body left behind by `ghostrespawn` keeps its marks for whoever loots it.
- **Buying it in a round** from the faction lathes, uplinks or loadouts, as before, and installing it. That
  hardware is unmarked, so it works for the round and is gone at its end: only paid-for hardware persists, so a
  printed J.W.L arm or an uplink Sandevistan can't stand in for the creator's price.
- **Scavenging.** `WFAugmentSelector` (the `WFAugmentScavengeTable`) drops a priced augment's bare part or organ,
  which a surgeon puts in, or an upgrade's autosurgeon. It turns up only on the floors of wrecks
  (`WFAugmentScavengeSpawner` in the wreck debris floor list, `wrecks.yml`). The weight is the inverse of the price, so a Sandevistan is about 33 times rarer than cyber eyes.
  A find is as good as a bought piece: the spawner (`WFAugmentScavengeSpawnerComponent`) gives it a mark that
  belongs to nobody, so it sells as loot for what the augment sells back for, and kept through the end of a round
  it is owned as paid for. A marked autosurgeon passes its mark to the part it upgrades. That value is why finds
  are rare: roughly one per 13 enormous wrecks or 55 small ones, worth about 115,000 on average.

Implants (`kind: Upgrade`) are a set of their own (`AugmentImplants`), not slot choices: an implant's `slot` is the
part it goes in, matching its autosurgeon's target. A part holds `implantSlots` of them (a J.W.L arm or S.P.E.E.D leg
two, other limbs and natural parts one, the torso two or three under a cyber chest, a missing limb none), and `host`
says whether that part must be synthetic: a cybernetic or trait limb, plating, or a natural part not built of flesh (an
IPC's). Mantis blades need one. A
hand or foot with no pick of its own counts as its limb's (`WFAugmentRules.LimbAbove`). An
implant that no longer fits after a limb changes is dropped. They are stored in the augments column as `Implant:`
entries; the old one-per-slot entries (`LeftArmImplant`, `Dermal`, ...) still load.

The rules read the body a character is built with, not its species': one converted to a biotype that isn't its
species' own gets that biotype's body (`WFAugmentRules.Body`), so a synthetic human has the chassis' parts, with no
heart to replace and no flesh for an organic implant. Changing the biotype in the creator drops the picks the new
body can't take. A pick that still fails to reach the body at spawn (`PlayedCharacter.Unfitted`, logged as a
warning) was never there to lose: a save or a forfeit leaves it and its unlock on the profile.

Wolfgate's own cyberware is in `implants.yml`. The tool arm and the finger lighter are deployables
(`WFDeployableImplantComponent`, one subclass each so a part can hold both): `WFDeployableImplantSystem` gives the body
an action that folds the implant's item into that side's hand and back, and an EMP folds it in and locks it. The tool
arm lists six tools, so its action opens a wheel under the mouse instead (`WFDeployableWheel`, sent and answered by
network events): picking a tool folds it out in place of the one that was out, and picking that one folds it back in.
A tool is spawned as it folds out and deleted as it folds in, so the welder comes out full each time. The
smartlink (`WFSmartlinkSystem`) is recoil control for a gun held in its hand: the camera kick is cut to about a third,
projectiles fly a fifth faster, the spread each shot adds is halved and it settles half again as fast. The gun's
tightest and widest spread stay its own (scaling those let a wielded rifle's flat wield bonus floor it at zero), so on
a wielded rifle, whose spread the wield bonus already pins at zero, the kick and the speed are what it changes. An EMP
scrambles it until it wears off, and the gun then kicks and spreads more than unlinked, with no faster rounds. While linked, the player's screen (`WFSmartlinkOverlay`) shows the gun's rounds by the cursor and brackets the
living, uncloaked mob in sight within twelve tiles that is nearest the cursor, with its range. The PD-VI HF-12 prosthetic liver (`WFAugmentScrubberLiver`) metabolises alcohol, poison and narcotics four times as fast and clears
Wolfmed toxin load three times as fast (`WolfmedOrganComponent.ClearanceFactor`).

The PD-VI OV-40 "Tapetum" eyes (`WFAugmentThermalTintEyes`, `WFThermalTintsSystem`) put White Dream's `ThermalVision`,
Mono's `NightVision` and `WFThermalTintsComponent` on the body. Neither vision has a toggle of its own: one action steps
through the bands in `implants.yml` and then switches off. The red band is thermal, with its body colour and wash; the
others are night vision with the quad-tube goggles' settings, minus the tubes, each in its own phosphor. Each switch
plays the goggles' click under a raised scanner chirp and a quarter-second glitch (`WFThermalGlitchOverlay`) in the new
band's colour, with no text. The wash isn't in the thermal vision's network state, so `WFThermalTintsVisualsSystem`
copies it from the band on every state. They keep eye protection but not flash immunity.

The TSF KR-30 and KR-31 "Corona" frag and concussion charges (`WFAugmentHaloBurst`, `WFAugmentHaloStun`,
`WFBurstLauncherSystem`) are chest upgrades that throw a ring of eight amber orbs
(`WFHaloOrbComponent`) out from the body. The orbs drift to a stop about a tile and a half out, stopping at walls, and go off
together after a two-second fuse, each blasting the mobs within reach and in sight: damage for the frag, stamina for the
concussion. Like an explosion, each blast also throws everything loose it catches, outward from the wearer. Until then `WFHaloArmingComponent` holds the wearer still inside a shield, on both sides so the client doesn't
predict a step, and their own blasts pass them by. Each model is its own component (`WFHaloBurstComponent`,
`WFHaloStunComponent`) with its own action, so both can be fitted, but only one ring is out at a time. The action holds
two bursts as charges and a spent one comes back every three minutes; the button's cooldown sweep shows the fuse, then
the wait for the next charge when it is empty. `Tools/_WF/Augments/build_halo_sprites.py` draws the shield and orb.

Three implants bring back the combat traits Monolith removed (#5023), paid for and losable: the adrenal booster
adds Monolith's `Vigor`, the threat-sense sole its `TrapAvoider`, and the pain editor (`WFPainEditorSystem`) scales pain
gain down in place of Tenacity, whose crit threshold Wolfmed doesn't read. The booster also gives a second wind
(`WFAdrenalBoosterSystem`): a knockdown that lands while stamina is at or over its threshold ends after 1.5 s with
stamina restored, then the booster rests two minutes; slips and pain shocks don't spend it. A pain shock's Wolfmed
adrenaline lasts twice as long on its body, so the pain inhibitor keeps you up and the booster gets you back up.

The reflex booster (`WFReflexBoosterComponent`) shares the head's one implant slot with the pain inhibitor and the
vitals monitor. While its body flies a ship, thrust and turning are 15% stronger through Mono's per-pilot multipliers on
`GetShuttleInputsEvent`, and it stacks with the Helmsmanship trait. A bullet or bolt about to hit it misses one time in
twenty (`ProjectileReflectAttemptEvent`, the hook the elite dodge pool uses); beams aren't dodged. It costs 5% more pain
from every wound.

The Kagemusha holo projector (`WFHoloProjectorSystem`) is a chest upgrade with a 90-second action. It casts two copies
of its body and swaps the body to a random tile within five steps, leaving one copy where the body stood. Every landing
tile comes from a flood fill that stops at space, walls, machines, counters and any door or airtight tile, open or shut,
so nobody lands outside the room. A doorway or a cramped spot won't cast and costs no cooldown. A copy (`WFHoloDecoy`)
is an NPC that loiters on the idle HTN at its source's speed, wearing the source's sprite, which the client copies.
It has no thermal signature, flickers out when it takes any damage, and despawns after 20 seconds.

Four combat implants:

- **HT-6 "Hotaru" arm laser** (`WFArmLaserComponent`). A deployable that folds a rapid-fire laser out of a cybernetic
  forearm. Its battery recharges on its own. With `keepCharge`, the deployable system remembers the charge when the
  laser folds away and adds what the recharger would have restored, so folding it doesn't refill it. With one in each
  arm, `WFTwinLaserSystem` (shared, so the shooter predicts both shots) fires the other laser whenever one fires, and
  doubles both lasers' spread while both are out.
- **ZS-3 "Zaslon" hand shield** (`WFHandShieldSystem`). Raised from a cybernetic hand, which it keeps busy. While it is
  up the body carries `WFHandShieldUserComponent`, and the shield stops shots, beams and blows (stun blows included,
  through the source `BeforeStaminaDamageEvent` now carries) that come within its 135� front arc. Beams glance off.
  Each hit drains its charge pool, which refills only while the shield is lowered. Drained, it collapses and can't be
  raised until it is full again (`WFDeployAttemptEvent`). The augment's `exclusive` group allows only one shield per
  body. Whether a shot is covered is decided in `SharedWFHandShieldSystem` on both sides, so the shooter's client stops
  its predicted bullet at the shield; the server drains the charge.
- **KG-9 "Kasumi" optical camouflage** (`WFOpticalCamoSystem`). An action that puts the implant's `Stealth` and
  `StealthOnMove` on the body for 20 seconds: gone at once and while still, fading back in on the move, like the MOD
  cloaking module but settling faster and giving less away per step. Attacking, shooting, firing the cannon, being hurt by someone else or an
  EMP drops it early, and then the action cools down. It won't stack with stealth from anything else.
- **KR-40 "Grom" shoulder cannon** (`WFShoulderCannonSystem`). A chest upgrade whose one action raises the cannon over
  the shoulder or folds it away. While it is up, the body carries `WFShoulderCannonDeployedComponent` and
  `WFShoulderCannonVisualsSystem` draws it on the body; the worn states are placed like tgstation's MOD flamethrower
  overlay. Where the cannon is on the near side it draws just under the helmet, and where it is on the far side
  (the `-back` states) under the whole body. A middle click (`ContentKeyFunctions.MouseMiddle`, bound on the server)
  aims it at the clicked spot. The cannon glows, unshaded, for a 0.8 s charge, then fires a slow plasma bolt there, and
  can't start another charge for 5 s. The hands stay free. An EMP folds it away and locks it for a minute.

Three more look after the body, each a component the autosurgeon puts on it. The nutriment pump
(`WFNutrimentPumpSystem`) feeds its owner a little whenever they reach starving, which leaves them peckish and food
still worth eating. The reviver (`WFReviverSystem`) is a defibrillator of its own: when the heart stops it charges
for ten seconds and shocks through `WolfmedRevivalSystem`, so it is refused for what a medic's paddles are refused
for and restarts the heart on their odds, and it heals no wound. While it charges it holds every bleed the way a
stasis weave does (`WolfmedStasisHoldComponent`, until a minute after the shock) and runs up to 60u of blood in,
towards Wolfmed's post-shock target, so a body that bled out is over the paddles' blood line when the charge is up
and over the arrest line after it. It doesn't charge for a destroyed heart. It has three shocks, fifteen seconds
apart, then recharges for ten minutes; an EMP knocks the charge out and locks it for two. The iatric monitor
(`WFIatricMonitorSystem`) gives an action that opens the health analyzer's window on its own body; the action entity
is the analyzer, and being held by the body is what keeps the window in range.

A health analyzer scan carries the cyberware in the body (`WFAugmentSystem.ReadInstalled`, sent as
`HealthAnalyzerScannedUserMessage.Augments`), and the organs tab lists it under the organs (`WFAugmentScanList`).

Installed cyberware is written back to the profile (`WFAugmentSystem.Persistence`), only when the character goes
into cryo or the round ends with it alive (not brain-dead) in the body it spawned in. `ReadBody` lists the augments in
the body: each slot's part or organ matched by prototype, and `ReadImplants` the upgrades by the components their
autosurgeon adds (`AutoSurgeonSystem.WfHasUpgrade`). Of those, only paid-for hardware is kept and owned: a marked
part, or one the profile already paid for. What the round put in unpaid ends with it, and what the character spawned
with and lost is gone along with its unlock, refunding nothing. A player who left mid-round has the stored profile
read and written instead (`SaveBodyOffline`); revokes and offline writes to one player's profiles run one at a time (`Queued`), so
two that read it first don't lose each other's change. A slot or the implants changed in the creator
mid-round keep the new pick. An implant put in a part it doesn't fit (a mantis blade in a flesh arm) works for the
round but isn't kept.

A character that doesn't make it through the round in its own body loses every augment and unlock (`Forfeit`), online
or not: a player who uses `ghostrespawn` with no body in cryo (`ForfeitAugments`), one dead at the end of the round,
one that was cloned or moved to another body, and one who left it for a ghost role. Its marks stay on the body it
left for whoever loots it. A character asleep in cryo was saved going in and is out of play until it wakes
(`_asleep`), so going back to the lobby or its stored body expiring takes nothing. The admin `respawn` command takes nothing. A job that spawns its own entity instead of
the character (a borg, the station AI) isn't tracked at all, so the profile comes out of that round as it went in.

The limbs are real Shitmed cybernetic parts: they take EMPs, repair with a welder and cable, and come off and go
back on like any chassis limb. A hand or foot a limb generates (`GenerateChildPart`) belongs to that limb, not to
a slot of its own. Markings from the Markings tab are drawn for flesh and stay off an augmented layer (its base
sprites set `allowsMarkings: false`); custom markings draw over augments like anywhere else.

Plating (`kind: Plating`) converts a part in place, since a torso can't be swapped like a limb: the rest of the body
hangs from it. The part is drawn in the picked style and counts as synthetic for implants, and it holds its
`implantSlots` if that is more than the natural part's. It installs nothing, so it is never scavenged or lost, and
it stays as picked between rounds. The one shipped is the Kiras chest chassis (`WFAugmentCyberChest`), 400,000 for a
third chest implant; implants that need flesh, like the adrenal booster, no longer fit. Head plating and missing
limbs have no content yet; the integration tests use test-only prototypes for them.

Traits that fit their own limbs at spawn (Prybar Prosthetics, Bionic Legs) claim those slots in `trait_slots.yml`.
A character with one can't take augments there: validation drops them and the tab names the trait instead. A new
limb trait needs an entry there. The trait systems swap their limbs the way augments are swapped, then call
`WFAugmentSystem.StyleTraitLimbs`, which draws them in the EE Bishop style fitted to the species, so an Avali's
prosthetics keep the Avali outline.

Entry points: `augments.yml`, `WFAugmentRules` (slots, validation, storage), `SharedHumanoidAppearanceSystem.ApplyAugments`,
run from `LoadProfile` after the biotype (the client's doll calls `ApplyAugmentVisuals` from its own `LoadProfile`),
and `WFAugmentSystem`, which swaps the parts in slot order (a limb before its hand) and then puts the implants in
through `AutoSurgeonSystem.WfApplyUpgrade`. The old part is cut loose without the events that read as an injury
(`SharedBodySystem.WfCutLoose`), so a hand keeps what it holds and Wolfmed sees no amputation.

## Styles and art

Every robotic style Meridian Rift offers (cyborg, surplus, advanced, the department sets and the IPC brands) and
each Einstein Engines cyberlimb brand is a `wfAugmentStyle`. `Tools/_WF/Augments/port.py` writes the RSIs under
`Resources/Textures/_WF/Augments`, the base sprites, `styles.yml` and the style names, from a Meridian Rift checkout:

    python Tools/_WF/Augments/port.py --source <Meridian-Rift checkout>

Every style has digitigrade legs, drawn when the character's legs are digitigrade (LegStyle). Meridian Rift draws
them for the cyborg and advanced styles; for the rest each row of the digitigrade cyborg leg samples the same row of
the style's own leg. Each layer is trimmed to the human body's outline (the digitigrade human legs for digitigrade
ones), the body clothing is drawn for, so nothing shows past a sleeve or trouser leg. Sheets that draw both legs of a
side view in one state are split into the two legs, and arms and hands drawn a pixel or two off are moved onto the body
before the trim.

Species whose limbs are clearly unlike the human's (Avali, Resomi, Vox, Diona, Moth, Vulpkanin and the rest) get every
style redrawn onto their own limbs: the script groups each limb outline a roundstart species or a leg style draws that
overlaps the human's by less than `CLOSE_ENOUGH` into a `wfAugmentShape` (`shapes.yml`) and writes each style's
version of it (`fitted` on the style). Closer bodies wear the human-shaped sprites. At load the augment
draws the version fitted to the limb the body would draw there (`WFAugmentRules.Underlying`, its leg style's or its
species'), so it takes that limb's pixels and the species' clothing fits it. Rerun the script after adding a species
or a leg style.

A profile loaded onto a body that already has augments (cloning, a DNA scrambler, an admin load) only changes the
slots it picks: the rest keep their parts and their look, as a reattached limb would. The creator's doll redraws from
scratch, so an unpicked augment comes off it.

<!-- WOLFGATE-GENERATED START -->
<!-- Generated by python Tools/_WF/Ci/modules.py --write. Don't edit by hand. -->

## Files

### Server

- [`Content.Server/_WF/Augments/HealthAnalyzerSystem.Augments.cs`](HealthAnalyzerSystem.Augments.cs)
- [`Content.Server/_WF/Augments/ServerPreferencesManager.Augments.cs`](ServerPreferencesManager.Augments.cs)
- [`Content.Server/_WF/Augments/WFAdrenalBoosterSystem.cs`](WFAdrenalBoosterSystem.cs)
- [`Content.Server/_WF/Augments/WFAugmentPaidComponent.cs`](WFAugmentPaidComponent.cs)
- [`Content.Server/_WF/Augments/WFAugmentScavengeSpawnerComponent.cs`](WFAugmentScavengeSpawnerComponent.cs)
- [`Content.Server/_WF/Augments/WFAugmentSystem.cs`](WFAugmentSystem.cs)
- [`Content.Server/_WF/Augments/WFAugmentSystem.Paid.cs`](WFAugmentSystem.Paid.cs)
- [`Content.Server/_WF/Augments/WFAugmentSystem.Persistence.cs`](WFAugmentSystem.Persistence.cs)
- [`Content.Server/_WF/Augments/WFAugmentSystem.Scavenge.cs`](WFAugmentSystem.Scavenge.cs)
- [`Content.Server/_WF/Augments/WFAugmentSystem.Traits.cs`](WFAugmentSystem.Traits.cs)
- [`Content.Server/_WF/Augments/WFBurstLauncherSystem.cs`](WFBurstLauncherSystem.cs)
- [`Content.Server/_WF/Augments/WFDeployableImplantSystem.cs`](WFDeployableImplantSystem.cs)
- [`Content.Server/_WF/Augments/WFHandShieldSystem.cs`](WFHandShieldSystem.cs)
- [`Content.Server/_WF/Augments/WFHoloProjectorSystem.cs`](WFHoloProjectorSystem.cs)
- [`Content.Server/_WF/Augments/WFIatricMonitorSystem.cs`](WFIatricMonitorSystem.cs)
- [`Content.Server/_WF/Augments/WFNutrimentPumpSystem.cs`](WFNutrimentPumpSystem.cs)
- [`Content.Server/_WF/Augments/WFOpticalCamoSystem.cs`](WFOpticalCamoSystem.cs)
- [`Content.Server/_WF/Augments/WFReflexBoosterServerSystem.cs`](WFReflexBoosterServerSystem.cs)
- [`Content.Server/_WF/Augments/WFReviverSystem.cs`](WFReviverSystem.cs)
- [`Content.Server/_WF/Augments/WFShoulderCannonSystem.cs`](WFShoulderCannonSystem.cs)

### Shared

- [`Content.Shared/_WF/Augments/AutoSurgeonSystem.Augments.cs`](../../../Content.Shared/_WF/Augments/AutoSurgeonSystem.Augments.cs)
- [`Content.Shared/_WF/Augments/HumanoidAppearanceComponent.Augments.cs`](../../../Content.Shared/_WF/Augments/HumanoidAppearanceComponent.Augments.cs)
- [`Content.Shared/_WF/Augments/HumanoidCharacterProfile.Augments.cs`](../../../Content.Shared/_WF/Augments/HumanoidCharacterProfile.Augments.cs)
- [`Content.Shared/_WF/Augments/SharedBodySystem.Augments.cs`](../../../Content.Shared/_WF/Augments/SharedBodySystem.Augments.cs)
- [`Content.Shared/_WF/Augments/SharedHumanoidAppearanceSystem.Augments.cs`](../../../Content.Shared/_WF/Augments/SharedHumanoidAppearanceSystem.Augments.cs)
- [`Content.Shared/_WF/Augments/SharedWFHandShieldSystem.cs`](../../../Content.Shared/_WF/Augments/SharedWFHandShieldSystem.cs)
- [`Content.Shared/_WF/Augments/WFAdrenalBoosterComponent.cs`](../../../Content.Shared/_WF/Augments/WFAdrenalBoosterComponent.cs)
- [`Content.Shared/_WF/Augments/WFApplyAugmentsEvent.cs`](../../../Content.Shared/_WF/Augments/WFApplyAugmentsEvent.cs)
- [`Content.Shared/_WF/Augments/WFAugmentChoice.cs`](../../../Content.Shared/_WF/Augments/WFAugmentChoice.cs)
- [`Content.Shared/_WF/Augments/WFAugmentPrototype.cs`](../../../Content.Shared/_WF/Augments/WFAugmentPrototype.cs)
- [`Content.Shared/_WF/Augments/WFAugmentRules.cs`](../../../Content.Shared/_WF/Augments/WFAugmentRules.cs)
- [`Content.Shared/_WF/Augments/WFAugmentSelector.cs`](../../../Content.Shared/_WF/Augments/WFAugmentSelector.cs)
- [`Content.Shared/_WF/Augments/WFAugmentShapePrototype.cs`](../../../Content.Shared/_WF/Augments/WFAugmentShapePrototype.cs)
- [`Content.Shared/_WF/Augments/WFAugmentSlot.cs`](../../../Content.Shared/_WF/Augments/WFAugmentSlot.cs)
- [`Content.Shared/_WF/Augments/WFAugmentStylePrototype.cs`](../../../Content.Shared/_WF/Augments/WFAugmentStylePrototype.cs)
- [`Content.Shared/_WF/Augments/WFAugmentTraitSlotsPrototype.cs`](../../../Content.Shared/_WF/Augments/WFAugmentTraitSlotsPrototype.cs)
- [`Content.Shared/_WF/Augments/WFBurstLauncherComponent.cs`](../../../Content.Shared/_WF/Augments/WFBurstLauncherComponent.cs)
- [`Content.Shared/_WF/Augments/WFDeployableImplantComponent.cs`](../../../Content.Shared/_WF/Augments/WFDeployableImplantComponent.cs)
- [`Content.Shared/_WF/Augments/WFHaloArmingSystem.cs`](../../../Content.Shared/_WF/Augments/WFHaloArmingSystem.cs)
- [`Content.Shared/_WF/Augments/WFHandShieldComponent.cs`](../../../Content.Shared/_WF/Augments/WFHandShieldComponent.cs)
- [`Content.Shared/_WF/Augments/WFHoloProjectorComponent.cs`](../../../Content.Shared/_WF/Augments/WFHoloProjectorComponent.cs)
- [`Content.Shared/_WF/Augments/WFIatricMonitorComponent.cs`](../../../Content.Shared/_WF/Augments/WFIatricMonitorComponent.cs)
- [`Content.Shared/_WF/Augments/WFNutrimentPumpComponent.cs`](../../../Content.Shared/_WF/Augments/WFNutrimentPumpComponent.cs)
- [`Content.Shared/_WF/Augments/WFOpticalCamoComponent.cs`](../../../Content.Shared/_WF/Augments/WFOpticalCamoComponent.cs)
- [`Content.Shared/_WF/Augments/WFPainEditorComponent.cs`](../../../Content.Shared/_WF/Augments/WFPainEditorComponent.cs)
- [`Content.Shared/_WF/Augments/WFPainEditorSystem.cs`](../../../Content.Shared/_WF/Augments/WFPainEditorSystem.cs)
- [`Content.Shared/_WF/Augments/WFReflexBoosterComponent.cs`](../../../Content.Shared/_WF/Augments/WFReflexBoosterComponent.cs)
- [`Content.Shared/_WF/Augments/WFReflexBoosterSystem.cs`](../../../Content.Shared/_WF/Augments/WFReflexBoosterSystem.cs)
- [`Content.Shared/_WF/Augments/WFReviverComponent.cs`](../../../Content.Shared/_WF/Augments/WFReviverComponent.cs)
- [`Content.Shared/_WF/Augments/WFShoulderCannonComponent.cs`](../../../Content.Shared/_WF/Augments/WFShoulderCannonComponent.cs)
- [`Content.Shared/_WF/Augments/WFSmartlinkComponent.cs`](../../../Content.Shared/_WF/Augments/WFSmartlinkComponent.cs)
- [`Content.Shared/_WF/Augments/WFSmartlinkSystem.cs`](../../../Content.Shared/_WF/Augments/WFSmartlinkSystem.cs)
- [`Content.Shared/_WF/Augments/WFThermalTintsComponent.cs`](../../../Content.Shared/_WF/Augments/WFThermalTintsComponent.cs)
- [`Content.Shared/_WF/Augments/WFThermalTintsSystem.cs`](../../../Content.Shared/_WF/Augments/WFThermalTintsSystem.cs)
- [`Content.Shared/_WF/Augments/WFTwinLaserComponent.cs`](../../../Content.Shared/_WF/Augments/WFTwinLaserComponent.cs)
- [`Content.Shared/_WF/Augments/WFTwinLaserSystem.cs`](../../../Content.Shared/_WF/Augments/WFTwinLaserSystem.cs)

### Client

- [`Content.Client/_WF/Augments/HumanoidProfileEditor.Augments.cs`](../../../Content.Client/_WF/Augments/HumanoidProfileEditor.Augments.cs)
- [`Content.Client/_WF/Augments/UI/WFAugmentBackdrop.cs`](../../../Content.Client/_WF/Augments/UI/WFAugmentBackdrop.cs)
- [`Content.Client/_WF/Augments/UI/WFAugmentCard.cs`](../../../Content.Client/_WF/Augments/UI/WFAugmentCard.cs)
- [`Content.Client/_WF/Augments/UI/WFAugmentDoll.cs`](../../../Content.Client/_WF/Augments/UI/WFAugmentDoll.cs)
- [`Content.Client/_WF/Augments/UI/WFAugmentEditor.cs`](../../../Content.Client/_WF/Augments/UI/WFAugmentEditor.cs)
- [`Content.Client/_WF/Augments/UI/WFAugmentIcon.cs`](../../../Content.Client/_WF/Augments/UI/WFAugmentIcon.cs)
- [`Content.Client/_WF/Augments/UI/WFAugmentMask.cs`](../../../Content.Client/_WF/Augments/UI/WFAugmentMask.cs)
- [`Content.Client/_WF/Augments/UI/WFAugmentScanList.cs`](../../../Content.Client/_WF/Augments/UI/WFAugmentScanList.cs)
- [`Content.Client/_WF/Augments/UI/WFAugmentStylePicker.cs`](../../../Content.Client/_WF/Augments/UI/WFAugmentStylePicker.cs)
- [`Content.Client/_WF/Augments/UI/WFAugmentTheme.cs`](../../../Content.Client/_WF/Augments/UI/WFAugmentTheme.cs)
- [`Content.Client/_WF/Augments/UI/WFDeployableWheel.cs`](../../../Content.Client/_WF/Augments/UI/WFDeployableWheel.cs)
- [`Content.Client/_WF/Augments/UI/WFSmartlinkOverlay.cs`](../../../Content.Client/_WF/Augments/UI/WFSmartlinkOverlay.cs)
- [`Content.Client/_WF/Augments/UI/WFThermalGlitchOverlay.cs`](../../../Content.Client/_WF/Augments/UI/WFThermalGlitchOverlay.cs)
- [`Content.Client/_WF/Augments/WFDeployableWheelSystem.cs`](../../../Content.Client/_WF/Augments/WFDeployableWheelSystem.cs)
- [`Content.Client/_WF/Augments/WFHandShieldSystem.cs`](../../../Content.Client/_WF/Augments/WFHandShieldSystem.cs)
- [`Content.Client/_WF/Augments/WFHoloDecoyVisualsSystem.cs`](../../../Content.Client/_WF/Augments/WFHoloDecoyVisualsSystem.cs)
- [`Content.Client/_WF/Augments/WFShoulderCannonVisualsSystem.cs`](../../../Content.Client/_WF/Augments/WFShoulderCannonVisualsSystem.cs)
- [`Content.Client/_WF/Augments/WFSmartlinkOverlaySystem.cs`](../../../Content.Client/_WF/Augments/WFSmartlinkOverlaySystem.cs)
- [`Content.Client/_WF/Augments/WFThermalTintsVisualsSystem.cs`](../../../Content.Client/_WF/Augments/WFThermalTintsVisualsSystem.cs)

### Integration tests

- [`Content.IntegrationTests/Tests/_WF/Augments/AugmentAdrenalBoosterTest.cs`](../../../Content.IntegrationTests/Tests/_WF/Augments/AugmentAdrenalBoosterTest.cs)
- [`Content.IntegrationTests/Tests/_WF/Augments/AugmentBodyTest.cs`](../../../Content.IntegrationTests/Tests/_WF/Augments/AugmentBodyTest.cs)
- [`Content.IntegrationTests/Tests/_WF/Augments/AugmentClothedTest.cs`](../../../Content.IntegrationTests/Tests/_WF/Augments/AugmentClothedTest.cs)
- [`Content.IntegrationTests/Tests/_WF/Augments/AugmentCombatImplantsTest.cs`](../../../Content.IntegrationTests/Tests/_WF/Augments/AugmentCombatImplantsTest.cs)
- [`Content.IntegrationTests/Tests/_WF/Augments/AugmentCyberChestTest.cs`](../../../Content.IntegrationTests/Tests/_WF/Augments/AugmentCyberChestTest.cs)
- [`Content.IntegrationTests/Tests/_WF/Augments/AugmentEditorTest.cs`](../../../Content.IntegrationTests/Tests/_WF/Augments/AugmentEditorTest.cs)
- [`Content.IntegrationTests/Tests/_WF/Augments/AugmentHaloBurstTest.cs`](../../../Content.IntegrationTests/Tests/_WF/Augments/AugmentHaloBurstTest.cs)
- [`Content.IntegrationTests/Tests/_WF/Augments/AugmentHoloProjectorTest.cs`](../../../Content.IntegrationTests/Tests/_WF/Augments/AugmentHoloProjectorTest.cs)
- [`Content.IntegrationTests/Tests/_WF/Augments/AugmentImplantsTest.cs`](../../../Content.IntegrationTests/Tests/_WF/Augments/AugmentImplantsTest.cs)
- [`Content.IntegrationTests/Tests/_WF/Augments/AugmentPersistenceTest.cs`](../../../Content.IntegrationTests/Tests/_WF/Augments/AugmentPersistenceTest.cs)
- [`Content.IntegrationTests/Tests/_WF/Augments/AugmentPreviewTest.cs`](../../../Content.IntegrationTests/Tests/_WF/Augments/AugmentPreviewTest.cs)
- [`Content.IntegrationTests/Tests/_WF/Augments/AugmentPurchaseTest.cs`](../../../Content.IntegrationTests/Tests/_WF/Augments/AugmentPurchaseTest.cs)
- [`Content.IntegrationTests/Tests/_WF/Augments/AugmentReflexBoosterTest.cs`](../../../Content.IntegrationTests/Tests/_WF/Augments/AugmentReflexBoosterTest.cs)
- [`Content.IntegrationTests/Tests/_WF/Augments/AugmentRespawnTest.cs`](../../../Content.IntegrationTests/Tests/_WF/Augments/AugmentRespawnTest.cs)
- [`Content.IntegrationTests/Tests/_WF/Augments/AugmentRulesTest.cs`](../../../Content.IntegrationTests/Tests/_WF/Augments/AugmentRulesTest.cs)
- [`Content.IntegrationTests/Tests/_WF/Augments/AugmentSpeciesTest.cs`](../../../Content.IntegrationTests/Tests/_WF/Augments/AugmentSpeciesTest.cs)
- [`Content.IntegrationTests/Tests/_WF/Augments/AugmentThermalEyesTest.cs`](../../../Content.IntegrationTests/Tests/_WF/Augments/AugmentThermalEyesTest.cs)
- [`Content.IntegrationTests/Tests/_WF/Augments/AugmentTraitLimbsTest.cs`](../../../Content.IntegrationTests/Tests/_WF/Augments/AugmentTraitLimbsTest.cs)
- [`Content.IntegrationTests/Tests/_WF/Augments/AugmentVitalImplantsTest.cs`](../../../Content.IntegrationTests/Tests/_WF/Augments/AugmentVitalImplantsTest.cs)

### Prototypes

- [`Resources/Prototypes/_WF/Augments/augments.yml`](../../../Resources/Prototypes/_WF/Augments/augments.yml)
- [`Resources/Prototypes/_WF/Augments/base_sprites.yml`](../../../Resources/Prototypes/_WF/Augments/base_sprites.yml)
- [`Resources/Prototypes/_WF/Augments/implants.yml`](../../../Resources/Prototypes/_WF/Augments/implants.yml)
- [`Resources/Prototypes/_WF/Augments/loot.yml`](../../../Resources/Prototypes/_WF/Augments/loot.yml)
- [`Resources/Prototypes/_WF/Augments/parts.yml`](../../../Resources/Prototypes/_WF/Augments/parts.yml)
- [`Resources/Prototypes/_WF/Augments/shapes.yml`](../../../Resources/Prototypes/_WF/Augments/shapes.yml)
- [`Resources/Prototypes/_WF/Augments/styles.yml`](../../../Resources/Prototypes/_WF/Augments/styles.yml)
- [`Resources/Prototypes/_WF/Augments/trait_slots.yml`](../../../Resources/Prototypes/_WF/Augments/trait_slots.yml)

### Localization

- [`Resources/Locale/en-US/_WF/Augments/augments.ftl`](../../../Resources/Locale/en-US/_WF/Augments/augments.ftl)
- [`Resources/Locale/en-US/_WF/Augments/styles.ftl`](../../../Resources/Locale/en-US/_WF/Augments/styles.ftl)

### Textures

- [`Resources/Textures/_WF/Augments/advanced.rsi/`](../../../Resources/Textures/_WF/Augments/advanced.rsi/)
- [`Resources/Textures/_WF/Augments/arm_laser.rsi/`](../../../Resources/Textures/_WF/Augments/arm_laser.rsi/)
- [`Resources/Textures/_WF/Augments/bishop.rsi/`](../../../Resources/Textures/_WF/Augments/bishop.rsi/)
- [`Resources/Textures/_WF/Augments/bishop2.rsi/`](../../../Resources/Textures/_WF/Augments/bishop2.rsi/)
- [`Resources/Textures/_WF/Augments/cyborg.rsi/`](../../../Resources/Textures/_WF/Augments/cyborg.rsi/)
- [`Resources/Textures/_WF/Augments/e3n.rsi/`](../../../Resources/Textures/_WF/Augments/e3n.rsi/)
- [`Resources/Textures/_WF/Augments/eebishop.rsi/`](../../../Resources/Textures/_WF/Augments/eebishop.rsi/)
- [`Resources/Textures/_WF/Augments/eehephaestus.rsi/`](../../../Resources/Textures/_WF/Augments/eehephaestus.rsi/)
- [`Resources/Textures/_WF/Augments/eemorpheus.rsi/`](../../../Resources/Textures/_WF/Augments/eemorpheus.rsi/)
- [`Resources/Textures/_WF/Augments/eeshellguard.rsi/`](../../../Resources/Textures/_WF/Augments/eeshellguard.rsi/)
- [`Resources/Textures/_WF/Augments/eewardtakahashi.rsi/`](../../../Resources/Textures/_WF/Augments/eewardtakahashi.rsi/)
- [`Resources/Textures/_WF/Augments/eexion.rsi/`](../../../Resources/Textures/_WF/Augments/eexion.rsi/)
- [`Resources/Textures/_WF/Augments/eezenghu.rsi/`](../../../Resources/Textures/_WF/Augments/eezenghu.rsi/)
- [`Resources/Textures/_WF/Augments/engineering.rsi/`](../../../Resources/Textures/_WF/Augments/engineering.rsi/)
- [`Resources/Textures/_WF/Augments/halo_orb.rsi/`](../../../Resources/Textures/_WF/Augments/halo_orb.rsi/)
- [`Resources/Textures/_WF/Augments/halo_shield.rsi/`](../../../Resources/Textures/_WF/Augments/halo_shield.rsi/)
- [`Resources/Textures/_WF/Augments/hephaestus.rsi/`](../../../Resources/Textures/_WF/Augments/hephaestus.rsi/)
- [`Resources/Textures/_WF/Augments/hephaestus2.rsi/`](../../../Resources/Textures/_WF/Augments/hephaestus2.rsi/)
- [`Resources/Textures/_WF/Augments/holo_projector.rsi/`](../../../Resources/Textures/_WF/Augments/holo_projector.rsi/)
- [`Resources/Textures/_WF/Augments/implants.rsi/`](../../../Resources/Textures/_WF/Augments/implants.rsi/)
- [`Resources/Textures/_WF/Augments/mariinsky.rsi/`](../../../Resources/Textures/_WF/Augments/mariinsky.rsi/)
- [`Resources/Textures/_WF/Augments/mining.rsi/`](../../../Resources/Textures/_WF/Augments/mining.rsi/)
- [`Resources/Textures/_WF/Augments/morpheus.rsi/`](../../../Resources/Textures/_WF/Augments/morpheus.rsi/)
- [`Resources/Textures/_WF/Augments/reflex_booster.rsi/`](../../../Resources/Textures/_WF/Augments/reflex_booster.rsi/)
- [`Resources/Textures/_WF/Augments/scrappy.rsi/`](../../../Resources/Textures/_WF/Augments/scrappy.rsi/)
- [`Resources/Textures/_WF/Augments/scrappytinted.rsi/`](../../../Resources/Textures/_WF/Augments/scrappytinted.rsi/)
- [`Resources/Textures/_WF/Augments/security.rsi/`](../../../Resources/Textures/_WF/Augments/security.rsi/)
- [`Resources/Textures/_WF/Augments/shellguard.rsi/`](../../../Resources/Textures/_WF/Augments/shellguard.rsi/)
- [`Resources/Textures/_WF/Augments/shoulder_cannon.rsi/`](../../../Resources/Textures/_WF/Augments/shoulder_cannon.rsi/)
- [`Resources/Textures/_WF/Augments/surplus.rsi/`](../../../Resources/Textures/_WF/Augments/surplus.rsi/)
- [`Resources/Textures/_WF/Augments/tool_arm.rsi/`](../../../Resources/Textures/_WF/Augments/tool_arm.rsi/)
- [`Resources/Textures/_WF/Augments/wardtakahashi.rsi/`](../../../Resources/Textures/_WF/Augments/wardtakahashi.rsi/)
- [`Resources/Textures/_WF/Augments/xion.rsi/`](../../../Resources/Textures/_WF/Augments/xion.rsi/)
- [`Resources/Textures/_WF/Augments/xion2.rsi/`](../../../Resources/Textures/_WF/Augments/xion2.rsi/)
- [`Resources/Textures/_WF/Augments/zenghu.rsi/`](../../../Resources/Textures/_WF/Augments/zenghu.rsi/)
- [`Resources/Textures/_WF/Augments/zhenkov.rsi/`](../../../Resources/Textures/_WF/Augments/zhenkov.rsi/)
- [`Resources/Textures/_WF/Augments/zhenkovdark.rsi/`](../../../Resources/Textures/_WF/Augments/zhenkovdark.rsi/)

### Tools

- [`Tools/_WF/Augments/build_halo_sprites.py`](../../../Tools/_WF/Augments/build_halo_sprites.py)
- [`Tools/_WF/Augments/port.py`](../../../Tools/_WF/Augments/port.py)

## Non-modular edits

- [`Content.Client/Humanoid/HumanoidAppearanceSystem.cs`](../../../Content.Client/Humanoid/HumanoidAppearanceSystem.cs)
  - the doll shows the picked augments, client-side only
  - an augment's layer takes no markings
- [`Content.Client/Lobby/UI/HumanoidProfileEditor.xaml`](../../../Content.Client/Lobby/UI/HumanoidProfileEditor.xaml)
  - the wfa xmlns on the root tag below is for the augment editor.
  - augments tab (xmlns:wfa), after anatomy so earlier tabs keep their indices
- [`Content.Client/Lobby/UI/HumanoidProfileEditor.xaml.cs`](../../../Content.Client/Lobby/UI/HumanoidProfileEditor.xaml.cs)
  - a trait with its own limbs claims those slots
  - a trait with its own limbs takes those slots
  - augments the new species can't take are dropped
- [`Content.Server.Database/Model.cs`](../../../Content.Server.Database/Model.cs): augments picked per slot (slot:augment[:style] entries) and priced ones paid for.
- [`Content.Server/_Mono/Traits/Physical/BionicLegsSystem.cs`](../../_Mono/Traits/Physical/BionicLegsSystem.cs)
  - drawn to the species' own leg shape
  - cut the old leg loose like an augment swap, so the body keeps its leg markings
- [`Content.Server/_Mono/Traits/Physical/PrybarProstheticsSystem.cs`](../../_Mono/Traits/Physical/PrybarProstheticsSystem.cs)
  - drawn to the species' own arm shape
  - cut the old arm loose like an augment swap, so the body keeps its arm markings
- [`Content.Server/_NF/Commands/GhostRespawnCommand.cs`](../../_NF/Commands/GhostRespawnCommand.cs): respawning instead of cryo loses the character's augments
- [`Content.Server/Database/ServerDbBase.cs`](../../Database/ServerDbBase.cs)
- [`Content.Server/Medical/HealthAnalyzerSystem.cs`](../../Medical/HealthAnalyzerSystem.cs): the cyberware in the body
- [`Content.Server/Preferences/Managers/ServerPreferencesManager.cs`](../../Preferences/Managers/ServerPreferencesManager.cs)
  - the balance the client last saw, to tell a stale copy
  - a client save can't unlock augments; new priced ones are bought from the bank here
  - the creator shows the balance, unlocks and dropped augments the save left
- [`Content.Shared/_Goobstation/Autosurgeon/AutoSurgeonSystem.cs`](../../../Content.Shared/_Goobstation/Autosurgeon/AutoSurgeonSystem.cs): augments reapply and detect upgrades
- [`Content.Shared/Body/Systems/SharedBodySystem.Parts.cs`](../../../Content.Shared/Body/Systems/SharedBodySystem.Parts.cs): a part cut loose for an augment isn't lost
- [`Content.Shared/Damage/Systems/StaminaSystem.cs`](../../../Content.Shared/Damage/Systems/StaminaSystem.cs)
  - who dealt it and with what, for the hand shield
  - source and weapon, for the hand shield
- [`Content.Shared/Humanoid/SharedHumanoidAppearanceSystem.cs`](../../../Content.Shared/Humanoid/SharedHumanoidAppearanceSystem.cs): swaps in the augmented parts and draws their styles
- [`Content.Shared/MedicalScanner/HealthAnalyzerScannedUserMessage.cs`](../../../Content.Shared/MedicalScanner/HealthAnalyzerScannedUserMessage.cs): the cyberware in the body, for the organs tab
- [`Content.Shared/Preferences/HumanoidCharacterProfile.cs`](../../../Content.Shared/Preferences/HumanoidCharacterProfile.cs): augments the species can't take are dropped
- [`Resources/Prototypes/_NF/Entities/World/Debris/wrecks.yml`](../../../Resources/Prototypes/_NF/Entities/World/Debris/wrecks.yml): scavenged cyberware, the dearer the rarer

<!-- WOLFGATE-GENERATED END -->
