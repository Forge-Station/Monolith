# Forge-Change: Russian translation of _WF/Planets/flight.ftl.
wf-shuttle-console-enter-atmosphere = Войти в атмосферу: { $planet }
wf-shuttle-console-atmosphere-mode-tooltip = В атмосфере:
    Обычные двигатели дают половину тяги.
    Посадочные двигатели дают полную тягу.
    Чтобы взлететь или висеть, нужна подъёмная сила 100%.
wf-flight-phase-orbit = На орбите: { $planet }
wf-flight-phase-landed = На земле: { $planet }
wf-flight-phase-lifting = Взлёт
wf-flight-phase-spooling = Раскрутка двигателей: { $countdown } с
wf-flight-phase-climbing = Набор высоты
wf-flight-phase-descending = Снижение
wf-flight-phase-hovering = Висение
wf-flight-phase-lift-lost = ПОТЕРЯ ПОДЪЁМНОЙ СИЛЫ: падение
wf-flight-ready = ГОТОВ К ВЗЛЁТУ
wf-flight-not-ready = НЕ ГОТОВ
wf-flight-check-lift = Подъёмная сила
wf-flight-check-lift-value = { $percent }% / 100%
wf-flight-check-power = Питание
wf-flight-check-power-ok = Норма, { $power } кВт
wf-flight-check-power-short = Не хватает { $short } кВт
wf-flight-check-hold = Не пускает: { $reason }
wf-flight-check-cargo = Груз
wf-flight-check-cargo-value = { $tonnes } т
wf-flight-fix-convert = Исправить: переделайте { $count } { $count ->
        [one] двигатель
        [few] двигателя
       *[other] двигателей
    } в посадочные.
wf-flight-fix-add = Исправить: добавьте ещё { $count } { $count ->
        [one] посадочный двигатель
        [few] посадочных двигателя
       *[other] посадочных двигателей
    }.
wf-flight-fix-convert-add = Исправить: переделайте все обычные двигатели ({ $convert }) и добавьте { $add } { $add ->
        [one] посадочный двигатель
        [few] посадочных двигателя
       *[other] посадочных двигателей
    }.
wf-flight-fix-power = Исправить: добавьте { $short } кВт питания.
wf-flight-hint-grounded = Чтобы взлететь, удерживайте набор высоты или нажмите «Взлёт».
wf-flight-hint-air = Набор высоты и снижение меняют высоту.
wf-flight-hint-orbit = Удерживайте снижение, чтобы войти в атмосферу.
wf-flight-landing-blocked = Здесь не сесть. Под корпусом что-то твёрдое.
wf-flight-busy = Этот корпус уже в движении.
wf-flight-descent-refused = Во входе в атмосферу отказано.
wf-flight-lift-warning = Подъёмная сила всего { $percent }%. Чтобы всё равно снизиться, нажмите «Войти в атмосферу» на консоли.
wf-flight-power-warning = Не хватает питания, чтобы висеть. Чтобы всё равно снизиться, нажмите «Войти в атмосферу» на консоли.
wf-flight-confirm-title = Вход в атмосферу
wf-flight-confirm-descend = Снижаться
wf-flight-confirm-abort = Остаться на орбите
wf-flight-confirm-text = { $planet }: подъёмная сила [color={ $colour }]{ $percent }%[/color] из 100%, нужных для висения.
    Питание для висения: { $power } кВт.
wf-flight-confirm-low-lift = Не хватает подъёмной силы: корпус будет опускаться и не сможет подняться обратно.
wf-flight-confirm-falling = Подъёмной силы слишком мало: корпус упадёт и разобьётся.
wf-flight-confirm-power-deficit = Не хватает питания: двигатели будут отключаться.
wf-thruster-atmosphere-mode = Режим атмосферы: половина тяги. Переделка в посадочный вернёт полную тягу.
wf-thruster-landing-converted = Посадочный двигатель: полная тяга в атмосфере.
wf-landing-kit-wrong-target = Примените комплект к линейному двигателю, а не к гироскопу.
wf-landing-kit-not-anchored = Сначала закрепите двигатель, потом переделывайте.
wf-landing-kit-converted = Двигатель переделан в посадочный: полная тяга в атмосфере.
wf-alert-lift-lost = Потеря подъёмной силы
wf-alert-lift-lost-desc = Корпусу больше не хватает подъёмной силы, чтобы держаться в воздухе.
wf-alert-lift-lost-announcement = Внимание: потеря подъёмной силы. Корпус снижается.
wf-alert-dont-sink = Не снижаться
wf-alert-dont-sink-desc = Корпус сошёл с орбиты и погружается в атмосферу.
wf-alert-dont-sink-announcement = Не снижаться. { $ship } сходит с орбиты и идёт вниз.
wf-alert-sink-rate = Скорость снижения
wf-alert-sink-rate-desc = Корпус снижается быстрее, чем может затормозить.
wf-alert-sink-rate-announcement = Скорость снижения. Скорость снижения.
wf-alert-terrain = Земля
wf-alert-terrain-desc = Земля приближается.
wf-alert-terrain-announcement = Земля. Впереди земля.
wf-alert-too-low-terrain = Слишком низко: земля
wf-alert-too-low-terrain-desc = Корпус ниже последнего безопасного уровня и без подъёмной силы.
wf-alert-too-low-terrain-announcement = Слишком низко. Земля.
wf-alert-pull-up = Тяни вверх
wf-alert-pull-up-desc = До удара считаные секунды.
wf-alert-pull-up-announcement = Тяни вверх. Тяни вверх.
wf-shuttle-console-orbit-stable = Орбита: стабильна
wf-shuttle-console-orbit-decaying = Сход с орбиты: { $seconds } с
wf-alert-orbit-decay = Сход с орбиты
wf-alert-orbit-decay-desc = Удержание позиции потеряно, корпус падает с орбиты.
wf-alert-orbit-decay-announcement = Сход с орбиты: удержание позиции потеряно. { $ship } падает с орбиты.
wf-alert-orbit-decay-countdown = Сход с орбиты: удержание позиции потеряно, до входа в атмосферу { $seconds } с.
wf-landing-kit-already-converted = Этот двигатель уже переделан в посадочный.
wf-landing-kit-out-of-reach = Подойдите ближе, чтобы переделать двигатель.
wf-crash-apc-fault-examine = Регулятор питания повреждён и временами отключается. Перенастройте его мультитулом.
wf-crash-apc-fault-repaired = Вы перенастраиваете повреждённый регулятор ЛКП. Питание снова стабильно.
wf-orbit-flight-refused = Здесь, наверху, нет воздуха, чтобы лететь.
wf-orbit-flight-stopped = Здесь, наверху, нет воздуха, и вы перестаёте лететь.
wf-orbit-flight-ceiling = Воздух над вами слишком разрежен. Выше не подняться.
