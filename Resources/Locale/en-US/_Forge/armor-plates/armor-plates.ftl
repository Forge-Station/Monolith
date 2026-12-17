forge-plate-zone-chest = torso
forge-plate-zone-arms = arms
forge-plate-zone-legs = legs
forge-plate-zone-head = head

forge-plate-class-light = light
forge-plate-class-medium = medium
forge-plate-class-heavy = heavy

forge-plate-size-chest = chest
forge-plate-size-limb = limb
forge-plate-size-head = helmet

forge-plate-kind-light = light
forge-plate-kind-normal = standard
forge-plate-kind-heavy = heavy

forge-plate-popup-no-zone = {CAPITALIZE(THE($carrier))} has no slot for {THE($plate)}.
forge-plate-popup-wrong-size = {CAPITALIZE(THE($plate))} is cut for another slot.
forge-plate-popup-too-heavy = {CAPITALIZE(THE($plate))} is too heavy for {THE($carrier)}.
forge-plate-popup-nowhere = Nothing you wear takes {THE($plate)}.
forge-plate-popup-inserting = You start fitting {THE($plate)} into the {$zone} slot...
forge-plate-popup-broke = {CAPITALIZE(THE($plate))} shatters!
forge-plate-popup-intact = {CAPITALIZE(THE($plate))} needs no repair.
forge-plate-popup-repaired = You patch {THE($plate)} up to {$percent}%.

forge-plate-verb-remove = Pull out the {$zone} plate
forge-plate-verb-remove-message = Takes a few seconds; getting hit interrupts it.

forge-plate-carrier-examine = A [color=cyan]{$class}[/color] suit: it takes [color=cyan]{$percent}%[/color] off a hit before the plate. Without a plate it still takes that much off on its own.
forge-plate-carrier-examine-slot = - {CAPITALIZE($zone)}: {$plate}, [color={$color}]{$percent}%[/color]
forge-plate-carrier-examine-empty = - {CAPITALIZE($zone)}: [color=red]no plate[/color]
forge-plate-carrier-examine-emp = [color=yellow]Its electronics are down after an EMP: no shield, servos or specialisations.[/color]

forge-plate-examine = A {$kind} {$size} plate, tier {$tier}.
forge-plate-examine-durability = Durability: [color={$color}]{$current}/{$max} ({$percent}%)[/color]
forge-plate-examine-material = {$type} damage wears it [color=orange]x{$multiplier}[/color].
forge-plate-examine-melee = Melee blows wear it [color=orange]x{$multiplier}[/color].
forge-plate-examine-speed = Slows the wearer by [color=yellow]{$percent}%[/color].
forge-plate-examine-contaminated = [color=lime]It is radioactive.[/color]
forge-plate-popup-patched = You fit a sheet onto {THE($plate)}: weld it in to bring it to {$percent}%.
forge-plate-popup-nothing-to-weld = Fit sheets of its material onto {THE($plate)} first, then weld them in.
forge-plate-popup-decontaminated = You wash the radiation off {THE($plate)}.
forge-plate-examine-patched = [color=yellow]Sheets are fitted but not welded in: a welder brings it to {$percent}%.[/color]
forge-plate-kit-start = You start fitting the kit's plates: {$count}.
forge-plate-kit-unpacked = You unpack the kit: {$count} plates.
forge-plate-ui-verb = Plates
forge-plate-ui-verb-message = Show which plates are fitted and how worn they are.
forge-plate-ui-title = Plates: {$suit}
forge-plate-ui-class = {CAPITALIZE($class)} suit: takes {$percent}% off a hit before the plate.
forge-plate-ui-plate = {$current}/{$max} ({$percent}%)
forge-plate-ui-empty = Empty slot
forge-plate-ui-no-slot = No slot
forge-plate-popup-wrong-size-carrier = {CAPITALIZE(THE($carrier))} only takes {$sizes} plates, and {THE($plate)} is a {$size} plate.
forge-plate-popup-hand-empty = Take a plate in your active hand first.
forge-plate-popup-too-far = You can't reach {THE($carrier)}.
forge-plate-ui-helmet-only = A helmet: it takes one helmet plate.
forge-plate-ui-hint = Take a plate in your active hand to fit it. Fitting or removing takes 5 seconds; damage interrupts it.
forge-plate-ui-hint-held = In hand: {$plate}. Press "Fit" on a slot it suits.
forge-plate-ui-in = in {$carrier}
forge-plate-ui-insert = Fit
forge-plate-ui-swap = Swap
forge-plate-ui-remove = Remove
forge-plate-ui-insert-tip-empty = Take a plate in your active hand first.
forge-plate-ui-insert-tip-wrong = This slot takes: {$sizes}.
forge-plate-armor-examine-plates = - [color=yellow]Blunt[/color], [color=yellow]slash[/color], [color=yellow]piercing[/color] and [color=yellow]heat[/color] damage from attacks is held by the [color=lightblue]plates[/color].
forge-plate-armor-examine = - [color=yellow]Blunt[/color], [color=yellow]slash[/color], [color=yellow]piercing[/color] and [color=yellow]heat[/color] damage from attacks is held by the [color=lightblue]plates[/color]. Against blasts, fire and other surroundings the suit cuts: {$list}.
forge-plate-armor-examine-part = {$type} [color=lightblue]{$value}%[/color]
