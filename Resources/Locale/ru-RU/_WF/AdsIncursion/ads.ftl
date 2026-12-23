# Forge-Change: Russian translation of the Wolfgate story and campaign strings.
wf-sector-faction-ads = Автоматическая система обороны
wf-company-ads-description = Автоматическая система обороны — это кремниевый флот времён до Раскола, вновь пробудившийся и исполняющий свои директивы до буквы. Он разоружает флоты и риверов, удерживает территорию, не касаясь станций, и выводит из строя всё, что её пересекает. Он не охотится и не останавливается.
wf-ads-notice-entered = ДИРЕКТИВА: вы входите в запретную зону Автоматической системы обороны ({$callsign}). Ваше судно будет опрошено. Боеспособности лишаются только заявленные угрозы и нападающие.
wf-ads-notice-left = ДИРЕКТИВА: вы покидаете запретную зону Автоматической системы обороны ({$callsign}). Опрос закрыт. Подчинение зафиксировано.
wf-ads-title-captain = Командное ядро
wf-ads-title-pilot = Юнит управления
wf-ads-title-radio-operator = Юнит связи
wf-ads-title-gunner = Юнит управления огнём
wf-ads-title-engineer = Реакторный юнит
wf-ads-title-deckhand = Ремонтный юнит
wf-ads-title-marine = Караульный юнит
wf-ads-name-node = Узел ADS
wf-ads-name-sentinel = Страж ADS
wf-ads-name-sweep = Зачистка ADS
wf-ads-name-interdictor = Перехватчик ADS
wf-ads-name-deployment = Развёртывание ADS
wf-ads-name-dreadnought = Дредноут ADS
wf-ads-cargo-tech = технологии ADS времён до Раскола
wf-ads-zone-warn-1 = ДИРЕКТИВА РАЗОРУЖЕНИЯ. {$intruder}, вы на {$distance} метров внутри запретной зоны. Суда подлежат опросу; огонь ведётся только по заявленным угрозам и нападающим. Вы — одна из них. Покиньте зону.
wf-ads-zone-warn-2 = ДИРЕКТИВА РАЗОРУЖЕНИЯ. {$intruder}, вы занесены в реестр угроз. Огонь ведётся только по заявленным угрозам и нападающим. Отключите вооружение и покиньте зону.
wf-ads-zone-warn-3 = ПОСЛЕДНЕЕ УВЕДОМЛЕНИЕ. {$intruder}, вы на {$distance} метров внутри запретной зоны и занесены в реестр угроз. Немедленно покиньте зону.
wf-ads-zone-hail-question = ЗАПРОС ПО ДИРЕКТИВЕ. ЯВЛЯЕТЕСЬ ЛИ ВЫ УГРОЗОЙ ДЛЯ АВТОМАТИЧЕСКОЙ СИСТЕМЫ ОБОРОНЫ?
wf-ads-zone-hail-yes = ДА
wf-ads-zone-hail-no = НЕТ
wf-ads-zone-hail-declared = УГРОЗА ЗАЯВЛЕНА. ВАШЕ СУДНО БУДЕТ ЛИШЕНО БОЕСПОСОБНОСТИ.
wf-ads-zone-hail-cleared = ОТВЕТ ЗАФИКСИРОВАН. ВЫ НЕ ЯВЛЯЕТЕСЬ ЦЕЛЬЮ. НЕ ОТКРЫВАЙТЕ ОГОНЬ ПО ЮНИТАМ ADS.
wf-ads-zone-attack = Окно подчинения закрыто. {$intruder} будет лишён боеспособности.
guide-entry-wf-ads = Автоматическая система обороны
wf-ads-watch = Дозор сектора
wf-ads-anomaly-alert = Сигнал об аномалии
wf-ads-announcement-wrap = [font size=14][bold]Объявление — {$sender}:[/font][font="WFAdsSynth" size=10]
    {$message}[/bold][/font]
