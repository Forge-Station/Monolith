# Forge-Change: Russian translation of _WG/Planets/flight.ftl.
wg-shuttle-console-enter-atmosphere = Войти в атмосферу: { $planet }
wg-shuttle-console-atmosphere-mode-tooltip = В атмосфере:
    Обычные двигатели дают половину тяги.
    Посадочные двигатели дают полную тягу.
    Чтобы взлететь или висеть, нужна подъёмная сила 100%.
wg-flight-phase-orbit = На орбите: { $planet }
wg-flight-phase-landed = На земле: { $planet }
wg-flight-phase-lifting = Взлёт
wg-flight-phase-spooling = Раскрутка двигателей: { $countdown } с
wg-flight-phase-climbing = Набор высоты
wg-flight-phase-descending = Снижение
wg-flight-phase-hovering = Висение
wg-flight-phase-lift-lost = ПОТЕРЯ ПОДЪЁМНОЙ СИЛЫ: падение
wg-flight-ready = ГОТОВ К ВЗЛЁТУ
wg-flight-not-ready = НЕ ГОТОВ
wg-flight-check-lift = Подъёмная сила
wg-flight-check-lift-value = { $percent }% / 100%
wg-flight-check-power = Питание
wg-flight-check-power-ok = Норма, { $power } кВт
wg-flight-check-power-short = Не хватает { $short } кВт
wg-flight-check-hold = Не пускает: { $reason }
wg-flight-check-cargo = Груз
wg-flight-check-cargo-value = { $tonnes } т
wg-flight-fix-convert = Исправить: переделайте { $count } { $count ->
        [one] двигатель
        [few] двигателя
       *[other] двигателей
    } в посадочные.
wg-flight-fix-add = Исправить: добавьте ещё { $count } { $count ->
        [one] посадочный двигатель
        [few] посадочных двигателя
       *[other] посадочных двигателей
    }.
wg-flight-fix-convert-add = Исправить: переделайте все обычные двигатели ({ $convert }) и добавьте { $add } { $add ->
        [one] посадочный двигатель
        [few] посадочных двигателя
       *[other] посадочных двигателей
    }.
wg-flight-fix-power = Исправить: добавьте { $short } кВт питания.
wg-flight-hint-grounded = Чтобы взлететь, удерживайте набор высоты или нажмите «Взлёт».
wg-flight-hint-air = Набор высоты и снижение меняют высоту.
wg-flight-hint-orbit = Удерживайте снижение, чтобы войти в атмосферу.
wg-flight-landing-blocked = Здесь не сесть. Под корпусом что-то твёрдое.
wg-flight-busy = Этот корпус уже в движении.
wg-flight-descent-refused = Во входе в атмосферу отказано.
wg-flight-lift-warning = Подъёмная сила всего { $percent }%. Чтобы всё равно снизиться, нажмите «Войти в атмосферу» на консоли.
wg-flight-power-warning = Не хватает питания, чтобы висеть. Чтобы всё равно снизиться, нажмите «Войти в атмосферу» на консоли.
wg-flight-confirm-title = Вход в атмосферу
wg-flight-confirm-descend = Снижаться
wg-flight-confirm-abort = Остаться на орбите
wg-flight-confirm-text = { $planet }: подъёмная сила [color={ $colour }]{ $percent }%[/color] из 100%, нужных для висения.
    Питание для висения: { $power } кВт.
wg-flight-confirm-low-lift = Не хватает подъёмной силы: корпус будет опускаться и не сможет подняться обратно.
wg-flight-confirm-falling = Подъёмной силы слишком мало: корпус упадёт и разобьётся.
wg-flight-confirm-power-deficit = Не хватает питания: двигатели будут отключаться.
wg-thruster-atmosphere-mode = Режим атмосферы: половина тяги. Переделка в посадочный вернёт полную тягу.
wg-thruster-landing-converted = Посадочный двигатель: полная тяга в атмосфере.
wg-landing-kit-wrong-target = Примените комплект к линейному двигателю, а не к гироскопу.
wg-landing-kit-not-anchored = Сначала закрепите двигатель, потом переделывайте.
wg-landing-kit-converted = Двигатель переделан в посадочный: полная тяга в атмосфере.
wg-alert-lift-lost = Потеря подъёмной силы
wg-alert-lift-lost-desc = Корпусу больше не хватает подъёмной силы, чтобы держаться в воздухе.
wg-alert-lift-lost-announcement = Внимание: потеря подъёмной силы. Корпус снижается.
wg-alert-dont-sink = Не снижаться
wg-alert-dont-sink-desc = Корпус сошёл с орбиты и погружается в атмосферу.
wg-alert-dont-sink-announcement = Не снижаться. { $ship } сходит с орбиты и идёт вниз.
wg-alert-sink-rate = Скорость снижения
wg-alert-sink-rate-desc = Корпус снижается быстрее, чем может затормозить.
wg-alert-sink-rate-announcement = Скорость снижения. Скорость снижения.
wg-alert-terrain = Земля
wg-alert-terrain-desc = Земля приближается.
wg-alert-terrain-announcement = Земля. Впереди земля.
wg-alert-too-low-terrain = Слишком низко: земля
wg-alert-too-low-terrain-desc = Корпус ниже последнего безопасного уровня и без подъёмной силы.
wg-alert-too-low-terrain-announcement = Слишком низко. Земля.
wg-alert-pull-up = Тяни вверх
wg-alert-pull-up-desc = До удара считаные секунды.
wg-alert-pull-up-announcement = Тяни вверх. Тяни вверх.
wg-shuttle-console-orbit-stable = Орбита: стабильна
wg-shuttle-console-orbit-decaying = Сход с орбиты: { $seconds } с
wg-alert-orbit-decay = Сход с орбиты
wg-alert-orbit-decay-desc = Удержание позиции потеряно, корпус падает с орбиты.
wg-alert-orbit-decay-announcement = Сход с орбиты: удержание позиции потеряно. { $ship } падает с орбиты.
wg-alert-orbit-decay-countdown = Сход с орбиты: удержание позиции потеряно, до входа в атмосферу { $seconds } с.
wg-landing-kit-already-converted = Этот двигатель уже переделан в посадочный.
wg-landing-kit-out-of-reach = Подойдите ближе, чтобы переделать двигатель.
wg-crash-apc-fault-examine = Регулятор питания повреждён и временами отключается. Перенастройте его мультитулом.
wg-crash-apc-fault-repaired = Вы перенастраиваете повреждённый регулятор ЛКП. Питание снова стабильно.
wg-orbit-flight-refused = Здесь, наверху, нет воздуха, чтобы лететь.
wg-orbit-flight-stopped = Здесь, наверху, нет воздуха, и вы перестаёте лететь.
wg-orbit-flight-ceiling = Воздух над вами слишком разрежен. Выше не подняться.
