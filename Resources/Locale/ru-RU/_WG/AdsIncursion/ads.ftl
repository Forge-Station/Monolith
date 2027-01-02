# Forge-Change: Russian translation of the Wolfgate story and campaign strings.
wg-sector-faction-ads = Автоматическая система обороны
wg-company-ads-description = Автоматическая система обороны — это кремниевый флот времён до Раскола, вновь пробудившийся и исполняющий свои директивы до буквы. Он разоружает флоты и риверов, удерживает территорию, не касаясь станций, и выводит из строя всё, что её пересекает. Он не охотится и не останавливается.
wg-ads-notice-entered = ДИРЕКТИВА: вы входите в запретную зону Автоматической системы обороны ({$callsign}). Ваше судно будет опрошено. Боеспособности лишаются только заявленные угрозы и нападающие.
wg-ads-notice-left = ДИРЕКТИВА: вы покидаете запретную зону Автоматической системы обороны ({$callsign}). Опрос закрыт. Подчинение зафиксировано.
wg-ads-title-captain = Командное ядро
wg-ads-title-pilot = Юнит управления
wg-ads-title-radio-operator = Юнит связи
wg-ads-title-gunner = Юнит управления огнём
wg-ads-title-engineer = Реакторный юнит
wg-ads-title-deckhand = Ремонтный юнит
wg-ads-title-marine = Караульный юнит
wg-ads-name-node = Узел ADS
wg-ads-name-sentinel = Страж ADS
wg-ads-name-sweep = Зачистка ADS
wg-ads-name-interdictor = Перехватчик ADS
wg-ads-name-deployment = Развёртывание ADS
wg-ads-name-dreadnought = Дредноут ADS
wg-ads-cargo-tech = технологии ADS времён до Раскола
wg-ads-zone-warn-1 = ДИРЕКТИВА РАЗОРУЖЕНИЯ. {$intruder}, вы на {$distance} метров внутри запретной зоны. Суда подлежат опросу; огонь ведётся только по заявленным угрозам и нападающим. Вы — одна из них. Покиньте зону.
wg-ads-zone-warn-2 = ДИРЕКТИВА РАЗОРУЖЕНИЯ. {$intruder}, вы занесены в реестр угроз. Огонь ведётся только по заявленным угрозам и нападающим. Отключите вооружение и покиньте зону.
wg-ads-zone-warn-3 = ПОСЛЕДНЕЕ УВЕДОМЛЕНИЕ. {$intruder}, вы на {$distance} метров внутри запретной зоны и занесены в реестр угроз. Немедленно покиньте зону.
wg-ads-zone-hail-question = ЗАПРОС ПО ДИРЕКТИВЕ. ЯВЛЯЕТЕСЬ ЛИ ВЫ УГРОЗОЙ ДЛЯ АВТОМАТИЧЕСКОЙ СИСТЕМЫ ОБОРОНЫ?
wg-ads-zone-hail-yes = ДА
wg-ads-zone-hail-no = НЕТ
wg-ads-zone-hail-declared = УГРОЗА ЗАЯВЛЕНА. ВАШЕ СУДНО БУДЕТ ЛИШЕНО БОЕСПОСОБНОСТИ.
wg-ads-zone-hail-cleared = ОТВЕТ ЗАФИКСИРОВАН. ВЫ НЕ ЯВЛЯЕТЕСЬ ЦЕЛЬЮ. НЕ ОТКРЫВАЙТЕ ОГОНЬ ПО ЮНИТАМ ADS.
wg-ads-zone-attack = Окно подчинения закрыто. {$intruder} будет лишён боеспособности.
guide-entry-wg-ads = Автоматическая система обороны
wg-ads-watch = Дозор сектора
wg-ads-anomaly-alert = Сигнал об аномалии
wg-ads-announcement-wrap = [font size=14][bold]Объявление — {$sender}:[/font][font="WGAdsSynth" size=10]
    {$message}[/bold][/font]
