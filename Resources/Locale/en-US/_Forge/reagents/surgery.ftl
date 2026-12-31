reagent-name-forge-regenerin = regenerin
reagent-desc-forge-regenerin = Slowly closes small wounds all over the body. Serious wounds, lodged rounds and charred tissue are left to a doctor.

reagent-name-forge-coagulin = coagulin
reagent-desc-forge-coagulin = Holds internal bleeding: ten units for five minutes, ten minutes at most. Not a cure: without surgery the blood runs again. An overdose clots the lungs.

reagent-name-forge-organostat = organostat
reagent-desc-forge-organostat = Restores damaged organs bit by bit, but only to half. The brain, failed organs and implants are beyond it.

reagent-name-forge-cerebrin = cerebrin
reagent-desc-forge-cerebrin = Speeds recovery from a concussion. Rest in a medical bed makes it work better.

reagent-name-forge-surgical-stabilizer = surgical stabilizer
reagent-desc-forge-surgical-stabilizer = Surgery goes faster and hurts the patient less. Works only on an operating table or in an autodoc.

reagent-effect-guidebook-forge-mend-minor-wounds =
    { $chance ->
        [1] Closes
       *[other] chance to close
    } every wound under { NATURALFIXED($max, 0) } severity by { NATURALFIXED($amount, 2) } per metabolism tick
reagent-effect-guidebook-forge-hold-internal-bleeding =
    { $chance ->
        [1] Holds
       *[other] chance to hold
    } internal bleeding for { $seconds } seconds per unit, up to { $minutes } minutes
reagent-effect-guidebook-forge-ease-concussion =
    { $chance ->
        [1] Speeds
       *[other] chance to speed
    } recovery from a concussion: ×{ NATURALFIXED($factor, 1) }
reagent-effect-guidebook-forge-restore-organs =
    { $chance ->
        [1] Restores
       *[other] chance to restore
    } { NATURALFIXED($amount, 2) } health to damaged organs per metabolism tick, up to { $limit }%
reagent-effect-guidebook-forge-stabilize-surgery =
    { $chance ->
        [1] Speeds
       *[other] chance to speed
    } surgery on a table by { $speed }% and cuts its pain by { $pain }%

ent-ForgeRegenerinChemistryBottle = regenerin bottle
ent-ForgeCoagulinChemistryBottle = coagulin bottle
ent-ForgeOrganostatChemistryBottle = organostat bottle
ent-ForgeCerebrinChemistryBottle = cerebrin bottle
ent-ForgeSurgicalStabilizerChemistryBottle = surgical stabilizer bottle
ent-ForgeRegenerinPill = regenerin pill
    .desc = Closes scratches and small wounds all over the body. Useless against a serious wound, which still needs a suture or a surgeon.
ent-ForgeRegenerinPillCanister = regenerin pill canister
ent-ForgeCoagulinPen = coagulin pen
    .desc = Holds internal bleeding for about five minutes, long enough to reach a table. Cures nothing, the bleed comes back.
