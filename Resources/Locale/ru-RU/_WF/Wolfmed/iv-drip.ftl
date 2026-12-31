wolfmed-iv-verb-attach = Подключить капельницу к { $target }
wolfmed-iv-verb-detach = Вынуть иглу
wolfmed-iv-verb-eject = Снять { $container }
wolfmed-iv-verb-mode-take = Режим забора крови
wolfmed-iv-verb-mode-inject = Режим вливания
wolfmed-iv-verb-category-rate = Скорость подачи
wolfmed-iv-verb-rate-stop = Стоп ({ $rate } ед./с)
wolfmed-iv-verb-rate-slow = Медленно ({ $rate } ед./с)
wolfmed-iv-verb-rate-normal = Нормально ({ $rate } ед./с)
wolfmed-iv-verb-rate-fast = Быстро ({ $rate } ед./с)
wolfmed-iv-attach-begin-user = Вы начинаете подключать { THE($drip) } к { THE($target) }.
wolfmed-iv-attach-begin-others = { CAPITALIZE(THE($user)) } начинает подключать { THE($drip) } к { THE($target) }...
wolfmed-iv-attach-done-user = Вы подключаете { THE($drip) } к { THE($target) }.
wolfmed-iv-attach-done-others = { CAPITALIZE(THE($user)) } подключает { THE($drip) } к { THE($target) }.
wolfmed-iv-detached = { CAPITALIZE(THE($target)) } отсоединён от { THE($drip) }.
wolfmed-iv-ripped-patient = Игла капельницы вырвана из вашей руки, оставив открытую кровоточащую рану!
wolfmed-iv-ripped-others = Игла капельницы вырвана из руки { THE($target) }!
wolfmed-iv-no-container = К { THE($drip) } ничего не подключено!
wolfmed-iv-cannot-inject = Вы не можете ввести иглу в { THE($target) }.
wolfmed-iv-too-far = { CAPITALIZE(THE($target)) } слишком далеко от { THE($drip) }.
wolfmed-iv-not-empty = На { THE($drip) } уже что-то висит.
wolfmed-iv-loaded = Вы вешаете { THE($container) } на { THE($drip) }.
wolfmed-iv-mode-now-inject = { CAPITALIZE(THE($drip)) } теперь вводит раствор.
wolfmed-iv-mode-now-take = { CAPITALIZE(THE($drip)) } теперь забирает кровь.
wolfmed-iv-rate-set = Скорость подачи установлена на { $rate } ед./с.
wolfmed-iv-pack-no-refill = Пакет крови нельзя наполнить повторно; повесьте мензурку или кувшин для забора крови.
wolfmed-iv-pings = звенит.
wolfmed-iv-beeps = громко пищит.
wolfmed-iv-examine-mode-inject = Подаёт раствор со скоростью { $rate } ед./с.
wolfmed-iv-examine-mode-take = Забирает кровь со скоростью { $rate } ед./с.
wolfmed-iv-examine-packs = Подключено: { $count ->
    [one] пакет крови
    [few] { $count } пакета крови
   *[other] { $count } пакетов крови
}, осталось { $units } ед. крови.
wolfmed-iv-examine-opened = На линии висит вскрытый пакет крови, осталось { $units } ед.
wolfmed-iv-examine-pack-take = Пакет крови нельзя наполнить повторно: для забора крови нужна мензурка или кувшин.
wolfmed-iv-examine-pack-refused = Пакеты крови не подходят для { THE($target) }.
wolfmed-iv-examine-container = Подключена ёмкость: { THE($container) } ({ $units } ед. жидкости).
wolfmed-iv-examine-container-empty = Подключена пустая ёмкость ({ $container }).
wolfmed-iv-examine-nothing = Ёмкость не подключена.
wolfmed-iv-examine-connected = Подключён пациент: { CAPITALIZE(THE($target)) }.
wolfmed-iv-examine-not-connected = Пациент не подключён.
alerts-wolfmed-iv-connected-name = Подключена капельница
alerts-wolfmed-iv-connected-desc = В вашей руке игла капельницы. Выньте её или возьмите стойку с собой, прежде чем отойти, иначе иглу вырвет.