wf-ads-place-origin = центр сектора
wf-ads-tier-0 = Спящая
wf-ads-tier-1 = Пробуждается
wf-ads-tier-2 = Активна
wf-ads-tier-3 = Тревога
wf-ads-tier-4 = Укрепилась
wf-ads-tier-5 = Захватила сектор
wf-ads-tier-rising = Угроза Автоматической системы обороны растёт: {$tier}. Узлов: {$nodes}, занятых квадратов: {$cells}. Награда за узел, кредитов: {$bounty}.
wf-ads-tier-falling = Угроза Автоматической системы обороны спадает: {$tier}. Узлов: {$nodes}, занятых квадратов: {$cells}. Награда за узел, кредитов: {$bounty}.
wf-ads-node-founded = Узел Автоматической системы обороны запущен: квадрат {$callsign}, {$range} км, пеленг {$bearing}. Ориентир: {$station}. Награда, кредитов: {$bounty}.
wf-ads-node-regrouped = Автоматическая система обороны снова пробудилась: новый узел в квадрате {$callsign}, {$range} км, пеленг {$bearing}. Ориентир: {$station}. Награда, кредитов: {$bounty}.
wf-ads-node-broken = Узел ADS уничтожен: квадрат {$callsign}, {$range} км, пеленг {$bearing}. Ориентир: {$station}. Освобождено квадратов: {$cells}. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено кредитов: {$bounty}.
    }
wf-ads-dormant = Автоматическая система обороны впала в спячку. Её узлов больше нет, сектор чист.
wf-ads-dreadnought-activated = ОБНОВЛЕНИЕ ДИРЕКТИВЫ. Боевая единица класса «дредноут» активирована в квадрате {$callsign}. Вражеские крепости будут нейтрализованы.
wf-ads-dreadnought-destroyed = Дредноут ADS уничтожен в квадрате {$callsign}. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено кредитов: {$bounty}.
    } Автоматическая система обороны уснула навсегда.
wf-ads-deployment-launched = Развёртывание ADS идёт в квадрат {$callsign}, {$range} км, пеленг {$bearing}. Ориентир: {$station}. Остановите его, пока узел не запущен.
wf-ads-deployment-arrived = Развёртывание ADS прибыло в квадрат {$callsign}, {$range} км, пеленг {$bearing}. Ориентир: {$station}. Узел запущен. Награда, кредитов: {$bounty}.
wf-ads-deployment-stopped = Развёртывание ADS, шедшее в квадрат {$callsign}, остановлено. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено кредитов: {$bounty}.
    }
wf-ads-sentinel-joined = Страж ADS прибыл к узлу в квадрате {$callsign}. Стражей на охране: {$count}.
wf-ads-sentinel-lost = Страж ADS уничтожен в квадрате {$callsign}. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено кредитов: {$bounty}.
    }
wf-ads-sweep-destroyed = Отряд зачистки ADS уничтожен в квадрате {$callsign}. Квадрат чист. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено кредитов: {$bounty}.
    }
wf-ads-sweep-destroyed-held = Отряд зачистки ADS уничтожен в квадрате {$callsign}. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено кредитов: {$bounty}.
    }
wf-ads-interdict-warning = ДИРЕКТИВА РАЗОРУЖЕНИЯ. Перехватчик ADS приближается для опроса. Цель: {$ship}, пеленг {$bearing}, {$range} км.
wf-ads-challenge-launched = Перехватчик ADS идёт в квадрат {$callsign}, чтобы оспорить территорию. Нынешний владелец: {$holder}. {$range} км, пеленг {$bearing}. Ориентир: {$station}.
wf-ads-challenge-won = Квадрат {$callsign} перешёл к Автоматической системе обороны.
wf-ads-challenge-lost = Перехватчик ADS уходит из квадрата {$callsign}.
wf-ads-challenge-withdrawn = Перехватчик ADS, шедший в квадрат {$callsign}, повернул назад.
wf-ads-challenge-destroyed = Перехватчик ADS уничтожен в квадрате {$callsign}. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено кредитов: {$bounty}.
    }
wf-ads-picket-destroyed = Заслон ADS, удерживавший квадрат {$callsign}, уничтожен. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено кредитов: {$bounty}.
    }
wf-ads-clearing = Пространство ADS очищается. Квадраты: {$cells}. Активность дронов возобновится через {$minutes} мин. Покиньте район.
wf-ads-retaken = Квадрат {$callsign} отбит у Автоматической системы обороны. { $paid ->
        [0] Награду никто не забрал.
       *[other] Выплачено кредитов: {$bounty}.
    }