wg-ads-place-origin = центр сектора
wg-ads-tier-0 = Спящая
wg-ads-tier-1 = Пробуждается
wg-ads-tier-2 = Активна
wg-ads-tier-3 = Тревога
wg-ads-tier-4 = Укрепилась
wg-ads-tier-5 = Захватила сектор
wg-ads-tier-rising = Угроза Автоматической системы обороны растёт: {$tier}. Узлов: {$nodes}, занятых квадратов: {$cells}. Награда за узел, кредитов: {$bounty}.
wg-ads-tier-falling = Угроза Автоматической системы обороны спадает: {$tier}. Узлов: {$nodes}, занятых квадратов: {$cells}. Награда за узел, кредитов: {$bounty}.
wg-ads-node-founded = Узел Автоматической системы обороны запущен: квадрат {$callsign}, {$range} км, пеленг {$bearing}. Ориентир: {$station}. Награда, кредитов: {$bounty}.
wg-ads-node-regrouped = Автоматическая система обороны снова пробудилась: новый узел в квадрате {$callsign}, {$range} км, пеленг {$bearing}. Ориентир: {$station}. Награда, кредитов: {$bounty}.
wg-ads-node-broken = Узел ADS уничтожен: квадрат {$callsign}, {$range} км, пеленг {$bearing}. Ориентир: {$station}. Освобождено квадратов: {$cells}. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено кредитов: {$bounty}.
    }
wg-ads-dormant = Автоматическая система обороны впала в спячку. Её узлов больше нет, сектор чист.
wg-ads-dreadnought-activated = ОБНОВЛЕНИЕ ДИРЕКТИВЫ. Боевая единица класса «дредноут» активирована в квадрате {$callsign}. Вражеские крепости будут нейтрализованы.
wg-ads-dreadnought-destroyed = Дредноут ADS уничтожен в квадрате {$callsign}. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено кредитов: {$bounty}.
    } Автоматическая система обороны уснула навсегда.
wg-ads-deployment-launched = Развёртывание ADS идёт в квадрат {$callsign}, {$range} км, пеленг {$bearing}. Ориентир: {$station}. Остановите его, пока узел не запущен.
wg-ads-deployment-arrived = Развёртывание ADS прибыло в квадрат {$callsign}, {$range} км, пеленг {$bearing}. Ориентир: {$station}. Узел запущен. Награда, кредитов: {$bounty}.
wg-ads-deployment-stopped = Развёртывание ADS, шедшее в квадрат {$callsign}, остановлено. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено кредитов: {$bounty}.
    }
wg-ads-sentinel-joined = Страж ADS прибыл к узлу в квадрате {$callsign}. Стражей на охране: {$count}.
wg-ads-sentinel-lost = Страж ADS уничтожен в квадрате {$callsign}. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено кредитов: {$bounty}.
    }
wg-ads-sweep-destroyed = Отряд зачистки ADS уничтожен в квадрате {$callsign}. Квадрат чист. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено кредитов: {$bounty}.
    }
wg-ads-sweep-destroyed-held = Отряд зачистки ADS уничтожен в квадрате {$callsign}. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено кредитов: {$bounty}.
    }
wg-ads-interdict-warning = ДИРЕКТИВА РАЗОРУЖЕНИЯ. Перехватчик ADS приближается для опроса. Цель: {$ship}, пеленг {$bearing}, {$range} км.
wg-ads-challenge-launched = Перехватчик ADS идёт в квадрат {$callsign}, чтобы оспорить территорию. Нынешний владелец: {$holder}. {$range} км, пеленг {$bearing}. Ориентир: {$station}.
wg-ads-challenge-won = Квадрат {$callsign} перешёл к Автоматической системе обороны.
wg-ads-challenge-lost = Перехватчик ADS уходит из квадрата {$callsign}.
wg-ads-challenge-withdrawn = Перехватчик ADS, шедший в квадрат {$callsign}, повернул назад.
wg-ads-challenge-destroyed = Перехватчик ADS уничтожен в квадрате {$callsign}. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено кредитов: {$bounty}.
    }
wg-ads-picket-destroyed = Заслон ADS, удерживавший квадрат {$callsign}, уничтожен. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено кредитов: {$bounty}.
    }
wg-ads-clearing = Пространство ADS очищается. Квадраты: {$cells}. Активность дронов возобновится через {$minutes} мин. Покиньте район.
wg-ads-retaken = Квадрат {$callsign} отбит у Автоматической системы обороны. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено кредитов: {$bounty}.
    }
