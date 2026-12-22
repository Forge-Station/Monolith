forge-plate-zone-chest = торс
forge-plate-zone-arms = руки
forge-plate-zone-legs = ноги
forge-plate-zone-head = голова

forge-plate-class-light = лёгкий
forge-plate-class-medium = средний
forge-plate-class-heavy = тяжёлый

forge-plate-size-chest = нагрудная
forge-plate-size-limb = наплечно-набедренная
forge-plate-size-head = шлемовая

forge-plate-kind-light = лёгкая
forge-plate-kind-normal = обычная
forge-plate-kind-heavy = тяжёлая

forge-plate-popup-no-zone = В { $carrier } нет слота для { $plate }.
forge-plate-popup-wrong-size = { CAPITALIZE($plate) } не подходит по размеру для этого слота.
forge-plate-popup-too-heavy = { CAPITALIZE($plate) } слишком тяжёлая для { $carrier }.
forge-plate-popup-nowhere = Ничто из надетого не принимает { $plate }.
forge-plate-popup-inserting = Вы вставляете { $plate } в слот «{ $zone }»...
forge-plate-popup-broke = { CAPITALIZE($plate) } разлетается на куски!
forge-plate-popup-intact = { CAPITALIZE($plate) } не нуждается в ремонте.
forge-plate-popup-repaired = Вы залатали { $plate } до { $percent }%.

forge-plate-verb-remove = Вынуть плиту: { $zone }
forge-plate-verb-remove-message = Займёт несколько секунд; попадание по вам прервёт действие.

forge-plate-carrier-examine = [color=cyan]{ CAPITALIZE($class) }[/color] скафандр: снимает [color=cyan]{ $percent }%[/color] попадания до плиты. Без плиты снимает столько же, просто дальше идёт тело.
forge-plate-carrier-examine-slot = - { CAPITALIZE($zone) }: { $plate }, [color={ $color }]{ $percent }%[/color]
forge-plate-carrier-examine-empty = - { CAPITALIZE($zone) }: [color=red]нет плиты[/color]
forge-plate-carrier-examine-emp = [color=yellow]Электроника отключена после ЭМИ: щит, сервоприводы и специализации не работают.[/color]

forge-plate-examine = { CAPITALIZE($size) } пластина, вид: { $kind }, тир { $tier }.
forge-plate-examine-durability = Прочность: [color={ $color }]{ $current }/{ $max } ({ $percent }%)[/color]
forge-plate-examine-material = Урон «{ $type }» изнашивает её [color=orange]×{ $multiplier }[/color].
forge-plate-examine-melee = Удары в ближнем бою изнашивают её [color=orange]×{ $multiplier }[/color].
forge-plate-examine-speed = Замедляет носителя на [color=yellow]{ $percent }%[/color].
forge-plate-examine-contaminated = [color=lime]Пластина радиоактивна.[/color]
forge-plate-popup-patched = Вы накладываете лист на { $plate }: приварите его, чтобы довести плиту до { $percent }%.
forge-plate-popup-nothing-to-weld = Сначала наложите на { $plate } листы её материала, потом приварите их.
forge-plate-popup-decontaminated = Вы смываете радиацию с { $plate }.
forge-plate-examine-patched = [color=yellow]Листы наложены, но не приварены: сварка доведёт плиту до { $percent }%.[/color]
forge-plate-kit-start = Вы начинаете вставлять плиты из комплекта: { $count }.
forge-plate-kit-unpacked = Вы распаковываете комплект: плит — { $count }.
forge-plate-ui-verb = Бронепластины
forge-plate-ui-verb-message = Показать, какие плиты вставлены и насколько они изношены.
forge-plate-ui-title = Бронепластины: { $suit }
forge-plate-ui-class = Скафандр, класс «{ $class }»: снимает { $percent }% удара до плиты.
forge-plate-ui-plate = { $current }/{ $max } ({ $percent }%)
forge-plate-ui-empty = Слот пуст
forge-plate-ui-no-slot = Слота нет
forge-plate-popup-wrong-size-carrier = { CAPITALIZE($carrier) } принимает только плиты: { $sizes }. А { $plate } — { $size }.
forge-plate-popup-hand-empty = Сначала возьмите бронепластину в активную руку.
forge-plate-popup-too-far = Вы не дотягиваетесь до { $carrier }.
forge-plate-ui-helmet-only = Шлем: принимает одну шлемовую плиту.
forge-plate-ui-hint = Возьмите плиту в активную руку, чтобы вставить её. Вставка и снятие — 5 секунд, урон прерывает.
forge-plate-ui-hint-held = В руке: { $plate }. Нажмите «Вставить» у подходящего слота.
forge-plate-ui-in = в: { $carrier }
forge-plate-ui-insert = Вставить
forge-plate-ui-swap = Заменить
forge-plate-ui-remove = Снять
forge-plate-ui-insert-tip-empty = Сначала возьмите плиту в активную руку.
forge-plate-ui-insert-tip-wrong = Этот слот принимает: { $sizes }.
forge-plate-armor-examine-plates = - [color=yellow]Ударный[/color], [color=yellow]режущий[/color], [color=yellow]колющий[/color] и [color=yellow]высокотемпературный[/color] урон от атак держат [color=lightblue]бронепластины[/color].
forge-plate-armor-examine = - [color=yellow]Ударный[/color], [color=yellow]режущий[/color], [color=yellow]колющий[/color] и [color=yellow]высокотемпературный[/color] урон от атак держат [color=lightblue]бронепластины[/color]. От взрывов, огня и среды костюм снижает: { $list }.
forge-plate-armor-examine-part = { $type } [color=lightblue]{ $value }%[/color]
