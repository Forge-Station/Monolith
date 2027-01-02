# Forge-Change: Russian translation of the Wolfgate story and campaign strings.
# Faction name
wg-sector-faction-reavers = Пепельные риверы
wg-company-underground-description = «Подполье» — это чёрный рынок и те, кто на нём работает: беглецы, решалы и их босс. Риверы не трогают его корабли и экипажи.
wg-reaver-notice-entered = ВНИМАНИЕ: вы входите в пространство под контролем Пепельных риверов ({$callsign}). Их патрули атакуют без предупреждения и будут вас искать.
wg-reaver-notice-left = Вы покидаете пространство под контролем Пепельных риверов ({$callsign}).
wg-reaver-watch = Дозор сектора
wg-reaver-place-origin = центр сектора
# Threat tiers
wg-reaver-tier-0 = Нет
wg-reaver-tier-1 = Разрозненные
wg-reaver-tier-2 = Организованные
wg-reaver-tier-3 = Закрепившиеся
wg-reaver-tier-4 = Господствующие
wg-reaver-tier-5 = Всепоглощающие
wg-reaver-tier-rising = Угроза риверов растёт: {$tier}. Крепостей: {$strongholds}, занятых квадратов: {$cells}. Награда за крепость, талеров: {$bounty}.
wg-reaver-tier-falling = Угроза риверов спадает: {$tier}. Крепостей: {$strongholds}, занятых квадратов: {$cells}. Награда за крепость, талеров: {$bounty}.
wg-reaver-founded = Риверы построили крепость: квадрат {$callsign}, {$range} км, пеленг {$bearing}. Ориентир: {$station}. Награда, талеров: {$bounty}.
wg-reaver-regrouped = Риверы перегруппировались и построили новую крепость: квадрат {$callsign}, {$range} км, пеленг {$bearing}. Ориентир: {$station}. Награда, талеров: {$bounty}.
wg-reaver-broken = Крепость риверов разгромлена: квадрат {$callsign}, {$range} км, пеленг {$bearing}. Ориентир: {$station}. Освобождено квадратов: {$cells}. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено талеров: {$bounty}.
    }
wg-reaver-patrol-destroyed = Патруль риверов уничтожен: квадрат {$callsign}. Квадрат чист. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено талеров: {$bounty}.
    }
wg-reaver-patrol-destroyed-held = Патруль риверов уничтожен: квадрат {$callsign}. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено талеров: {$bounty}.
    }
wg-reaver-retaken = Квадрат {$callsign} отбит у риверов. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено талеров: {$bounty}.
    }
wg-reaver-clearing = Пространство риверов очищается. Квадраты: {$cells}. Активность дронов возобновится через {$minutes} мин. Покиньте район.
wg-reaver-defeated = Пепельные риверы разгромлены. Их крепостей больше нет, сектор чист.
wg-reaver-retake-name = возвращение квадрата {$callsign}
wg-reaver-blockade = Риверы идут блокировать подходы. Цель: {$station}, квадрат {$callsign}. Они займут квадрат через {$minutes} мин, если трафик не удержит трассу.
wg-reaver-convoy-launched = Конвой риверов идёт в квадрат {$callsign}, {$range} км, пеленг {$bearing}. Ориентир: {$station}. Остановите его, пока он не окопался.
wg-reaver-convoy-destroyed = Конвой риверов, шедший в квадрат {$callsign}, уничтожен. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено талеров: {$bounty}.
    }
wg-reaver-citadel-launched = Риверы возводят цитадель: квадрат {$callsign}, {$range} км, пеленг {$bearing}. Ориентир: {$station}. Остановите их, пока они не окопались.
wg-reaver-citadel-convoy-destroyed = Конвой цитадели, шедший в квадрат {$callsign}, уничтожен. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено талеров: {$bounty}.
    }
wg-reaver-citadel-raised = Риверы возвели цитадель: квадрат {$callsign}, {$range} км, пеленг {$bearing}. Ориентир: {$station}. Награда, талеров: {$bounty}.
wg-reaver-citadel-fallen = Цитадель риверов в квадрате {$callsign} пала. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено талеров: {$bounty}.
    } С Пепельными риверами покончено.
wg-reaver-reinforcement-launched = Подкрепление риверов идёт в квадрат {$callsign}, прибытие через {$minutes} мин.
wg-reaver-grown = Крепость риверов в квадрате {$callsign} выросла до уровня {$level}.
wg-reaver-reinforcement-destroyed = Подкрепление риверов, шедшее в квадрат {$callsign}, уничтожено. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено талеров: {$bounty}.
    }
wg-reaver-raid-warning-pa = Налётчики риверов идут к кораблю {$ship}: пеленг {$bearing}, {$range} км.
wg-reaver-raid-warning-radio = Налётчики риверов идут к кораблю {$ship}: пеленг {$bearing}, {$range} км.
wg-reaver-raid-station-warning = Налётчики риверов идут к станции. Цель: {$station}, пеленг {$bearing}, {$range} км.
wg-reaver-raid-hunting = Налётчики риверов охотятся на корабль {$ship}: пеленг {$bearing}, {$range} км.
wg-reaver-intercept-warning = Патруль риверов разворачивается на перехват корабля {$ship}: пеленг {$bearing}, {$range} км.
wg-reaver-response-launched = Канонерки риверов вылетают в квадрат {$callsign}, чтобы прогнать незваного гостя.
wg-reaver-response-destroyed = Канонерки риверов уничтожены: квадрат {$callsign}. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено талеров: {$bounty}.
    }