wg-ads-retake-name = возвращение квадрата {$callsign}
wg-ads-legend = {$faction}: {$tier}, узлов: {$nodes}, квадратов: {$cells}, награда {$bounty}
wg-ads-legend-dormant = {$faction}: спит, узлов не осталось
wg-ads-legend-finished = {$faction}: уничтожена, узлов осталось: {$nodes}, квадратов: {$cells}
wg-ads-round-end = Автоматическая система обороны удерживала до {$peak} квадр. Запущено узлов: {$founded}, уничтожено: {$broken}, уничтожено отрядов зачистки и стражей: {$sweeps}, остановлено развёртываний: {$deployments}. Игроки отбили квадратов: {$retaken}.
wg-ads-round-end-challenges = ADS оспорила квадратов: {$challenged}. Выиграно: {$won}, проиграно: {$lost}.
wg-ads-round-end-dormant = ADS впадала в спячку раз: {$count}.
wg-ads-round-end-dreadnought = ADS активировала дредноутов: {$activated}. Уничтожено: {$destroyed}. Крепостей риверов разгромлено с участием дредноута: {$strongholds}.
wg-ads-round-end-finished = ADS уснула навсегда, когда был уничтожен её дредноут.
cmd-wg_ads-desc = Показывает вторжение Автоматической системы обороны и управляет им.
cmd-wg_ads-help = Использование: {$command} status | found [x y] | deploy | sentinel <node uid> | tier <n> | spread | sweep | interdict <grid uid> | challenge [q r] | dreadnought | pause | resume | clear
    found сразу ставит узел (админский обход); deploy отправляет развёртывание из действующего узла, как это делает кампания; sentinel сразу шлёт узлу следующего стража; challenge отправляет перехватчика в квадрат другой фракции; dreadnought активирует дредноут сейчас на любом уровне, по одному за раз.
