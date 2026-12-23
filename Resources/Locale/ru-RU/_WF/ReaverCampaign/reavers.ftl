# Forge-Change: Russian translation of the Wolfgate story and campaign strings.
# Faction name
wf-sector-faction-reavers = Пепельные риверы
wf-company-underground-description = «Подполье» — это чёрный рынок и те, кто на нём работает: беглецы, решалы и их босс. Риверы не трогают его корабли и экипажи.
wf-reaver-notice-entered = ВНИМАНИЕ: вы входите в пространство под контролем Пепельных риверов ({$callsign}). Их патрули атакуют без предупреждения и будут вас искать.
wf-reaver-notice-left = Вы покидаете пространство под контролем Пепельных риверов ({$callsign}).
wf-reaver-watch = Дозор сектора
wf-reaver-place-origin = центр сектора
# Threat tiers
wf-reaver-tier-0 = Нет
wf-reaver-tier-1 = Разрозненные
wf-reaver-tier-2 = Организованные
wf-reaver-tier-3 = Закрепившиеся
wf-reaver-tier-4 = Господствующие
wf-reaver-tier-5 = Всепоглощающие
wf-reaver-tier-rising = Угроза риверов растёт: {$tier}. Крепостей: {$strongholds}, занятых квадратов: {$cells}. Награда за крепость, талеров: {$bounty}.
wf-reaver-tier-falling = Угроза риверов спадает: {$tier}. Крепостей: {$strongholds}, занятых квадратов: {$cells}. Награда за крепость, талеров: {$bounty}.
wf-reaver-founded = Риверы построили крепость: квадрат {$callsign}, {$range} км, пеленг {$bearing}. Ориентир: {$station}. Награда, талеров: {$bounty}.
wf-reaver-regrouped = Риверы перегруппировались и построили новую крепость: квадрат {$callsign}, {$range} км, пеленг {$bearing}. Ориентир: {$station}. Награда, талеров: {$bounty}.
wf-reaver-broken = Крепость риверов разгромлена: квадрат {$callsign}, {$range} км, пеленг {$bearing}. Ориентир: {$station}. Освобождено квадратов: {$cells}. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено талеров: {$bounty}.
    }
wf-reaver-patrol-destroyed = Патруль риверов уничтожен: квадрат {$callsign}. Квадрат чист. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено талеров: {$bounty}.
    }
wf-reaver-patrol-destroyed-held = Патруль риверов уничтожен: квадрат {$callsign}. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено талеров: {$bounty}.
    }
wf-reaver-retaken = Квадрат {$callsign} отбит у риверов. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено талеров: {$bounty}.
    }
wf-reaver-clearing = Пространство риверов очищается. Квадраты: {$cells}. Активность дронов возобновится через {$minutes} мин. Покиньте район.
wf-reaver-defeated = Пепельные риверы разгромлены. Их крепостей больше нет, сектор чист.
wf-reaver-retake-name = возвращение квадрата {$callsign}
wf-reaver-blockade = Риверы идут блокировать подходы. Цель: {$station}, квадрат {$callsign}. Они займут квадрат через {$minutes} мин, если трафик не удержит трассу.
wf-reaver-convoy-launched = Конвой риверов идёт в квадрат {$callsign}, {$range} км, пеленг {$bearing}. Ориентир: {$station}. Остановите его, пока он не окопался.
wf-reaver-convoy-destroyed = Конвой риверов, шедший в квадрат {$callsign}, уничтожен. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено талеров: {$bounty}.
    }
wf-reaver-citadel-launched = Риверы возводят цитадель: квадрат {$callsign}, {$range} км, пеленг {$bearing}. Ориентир: {$station}. Остановите их, пока они не окопались.
wf-reaver-citadel-convoy-destroyed = Конвой цитадели, шедший в квадрат {$callsign}, уничтожен. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено талеров: {$bounty}.
    }