wg-reaver-cell-lost = Квадрат {$callsign} потерян. Новый владелец: {$faction}.
wg-reaver-legend = {$faction}: {$tier}, крепостей: {$strongholds}, квадратов: {$cells}, награда {$bounty}{$levels}{$citadel}
wg-reaver-legend-broken = {$faction}: разгромлены, крепостей не осталось
wg-reaver-legend-finished = {$faction}: уничтожены, крепостей осталось: {$strongholds}, квадратов: {$cells}
wg-reaver-legend-levels = , уровни: {$levels}
wg-reaver-legend-citadel = , цитадель в квадрате {$callsign}
wg-reaver-round-end = Риверы удерживали до {$peak} квадр. Основано крепостей: {$founded}, разгромлено: {$broken}, уничтожено патрулей: {$patrols}, остановлено конвоев: {$convoys}, совершено налётов: {$raids}.{$citadels} Игроки отбили квадратов: {$retaken}.
wg-reaver-round-end-citadels = {" "}Возведено цитаделей: {$raised}, пало: {$fallen}.
wg-reaver-round-end-broken = Риверов громили раз: {$count}.
wg-reaver-round-end-finished = С риверами было покончено, когда пала их цитадель.
wg-reaver-round-end-lost = Квадратов, потерянных риверами из-за вторжений: {$count}.
# wg_reavers command
cmd-wg_reavers-desc = Показывает кампанию Пепельных риверов и управляет ею.
cmd-wg_reavers-help = Использование: {$command} status | found [x y] | convoy | citadel | reinforce <stronghold uid> | tier <n> | spread | patrol | raid | intercept <grid uid> | respond <q> <r> | pause | resume | clear
    found сразу ставит базу 0 уровня (админский обход); convoy отправляет конвой из действующей крепости, как это делает кампания; citadel высылает цитадель сейчас на любом уровне, по одной за раз; reinforce отправляет крепости следующее подкрепление; respond шлёт отряд реагирования в оспариваемый квадрат риверов.