wf-ads-retake-name = возвращение квадрата {$callsign}
wf-ads-legend = {$faction}: {$tier}, узлов: {$nodes}, квадратов: {$cells}, награда {$bounty}
wf-ads-legend-dormant = {$faction}: спит, узлов не осталось
wf-ads-legend-finished = {$faction}: уничтожена, узлов осталось: {$nodes}, квадратов: {$cells}
wf-ads-round-end = Автоматическая система обороны удерживала до {$peak} квадр. Запущено узлов: {$founded}, уничтожено: {$broken}, уничтожено отрядов зачистки и стражей: {$sweeps}, остановлено развёртываний: {$deployments}. Игроки отбили квадратов: {$retaken}.
wf-ads-round-end-challenges = ADS оспорила квадратов: {$challenged}. Выиграно: {$won}, проиграно: {$lost}.
wf-ads-round-end-dormant = ADS впадала в спячку раз: {$count}.
wf-ads-round-end-dreadnought = ADS активировала дредноутов: {$activated}. Уничтожено: {$destroyed}. Крепостей риверов разгромлено с участием дредноута: {$strongholds}.
wf-ads-round-end-finished = ADS уснула навсегда, когда был уничтожен её дредноут.
cmd-wf_ads-desc = Показывает вторжение Автоматической системы обороны и управляет им.
cmd-wf_ads-help = Использование: {$command} status | found [x y] | deploy | sentinel <node uid> | tier <n> | spread | sweep | interdict <grid uid> | challenge [q r] | dreadnought | pause | resume | clear
    found сразу ставит узел (админский обход); deploy отправляет развёртывание из действующего узла, как это делает кампания; sentinel сразу шлёт узлу следующего стража; challenge отправляет перехватчика в квадрат другой фракции; dreadnought активирует дредноут сейчас на любом уровне, по одному за раз.