wf-reaver-citadel-raised = Риверы возвели цитадель: квадрат {$callsign}, {$range} км, пеленг {$bearing}. Ориентир: {$station}. Награда, талеров: {$bounty}.
wf-reaver-citadel-fallen = Цитадель риверов в квадрате {$callsign} пала. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено талеров: {$bounty}.
    } С Пепельными риверами покончено.
wf-reaver-reinforcement-launched = Подкрепление риверов идёт в квадрат {$callsign}, прибытие через {$minutes} мин.
wf-reaver-grown = Крепость риверов в квадрате {$callsign} выросла до уровня {$level}.
wf-reaver-reinforcement-destroyed = Подкрепление риверов, шедшее в квадрат {$callsign}, уничтожено. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено талеров: {$bounty}.
    }
wf-reaver-raid-warning-pa = Налётчики риверов идут к кораблю {$ship}: пеленг {$bearing}, {$range} км.
wf-reaver-raid-warning-radio = Налётчики риверов идут к кораблю {$ship}: пеленг {$bearing}, {$range} км.
wf-reaver-raid-station-warning = Налётчики риверов идут к станции. Цель: {$station}, пеленг {$bearing}, {$range} км.
wf-reaver-raid-hunting = Налётчики риверов охотятся на корабль {$ship}: пеленг {$bearing}, {$range} км.
wf-reaver-intercept-warning = Патруль риверов разворачивается на перехват корабля {$ship}: пеленг {$bearing}, {$range} км.
wf-reaver-response-launched = Канонерки риверов вылетают в квадрат {$callsign}, чтобы прогнать незваного гостя.
wf-reaver-response-destroyed = Канонерки риверов уничтожены: квадрат {$callsign}. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено талеров: {$bounty}.
    }
wf-reaver-cell-lost = Квадрат {$callsign} потерян. Новый владелец: {$faction}.
wf-reaver-legend = {$faction}: {$tier}, крепостей: {$strongholds}, квадратов: {$cells}, награда {$bounty}{$levels}{$citadel}
wf-reaver-legend-broken = {$faction}: разгромлены, крепостей не осталось
wf-reaver-legend-finished = {$faction}: уничтожены, крепостей осталось: {$strongholds}, квадратов: {$cells}
wf-reaver-legend-levels = , уровни: {$levels}
wf-reaver-legend-citadel = , цитадель в квадрате {$callsign}
wf-reaver-round-end = Риверы удерживали до {$peak} квадр. Основано крепостей: {$founded}, разгромлено: {$broken}, уничтожено патрулей: {$patrols}, остановлено конвоев: {$convoys}, совершено налётов: {$raids}.{$citadels} Игроки отбили квадратов: {$retaken}.
wf-reaver-round-end-citadels = {" "}Возведено цитаделей: {$raised}, пало: {$fallen}.
wf-reaver-round-end-broken = Риверов громили раз: {$count}.
wf-reaver-round-end-finished = С риверами было покончено, когда пала их цитадель.
wf-reaver-round-end-lost = Квадратов, потерянных риверами из-за вторжений: {$count}.
# wf_reavers command
cmd-wf_reavers-desc = Показывает кампанию Пепельных риверов и управляет ею.
cmd-wf_reavers-help = Использование: {$command} status | found [x y] | convoy | citadel | reinforce <stronghold uid> | tier <n> | spread | patrol | raid | intercept <grid uid> | respond <q> <r> | pause | resume | clear
    found сразу ставит базу 0 уровня (админский обход); convoy отправляет конвой из действующей крепости, как это делает кампания; citadel высылает цитадель сейчас на любом уровне, по одной за раз; reinforce отправляет крепости следующее подкрепление; respond шлёт отряд реагирования в оспариваемый квадрат риверов.