cmd-wg_reavers-hint-sub = Подкоманда
cmd-wg_reavers-hint-x = Координата x в метрах
cmd-wg_reavers-hint-y = Координата y в метрах
cmd-wg_reavers-hint-tier = Уровень угрозы
cmd-wg_reavers-hint-grid = Uid грида перехватываемого корабля
cmd-wg_reavers-hint-stronghold = Uid крепости
cmd-wg_reavers-hint-q = Столбец квадрата (q)
cmd-wg_reavers-hint-r = Строка квадрата (r)
cmd-wg_reavers-bad-cell = Это не квадрат: {$q} {$r}
cmd-wg_reavers-respond = Отряд реагирования вылетает в квадрат {$callsign}.
cmd-wg_reavers-respond-failed = Отряд отправить не удалось: квадрат не является оспариваемым квадратом риверов, его уже защищают или ни у одной крепости нет свободного места.
cmd-wg_reavers-no-campaign = При текущем пресете кампания риверов не идёт.
cmd-wg_reavers-status-header = Кампания {$campaign}: идёт {$running}, пауза {$paused}, уровень {$tier}, счёт {$score}.
cmd-wg_reavers-status-counts = Крепостей: {$strongholds}, квадратов: {$cells}, патрулей: {$patrols}, налётов: {$raids}.
cmd-wg_reavers-status-clocks = Секунд до расширения: {$spread}. Секунд до налёта: {$raid}.
cmd-wg_reavers-no-stronghold = Крепостей нет. Выполните wg_reavers found, чтобы поставить одну.
cmd-wg_reavers-status-switch-off = Крепостей нет и не будет: {$cvar} выключен. Выполните wg_reavers found, чтобы всё же поставить.
cmd-wg_reavers-status-mode-off = Крепостей нет и не будет: режим «Спорный сектор» не запущен. Администратор может включить его через {$cvar} или добавив правило (addgamerule WGReaverCampaignRule).
cmd-wg_reavers-status-not-in-round = Крепостей нет и не будет: раунд не идёт.
cmd-wg_reavers-status-paused = Крепостей нет и не будет: кампания на паузе. Выполните wg_reavers resume.
cmd-wg_reavers-status-runner-paused = Крепостей нет и не будет: планировщик событий на паузе, а с ним и кампания. Снимите паузу в окне «События».
cmd-wg_reavers-status-first-due = Крепостей нет. Первая появится через {$minutes} мин. Выполните wg_reavers found, чтобы поставить сейчас.
cmd-wg_reavers-status-regroup-due = Крепостей нет. Риверы перегруппируются через {$minutes} мин. Выполните wg_reavers found, чтобы поставить сейчас.
cmd-wg_reavers-status-founding-overdue = Крепостей нет. Основание уже должно произойти и повторяется каждую минуту, пока не найдётся квадрат. Выполните wg_reavers found, чтобы поставить сейчас.
cmd-wg_reavers-status-founding-untimed = Крепостей нет, отсчёт до основания не начат. Выполните wg_reavers found, чтобы поставить сейчас.
cmd-wg_reavers-status-stronghold = Крепость {$uid} в квадрате {$callsign}: уровень {$level}, {$prototype}, попаданий: {$hits}, патрулей: {$patrols}, подкреплений: {$reinforcements}{$state}.
cmd-wg_reavers-status-stronghold-inbound = , одно в пути
cmd-wg_reavers-status-stronghold-scattered = , расколота
cmd-wg_reavers-status-stronghold-citadel = , цитадель
cmd-wg_reavers-status-citadel-convoy = Конвой цитадели {$uid} идёт в квадрат {$callsign}: осталось {$range} км, в пути {$seconds} с.
cmd-wg_reavers-status-finished = С риверами покончено: их цитадель пала. В этом раунде ничего нового не появится; уцелевшие сражаются до конца. Выполните wg_reavers clear, чтобы снять это.
cmd-wg_reavers-status-citadel-due = Уровень 5: цитадель выйдет через {$seconds} с, когда найдётся подходящий квадрат.
cmd-wg_reavers-status-reinforcement = Подкрепление {$uid} для квадрата {$callsign}, уровень {$level}: {$phase}, {$range} км до базы, в пути {$seconds} с.
cmd-wg_reavers-status-intercept = Патруль {$patrol} перехватывает {$ship} ({$uid}) уже {$seconds} с.
cmd-wg_reavers-status-mark = {$ship} ({$uid}) помечен ещё {$seconds} с.
cmd-wg_reavers-status-convoy-out = Конвой в пути; следующее основание ждёт его прибытия или уничтожения.
cmd-wg_reavers-status-convoy = Конвой {$uid} идёт в квадрат {$callsign}: осталось {$range} км, в пути {$seconds} с.
cmd-wg_reavers-founded = Крепость {$uid} основана в квадрате {$callsign}.
cmd-wg_reavers-bad-stronghold = Это не действующая крепость: {$arg}
cmd-wg_reavers-reinforce = Подкрепление {$uid} отправлено к крепости в квадрате {$callsign}.
cmd-wg_reavers-reinforce-failed = Подкрепление отправить не удалось: крепость достигла предела уровня, одно уже в пути или нет свободного места.
cmd-wg_reavers-found-failed = Там нельзя основать крепость.
cmd-wg_reavers-convoy = Конвой {$uid} отправлен основать крепость в квадрате {$callsign}.
cmd-wg_reavers-citadel = Конвой цитадели {$uid} отправлен в квадрат {$callsign}.
cmd-wg_reavers-citadel-failed = Цитадель отправить не удалось: в кампании её нет, она уже стоит или в пути, с риверами покончено, нет подходящего квадрата или свободного места у крепости.
cmd-wg_reavers-convoy-failed = Конвой отправить не удалось: один уже в пути, нет подходящего квадрата или свободного места у крепости.
cmd-wg_reavers-bad-position = Это не координаты: {$x} {$y}
cmd-wg_reavers-bad-tier = Уровень должен быть от 0 до {$max}: {$arg}
cmd-wg_reavers-tier-set = Установлен уровень {$tier}.
cmd-wg_reavers-spread = Занят или оспорен один квадрат.
cmd-wg_reavers-spread-failed = Не удалось занять квадрат.
cmd-wg_reavers-patrol = Патруль отправлен из крепости в квадрате {$callsign}.
cmd-wg_reavers-patrol-failed = Не удалось отправить патруль.
cmd-wg_reavers-raid = Налёт начат.
cmd-wg_reavers-raid-failed = Не удалось начать налёт.
cmd-wg_reavers-bad-grid = Это не грид: {$arg}
cmd-wg_reavers-intercept = Патруль разворачивается на перехват {$ship}.
cmd-wg_reavers-intercept-failed = Не удалось отправить патруль на перехват {$ship}.
cmd-wg_reavers-paused = Кампания на паузе.
cmd-wg_reavers-resumed = Кампания возобновлена.
cmd-wg_reavers-cleared = Кампания очищена: завершено событий: {$count}.
# Encounter names
wg-reaver-name-stronghold = Крепость риверов {$designation}
wg-reaver-name-citadel = Цитадель риверов {$designation}
wg-reaver-name-level = {$name} (уровень {$level})
wg-reaver-name-reinforcement = Подкрепление риверов {$designation}
wg-reaver-name-patrol = Патруль риверов {$designation}
wg-reaver-name-raid = Налётчики риверов {$designation}
wg-reaver-name-response = Отряд реагирования риверов
wg-reaver-name-boarders = Абордажники риверов {$designation}
# Game mode
wg-reaver-preset-title = Спорный сектор
wg-reaver-preset-description = Обычный сектор с двумя угрозами на карте: Пепельные риверы строят крепости и расползаются, Автоматическая система обороны держит свою территорию, и обе дерутся за неё между собой.