cmd-wf_ads-hint-sub = Подкоманда
cmd-wf_ads-hint-x = Координата x в метрах
cmd-wf_ads-hint-y = Координата y в метрах
cmd-wf_ads-hint-q = Столбец квадрата (q)
cmd-wf_ads-hint-r = Строка квадрата (r)
cmd-wf_ads-hint-tier = Уровень угрозы
cmd-wf_ads-hint-grid = Uid грида перехватываемого корабля
cmd-wf_ads-hint-node = Uid узла
cmd-wf_ads-no-campaign = При текущем пресете кампания ADS не идёт.
cmd-wf_ads-no-node = Узлов нет. Выполните wf_ads found, чтобы поставить один.
cmd-wf_ads-status-header = Кампания {$campaign}: идёт {$running}, пауза {$paused}, уровень {$tier}, счёт {$score}.
cmd-wf_ads-status-counts = Узлов: {$nodes}, квадратов: {$cells}, отрядов зачистки: {$sweeps}, оспариваний: {$challenges}, заслонов: {$pickets}.
cmd-wf_ads-status-clocks = Секунд до расширения: {$spread}. Секунд до оспаривания: {$challenge}.
cmd-wf_ads-status-node = Узел {$uid} в квадрате {$callsign}: попаданий: {$hits}, отрядов: {$sweeps}, стражей: {$sentinels}{$inbound}.
cmd-wf_ads-status-node-inbound = , один в пути
cmd-wf_ads-status-deployment = Развёртывание {$uid} идёт в квадрат {$callsign}: осталось {$range} км, в пути {$seconds} с.
cmd-wf_ads-status-challenge = Перехватчик {$uid} оспаривает квадрат {$callsign}: прибыл: {$arrived}, решение через {$seconds} с.
cmd-wf_ads-status-interdict = Отряд {$sweep} перехватывает {$ship} ({$uid}) уже {$seconds} с.
cmd-wf_ads-status-switch-off = Узлов нет и не будет: {$cvar} выключен. Выполните wf_ads found, чтобы всё же поставить.
cmd-wf_ads-status-mode-off = Узлов нет и не будет: правило ADS не запущено. Администратор может включить его через {$cvar} или добавив правило (addgamerule WFAdsCampaignRule).
cmd-wf_ads-status-not-in-round = Узлов нет и не будет: раунд не идёт.
cmd-wf_ads-status-paused = Узлов нет и не будет: кампания на паузе. Выполните wf_ads resume.
cmd-wf_ads-status-runner-paused = Узлов нет и не будет: планировщик событий на паузе, а с ним и кампания. Снимите паузу в окне «События».
cmd-wf_ads-status-first-due = Узлов нет. Первый появится через {$minutes} мин. Выполните wf_ads found, чтобы поставить сейчас.
cmd-wf_ads-status-regroup-due = Узлов нет. ADS проснётся через {$minutes} мин. Выполните wf_ads found, чтобы поставить сейчас.
cmd-wf_ads-status-founding-overdue = Узлов нет. Основание уже должно произойти и повторяется каждую минуту, пока не найдётся квадрат. Выполните wf_ads found, чтобы поставить сейчас.
cmd-wf_ads-status-founding-untimed = Узлов нет, отсчёт до основания не начат. Выполните wf_ads found, чтобы поставить сейчас.
cmd-wf_ads-status-finished = С ADS покончено: дредноут уничтожен. В этом раунде ничего нового не появится; уцелевшие сражаются до конца. Выполните wf_ads clear, чтобы снять это.
cmd-wf_ads-status-dreadnought-due = Уровень 5: дредноут активируется через {$seconds} с, когда у узла найдётся свободное место.
cmd-wf_ads-status-dreadnought-hunting = Дредноут {$uid} охотится. Цель: {$target}, до неё {$range} км, в пути {$seconds} с.
cmd-wf_ads-status-dreadnought-holding = Дредноут {$uid} стоит у цели ({$target}), крепостей риверов не осталось, {$range} км, в пути {$seconds} с.
cmd-wf_ads-status-deployment-out = Развёртывание в пути; следующее основание ждёт его прибытия или уничтожения.
cmd-wf_ads-founded = Узел {$uid} основан в квадрате {$callsign}.
cmd-wf_ads-found-failed = Там нельзя основать узел.
cmd-wf_ads-deploy = Развёртывание {$uid} отправлено в квадрат {$callsign}.
cmd-wf_ads-deploy-failed = Развёртывание отправить не удалось: одно уже в пути, нет подходящего квадрата или свободного места у узла.
cmd-wf_ads-bad-node = Это не действующий узел: {$arg}
cmd-wf_ads-sentinel = Страж {$uid} отправлен к узлу в квадрате {$callsign}.
cmd-wf_ads-sentinel-failed = Стража отправить не удалось: один уже в пути или нет свободного места.
cmd-wf_ads-bad-position = Это не координаты: {$x} {$y}
cmd-wf_ads-bad-cell = Это не квадрат: {$q} {$r}
cmd-wf_ads-bad-tier = Уровень должен быть от 0 до {$max}: {$arg}
cmd-wf_ads-tier-set = Установлен уровень {$tier}.
cmd-wf_ads-spread = Занят один квадрат.
cmd-wf_ads-spread-failed = Не удалось занять квадрат.
cmd-wf_ads-sweep = Отряд зачистки отправлен из узла в квадрате {$callsign}.
cmd-wf_ads-sweep-failed = Не удалось отправить отряд зачистки.
cmd-wf_ads-bad-grid = Это не грид: {$arg}
cmd-wf_ads-interdict = Отряд разворачивается на перехват {$ship}.
cmd-wf_ads-interdict-failed = Не удалось отправить отряд на перехват {$ship}.
cmd-wf_ads-challenge = Перехватчик {$uid} отправлен оспорить квадрат {$callsign}.
cmd-wf_ads-challenge-failed = Оспорить не удалось: нет подходящего квадрата другой фракции или свободного места у узла.
cmd-wf_ads-dreadnought = Дредноут {$uid} активирован, цель: {$target}.
cmd-wf_ads-dreadnought-failed = Дредноут активировать не удалось: в кампании его нет, он уже вышел, с ADS покончено или у узла нет свободного места.
cmd-wf_ads-paused = Кампания на паузе.
cmd-wf_ads-resumed = Кампания возобновлена.
cmd-wf_ads-cleared = Кампания очищена: завершено событий: {$count}.
wf-ads-speech-verb-name = Синтетический
