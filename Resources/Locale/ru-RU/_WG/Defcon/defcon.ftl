wg-defcon-sender = Командование обороны сектора
wg-defcon-title = DEFCON {$level}: {$name}
wg-defcon-chip-title = DEFCON {$level}
wg-defcon-pda = DEFCON: [color={$color}]{$level}[/color]
wg-defcon-body-rising = Сектор переведён на DEFCON {$level}, {$name}.
wg-defcon-body-falling = Сектор снижен до DEFCON {$level}, {$name}.
wg-defcon-body-reasons = Зафиксированные угрозы:
wg-defcon-body-reason = - {$reason}

wg-defcon-name-5 = FADE OUT
wg-defcon-name-4 = DOUBLE TAKE
wg-defcon-name-3 = ROUND HOUSE
wg-defcon-name-2 = FAST PACE
wg-defcon-name-1 = COCKED PISTOL

wg-defcon-desc-5 = Известных угроз нет. Обычное движение.
wg-defcon-desc-4 = Сообщено о враждебной активности. Держите наблюдение.
wg-defcon-desc-3 = Враждебная активность не стихает. Вооружитесь и летайте группой.
wg-defcon-desc-2 = Сектор под ударом. Гражданским держаться станций.
wg-defcon-desc-1 = Сектор захвачен. Всем экипажам — по боевым постам.

wg-defcon-reason-ads = Вторжение ADS, ступень {$tier}
wg-defcon-reason-reaver = Кампания Жнецов, ступень {$tier}
wg-defcon-reason-war = Открытая война ТСФ и СИВ
wg-defcon-reason-threats = {$count ->
    [one] Один враждебный контакт в секторе
    [few] {$count} враждебных контакта в секторе
   *[other] {$count} враждебных контактов в секторе
}
wg-defcon-reason-distress = {$count ->
    [one] Один открытый сигнал бедствия
    [few] {$count} открытых сигнала бедствия
   *[other] {$count} открытых сигналов бедствия
}
wg-defcon-reason-deaths = {$count ->
    [one] Одна смерть за последние минуты
    [few] {$count} смерти за последние минуты
   *[other] {$count} смертей за последние минуты
}
wg-defcon-reason-bias = Оценка командования сектора

cmd-wg_defcon-desc = Показывает и ведёт DEFCON сектора.
cmd-wg_defcon-help = Использование: {$command} status | set <1-5> | lock <1-5> | unlock | bias <score> | eval
    set сразу ставит уровень и снова отдаёт его угрозе; lock держит уровень до unlock; bias добавляет очки поверх источников; eval считает угрозу сейчас.
cmd-wg_defcon-hint-sub = Подкоманда
cmd-wg_defcon-hint-level = Уровень, от 1 (самый тяжёлый) до 5
cmd-wg_defcon-hint-bias = Добавляемые очки
cmd-wg_defcon-bad-level = Уровень должен быть от 1 до 5.
cmd-wg_defcon-bad-bias = Смещение должно быть числом.
cmd-wg_defcon-set = DEFCON установлен на {$level}.
cmd-wg_defcon-locked = DEFCON зафиксирован на {$level}.
cmd-wg_defcon-unlocked = DEFCON снова следует за угрозой.
cmd-wg_defcon-biased = Смещение DEFCON установлено на {$bias}.
cmd-wg_defcon-status = DEFCON {$level} ({$name}), счёт {$score}, пол {$floor}{$locked ->
    [true] , зафиксирован
   *[false] {""}
}
cmd-wg_defcon-status-line = {"  "}{$score}: {$reason}

cmd-wg_defconpanel-desc = Открывает панель DEFCON сектора.
cmd-wg_defconpanel-help = Использование: {$command}

wg-defcon-panel-button = DEFCON сектора
wg-defcon-panel-title = DEFCON сектора
wg-defcon-panel-level = [font size=20][color={$color}]DEFCON {$level}: {$name}[/color][/font]
wg-defcon-panel-status = Счёт {$score}, пол DEFCON {$floor}{$locked ->
    [true] , зафиксирован
   *[false] {""}
}
wg-defcon-panel-disabled = DEFCON выключен (wg.defcon.enabled).
wg-defcon-panel-set = Задать уровень
wg-defcon-panel-level-button = {$level}
wg-defcon-panel-lock = Зафиксировать
wg-defcon-panel-lock-tooltip = Держать уровень, пока его не снимут, независимо от угрозы.
wg-defcon-panel-announce = Объявить
wg-defcon-panel-unlock = Снять фиксацию
wg-defcon-panel-threat = Угроза
wg-defcon-panel-bias = Смещение
wg-defcon-panel-bias-tooltip = Очки поверх источников. Отрицательное значение успокаивает сектор.
wg-defcon-panel-bias-apply = Применить
wg-defcon-panel-evaluate = Посчитать сейчас
wg-defcon-panel-no-threats = Угроз не зафиксировано.
wg-defcon-panel-reason = {$score}: {$reason}