cmd-wg_ads-hint-sub = Подкоманда
cmd-wg_ads-hint-x = Координата x в метрах
cmd-wg_ads-hint-y = Координата y в метрах
cmd-wg_ads-hint-q = Столбец квадрата (q)
cmd-wg_ads-hint-r = Строка квадрата (r)
cmd-wg_ads-hint-tier = Уровень угрозы
cmd-wg_ads-hint-grid = Uid грида перехватываемого корабля
cmd-wg_ads-hint-node = Uid узла
cmd-wg_ads-no-campaign = При текущем пресете кампания ADS не идёт.
cmd-wg_ads-no-node = Узлов нет. Выполните wg_ads found, чтобы поставить один.
cmd-wg_ads-status-header = Кампания {$campaign}: идёт {$running}, пауза {$paused}, уровень {$tier}, счёт {$score}.
cmd-wg_ads-status-counts = Узлов: {$nodes}, квадратов: {$cells}, отрядов зачистки: {$sweeps}, оспариваний: {$challenges}, заслонов: {$pickets}.
cmd-wg_ads-status-clocks = Секунд до расширения: {$spread}. Секунд до оспаривания: {$challenge}.
cmd-wg_ads-status-node = Узел {$uid} в квадрате {$callsign}: попаданий: {$hits}, отрядов: {$sweeps}, стражей: {$sentinels}{$inbound}.
cmd-wg_ads-status-node-inbound = , один в пути
cmd-wg_ads-status-deployment = Развёртывание {$uid} идёт в квадрат {$callsign}: осталось {$range} км, в пути {$seconds} с.
cmd-wg_ads-status-challenge = Перехватчик {$uid} оспаривает квадрат {$callsign}: прибыл: {$arrived}, решение через {$seconds} с.
cmd-wg_ads-status-interdict = Отряд {$sweep} перехватывает {$ship} ({$uid}) уже {$seconds} с.
cmd-wg_ads-status-switch-off = Узлов нет и не будет: {$cvar} выключен. Выполните wg_ads found, чтобы всё же поставить.
cmd-wg_ads-status-mode-off = Узлов нет и не будет: правило ADS не запущено. Администратор может включить его через {$cvar} или добавив правило (addgamerule WGAdsCampaignRule).
cmd-wg_ads-status-not-in-round = Узлов нет и не будет: раунд не идёт.
cmd-wg_ads-status-paused = Узлов нет и не будет: кампания на паузе. Выполните wg_ads resume.
cmd-wg_ads-status-runner-paused = Узлов нет и не будет: планировщик событий на паузе, а с ним и кампания. Снимите паузу в окне «События».
cmd-wg_ads-status-first-due = Узлов нет. Первый появится через {$minutes} мин. Выполните wg_ads found, чтобы поставить сейчас.
cmd-wg_ads-status-regroup-due = Узлов нет. ADS проснётся через {$minutes} мин. Выполните wg_ads found, чтобы поставить сейчас.
cmd-wg_ads-status-founding-overdue = Узлов нет. Основание уже должно произойти и повторяется каждую минуту, пока не найдётся квадрат. Выполните wg_ads found, чтобы поставить сейчас.
cmd-wg_ads-status-founding-untimed = Узлов нет, отсчёт до основания не начат. Выполните wg_ads found, чтобы поставить сейчас.
cmd-wg_ads-status-finished = С ADS покончено: дредноут уничтожен. В этом раунде ничего нового не появится; уцелевшие сражаются до конца. Выполните wg_ads clear, чтобы снять это.
cmd-wg_ads-status-dreadnought-due = Уровень 5: дредноут активируется через {$seconds} с, когда у узла найдётся свободное место.
cmd-wg_ads-status-dreadnought-hunting = Дредноут {$uid} охотится. Цель: {$target}, до неё {$range} км, в пути {$seconds} с.
cmd-wg_ads-status-dreadnought-holding = Дредноут {$uid} стоит у цели ({$target}), крепостей риверов не осталось, {$range} км, в пути {$seconds} с.
cmd-wg_ads-status-deployment-out = Развёртывание в пути; следующее основание ждёт его прибытия или уничтожения.
cmd-wg_ads-founded = Узел {$uid} основан в квадрате {$callsign}.
cmd-wg_ads-found-failed = Там нельзя основать узел.
cmd-wg_ads-deploy = Развёртывание {$uid} отправлено в квадрат {$callsign}.
cmd-wg_ads-deploy-failed = Развёртывание отправить не удалось: одно уже в пути, нет подходящего квадрата или свободного места у узла.
cmd-wg_ads-bad-node = Это не действующий узел: {$arg}
cmd-wg_ads-sentinel = Страж {$uid} отправлен к узлу в квадрате {$callsign}.
cmd-wg_ads-sentinel-failed = Стража отправить не удалось: один уже в пути или нет свободного места.
cmd-wg_ads-bad-position = Это не координаты: {$x} {$y}
cmd-wg_ads-bad-cell = Это не квадрат: {$q} {$r}
cmd-wg_ads-bad-tier = Уровень должен быть от 0 до {$max}: {$arg}
cmd-wg_ads-tier-set = Установлен уровень {$tier}.
cmd-wg_ads-spread = Занят один квадрат.
cmd-wg_ads-spread-failed = Не удалось занять квадрат.
cmd-wg_ads-sweep = Отряд зачистки отправлен из узла в квадрате {$callsign}.
cmd-wg_ads-sweep-failed = Не удалось отправить отряд зачистки.
cmd-wg_ads-bad-grid = Это не грид: {$arg}
cmd-wg_ads-interdict = Отряд разворачивается на перехват {$ship}.
cmd-wg_ads-interdict-failed = Не удалось отправить отряд на перехват {$ship}.
cmd-wg_ads-challenge = Перехватчик {$uid} отправлен оспорить квадрат {$callsign}.
cmd-wg_ads-challenge-failed = Оспорить не удалось: нет подходящего квадрата другой фракции или свободного места у узла.
cmd-wg_ads-dreadnought = Дредноут {$uid} активирован, цель: {$target}.
cmd-wg_ads-dreadnought-failed = Дредноут активировать не удалось: в кампании его нет, он уже вышел, с ADS покончено или у узла нет свободного места.
cmd-wg_ads-paused = Кампания на паузе.
cmd-wg_ads-resumed = Кампания возобновлена.
cmd-wg_ads-cleared = Кампания очищена: завершено событий: {$count}.
wg-ads-speech-verb-name = Синтетический