cmd-wf_reavers-hint-sub = Подкоманда
cmd-wf_reavers-hint-x = Координата x в метрах
cmd-wf_reavers-hint-y = Координата y в метрах
cmd-wf_reavers-hint-tier = Уровень угрозы
cmd-wf_reavers-hint-grid = Uid грида перехватываемого корабля
cmd-wf_reavers-hint-stronghold = Uid крепости
cmd-wf_reavers-hint-q = Столбец квадрата (q)
cmd-wf_reavers-hint-r = Строка квадрата (r)
cmd-wf_reavers-bad-cell = Это не квадрат: {$q} {$r}
cmd-wf_reavers-respond = Отряд реагирования вылетает в квадрат {$callsign}.
cmd-wf_reavers-respond-failed = Отряд отправить не удалось: квадрат не является оспариваемым квадратом риверов, его уже защищают или ни у одной крепости нет свободного места.
cmd-wf_reavers-no-campaign = При текущем пресете кампания риверов не идёт.
cmd-wf_reavers-status-header = Кампания {$campaign}: идёт {$running}, пауза {$paused}, уровень {$tier}, счёт {$score}.
cmd-wf_reavers-status-counts = Крепостей: {$strongholds}, квадратов: {$cells}, патрулей: {$patrols}, налётов: {$raids}.
cmd-wf_reavers-status-clocks = Секунд до расширения: {$spread}. Секунд до налёта: {$raid}.
cmd-wf_reavers-no-stronghold = Крепостей нет. Выполните wf_reavers found, чтобы поставить одну.
cmd-wf_reavers-status-switch-off = Крепостей нет и не будет: {$cvar} выключен. Выполните wf_reavers found, чтобы всё же поставить.
cmd-wf_reavers-status-mode-off = Крепостей нет и не будет: режим «Спорный сектор» не запущен. Администратор может включить его через {$cvar} или добавив правило (addgamerule WFReaverCampaignRule).
cmd-wf_reavers-status-not-in-round = Крепостей нет и не будет: раунд не идёт.
cmd-wf_reavers-status-paused = Крепостей нет и не будет: кампания на паузе. Выполните wf_reavers resume.
cmd-wf_reavers-status-runner-paused = Крепостей нет и не будет: планировщик событий на паузе, а с ним и кампания. Снимите паузу в окне «События».
cmd-wf_reavers-status-first-due = Крепостей нет. Первая появится через {$minutes} мин. Выполните wf_reavers found, чтобы поставить сейчас.
cmd-wf_reavers-status-regroup-due = Крепостей нет. Риверы перегруппируются через {$minutes} мин. Выполните wf_reavers found, чтобы поставить сейчас.
cmd-wf_reavers-status-founding-overdue = Крепостей нет. Основание уже должно произойти и повторяется каждую минуту, пока не найдётся квадрат. Выполните wf_reavers found, чтобы поставить сейчас.
cmd-wf_reavers-status-founding-untimed = Крепостей нет, отсчёт до основания не начат. Выполните wf_reavers found, чтобы поставить сейчас.
cmd-wf_reavers-status-stronghold = Крепость {$uid} в квадрате {$callsign}: уровень {$level}, {$prototype}, попаданий: {$hits}, патрулей: {$patrols}, подкреплений: {$reinforcements}{$state}.
cmd-wf_reavers-status-stronghold-inbound = , одно в пути
cmd-wf_reavers-status-stronghold-scattered = , расколота
cmd-wf_reavers-status-stronghold-citadel = , цитадель
cmd-wf_reavers-status-citadel-convoy = Конвой цитадели {$uid} идёт в квадрат {$callsign}: осталось {$range} км, в пути {$seconds} с.
cmd-wf_reavers-status-finished = С риверами покончено: их цитадель пала. В этом раунде ничего нового не появится; уцелевшие сражаются до конца. Выполните wf_reavers clear, чтобы снять это.
cmd-wf_reavers-status-citadel-due = Уровень 5: цитадель выйдет через {$seconds} с, когда найдётся подходящий квадрат.
cmd-wf_reavers-status-reinforcement = Подкрепление {$uid} для квадрата {$callsign}, уровень {$level}: {$phase}, {$range} км до базы, в пути {$seconds} с.
cmd-wf_reavers-status-intercept = Патруль {$patrol} перехватывает {$ship} ({$uid}) уже {$seconds} с.
cmd-wf_reavers-status-mark = {$ship} ({$uid}) помечен ещё {$seconds} с.
cmd-wf_reavers-status-convoy-out = Конвой в пути; следующее основание ждёт его прибытия или уничтожения.
cmd-wf_reavers-status-convoy = Конвой {$uid} идёт в квадрат {$callsign}: осталось {$range} км, в пути {$seconds} с.
cmd-wf_reavers-founded = Крепость {$uid} основана в квадрате {$callsign}.
cmd-wf_reavers-bad-stronghold = Это не действующая крепость: {$arg}
cmd-wf_reavers-reinforce = Подкрепление {$uid} отправлено к крепости в квадрате {$callsign}.
cmd-wf_reavers-reinforce-failed = Подкрепление отправить не удалось: крепость достигла предела уровня, одно уже в пути или нет свободного места.
cmd-wf_reavers-found-failed = Там нельзя основать крепость.
cmd-wf_reavers-convoy = Конвой {$uid} отправлен основать крепость в квадрате {$callsign}.
cmd-wf_reavers-citadel = Конвой цитадели {$uid} отправлен в квадрат {$callsign}.
cmd-wf_reavers-citadel-failed = Цитадель отправить не удалось: в кампании её нет, она уже стоит или в пути, с риверами покончено, нет подходящего квадрата или свободного места у крепости.
cmd-wf_reavers-convoy-failed = Конвой отправить не удалось: один уже в пути, нет подходящего квадрата или свободного места у крепости.
cmd-wf_reavers-bad-position = Это не координаты: {$x} {$y}
cmd-wf_reavers-bad-tier = Уровень должен быть от 0 до {$max}: {$arg}
cmd-wf_reavers-tier-set = Установлен уровень {$tier}.
cmd-wf_reavers-spread = Занят или оспорен один квадрат.
cmd-wf_reavers-spread-failed = Не удалось занять квадрат.
cmd-wf_reavers-patrol = Патруль отправлен из крепости в квадрате {$callsign}.
cmd-wf_reavers-patrol-failed = Не удалось отправить патруль.
cmd-wf_reavers-raid = Налёт начат.
cmd-wf_reavers-raid-failed = Не удалось начать налёт.
cmd-wf_reavers-bad-grid = Это не грид: {$arg}
cmd-wf_reavers-intercept = Патруль разворачивается на перехват {$ship}.
cmd-wf_reavers-intercept-failed = Не удалось отправить патруль на перехват {$ship}.
cmd-wf_reavers-paused = Кампания на паузе.
cmd-wf_reavers-resumed = Кампания возобновлена.
cmd-wf_reavers-cleared = Кампания очищена: завершено событий: {$count}.
# Encounter names
wf-reaver-name-stronghold = Крепость риверов {$designation}
wf-reaver-name-citadel = Цитадель риверов {$designation}
wf-reaver-name-level = {$name} (уровень {$level})
wf-reaver-name-reinforcement = Подкрепление риверов {$designation}
wf-reaver-name-patrol = Патруль риверов {$designation}
wf-reaver-name-raid = Налётчики риверов {$designation}
wf-reaver-name-response = Отряд реагирования риверов
wf-reaver-name-boarders = Абордажники риверов {$designation}
# Game mode
wf-reaver-preset-title = Спорный сектор
wf-reaver-preset-description = Обычный сектор с двумя угрозами на карте: Пепельные риверы строят крепости и расползаются, Автоматическая система обороны держит свою территорию, и обе дерутся за неё между собой.
