# Forge-Change: Russian translation of the Wolfgate NPC dialogue and encounter strings.
wf-encounter-ship-name = {$vessel} {$designation}
wf-encounter-name-convoy = Конвой {$designation}
wf-encounter-open-space = открытый космос

wf-encounter-name-patrol = Патруль TSF {$designation}
wf-encounter-name-freighter = Независимый грузовоз {$designation}
wf-encounter-name-tsf-transport = Транспорт TSF {$designation}
wf-encounter-cargo-none = без груза
wf-encounter-cargo-general = генеральный груз
wf-encounter-cargo-food = продовольствие
wf-encounter-cargo-medical = медикаменты
wf-encounter-cargo-industrial = промышленные материалы
wf-encounter-cargo-parts = корабельные детали
wf-encounter-cargo-munitions = боеприпасы
wf-encounter-cargo-arms = оружие и снаряжение
wf-encounter-cargo-luxury = предметы роскоши
wf-encounter-cargo-salvage = утиль и металлолом
wf-encounter-announce-freight-run = Говорит {$name}, входим в сектор. Груз: {$cargo}. Остановок: {$stops}, первая — {$destination}. Всему трафику: освободите нашу трассу.
wf-encounter-announce-tsf-transport = Всем судам, говорит {$name}, транспорт Транс-Солнечной Федерации под эскортом. Пункт назначения: {$destination}. Держитесь дальше одного километра. Дважды предупреждать не будем.
# $need is fuel, thrusters or none. A real call gives the ship's registered name as scanners show it, its position and what it lacks.
wf-encounter-distress-adrift = Мэйдэй, мэйдэй. Говорит {$name}, дрейфуем в точке {$x}, {$y}. { $need ->
    [fuel] Генераторы пусты, аккумуляторы сели. Нужно, чтобы нам привезли топливо на борт и запустили их.
    [thrusters] Наши двигатели разбиты. Нужен кто-то с ремонтным устройством или запасными двигателями.
   *[none] Мы потеряли ход. Просим помощи у любого судна.
}
wf-encounter-zone-warn-label = ЗОНА ПРЕДУПРЕЖДЕНИЯ
wf-encounter-zone-attack-label = ЗОНА ПОРАЖЕНИЯ
wf-encounter-zone-warn-1 = {$intruder}, вы в {$distance} метрах от судна с ограниченным доступом. Измените курс и увеличьте дистанцию немедленно.
wf-encounter-zone-warn-2 = {$intruder}, вы внутри нашей зоны предупреждения. Немедленно отворачивайте, иначе откроем огонь.
wf-encounter-zone-warn-3 = Судно {$intruder}, это предупреждение. Уходите от нас. Не приближайтесь.
wf-encounter-zone-attack = {$intruder}, вас предупреждали. Огонь по готовности.
wf-encounter-zone-unknown = Неопознанное судно
wf-encounter-zone-identify = Неопознанное судно на дистанции {$distance} метров, вы в запретной зоне без опознавательного сигнала. Включите IFF или немедленно отворачивайте. Это были предупредительные выстрелы, следующие ими не будут.
wf-encounter-pirate-zone-warn-1 = {$intruder}, глуши двигатели и стой где стоишь. Мы подходим к борту.
wf-encounter-pirate-zone-warn-2 = Эй, там, {$intruder}! Ложись в дрейф, открывай трюм — и никто не пострадает.
wf-encounter-pirate-zone-warn-3 = {$intruder}, ты залез в наши охотничьи угодья на {$distance} метров. Глуши движок.
wf-encounter-pirate-zone-attack = Медленно соображаешь, {$intruder}. Поджарить их.
wf-encounter-name-pirates = Неопознанные налётчики {$designation}
wf-encounter-name-boarders = Пиратская абордажная команда {$designation}
wf-encounter-name-trader = Странствующий торговец {$designation}
wf-encounter-name-backup = Атакованный патруль TSF {$designation}
wf-encounter-announce-backup = Всем, кто слышит, говорит {$name}. Ведём бой с пиратами, они превосходят нас в огневой мощи. Требуется немедленная поддержка. Федерация платит по долгам.
wf-encounter-reward-paid = За помощь ({$name}) на ваш счёт зачислено: {$amount} { $amount ->
        [one] кредит
        [few] кредита
       *[other] кредитов
    }.
wf-encounter-reward-paid-credits = За помощь ({$name}) на ваш счёт зачислено: {$amount} { $amount ->
        [one] кредит
        [few] кредита
       *[other] кредитов
    }. Выдано военных кредитов: {$credits}.
wf-encounter-reward-thanks-tsf = Всем судам, откликнувшимся на наш вызов: Федерация благодарит вас. Оплата произведена.
wf-encounter-reward-thanks-hauler = Кто бы вы ни были — спасибо. Отправили всё, чем смогли поделиться.
wf-encounter-announce-trader = {$name}: идём через сектор и торгуем со всеми, кто подойдёт к борту. Товара немного, цены низкие, возврата нет.
wf-encounter-name-ambush = Атакованный грузовоз {$designation}
wf-encounter-name-station-blockade = Пиратская блокада {$designation}
wf-encounter-announce-station-blockade = Всему трафику: налётчики перекрыли подходы к станции ({$origin}). Снабжение прервано, грузовозы поворачивают назад. Любому вооружённому судну, способному их отогнать, заплатят.
wf-encounter-blockade-zone-warn-1 = {$intruder}, ты в {$distance} метрах от нашей линии. На эту станцию никто не входит и никто не выходит. Поворачивай.
wf-encounter-blockade-zone-warn-2 = {$intruder}, этот коридор закрыт. Разворачивайся, живо.
wf-encounter-blockade-zone-warn-3 = Последнее предупреждение, {$intruder}. Блокаду никто не прорывает.
wf-encounter-blockade-zone-attack = {$intruder}, хотел прорваться? Открыть огонь.
wf-encounter-sender-traffic = Диспетчерская служба сектора
wf-encounter-announce-freighter = {$name} входит в сектор. Отправление: {$origin}, назначение: {$destination}, груз генеральный.
wf-encounter-announce-ambush = Мэйдэй, мэйдэй, мэйдэй. {$name}. На нас напали налётчики, уйти не можем. Всем судам поблизости: нам нужна огневая поддержка. Пожалуйста, скорее.

wf-encounter-preset-quiet = Спокойный сектор
wf-encounter-preset-standard = Обычный сектор
wf-encounter-preset-dangerous = Опасный сектор
wf-encounter-vote-title = Насколько опасным будет сектор в этом раунде?
wf-encounter-vote-initiator = Диспетчерская служба сектора
wf-encounter-vote-result = В этом раунде: {$preset}.

wf-encounter-resolution-expired = Истекло
wf-encounter-resolution-completed = Выполнено
wf-encounter-resolution-decided = Решено
wf-encounter-resolution-destroyed = Уничтожено
wf-encounter-resolution-ended = Завершено

# Admin encounter window
wf-encounter-admin-title = События
wf-encounter-admin-scheduler = Планировщик
wf-encounter-admin-enabled = Запускать события автоматически
wf-encounter-admin-paused = Пауза
wf-encounter-admin-next = Следующая попытка через {$time}
wf-encounter-admin-next-none = Не работает
wf-encounter-admin-interval = Каждые (секунд)
wf-encounter-admin-to = до
wf-encounter-admin-cap = Максимум одновременно
wf-encounter-admin-apply = Применить
wf-encounter-admin-schedule-now = Выбрать сейчас
wf-encounter-admin-start = Запустить событие
wf-encounter-admin-distance = Метров к северу от вас
wf-encounter-admin-spawn = Запустить
wf-encounter-admin-prototype-manual = {$id} (только вручную)
wf-encounter-admin-search = Поиск
wf-encounter-admin-keep = Держать до завершения вручную
wf-encounter-admin-tier-sector = Уровень угрозы сектора
wf-encounter-admin-tier = Уровень {$tier}
wf-encounter-admin-search-hint = название, прототип, корабль или состояние
wf-encounter-admin-none = Событий нет.
wf-encounter-admin-none-match = Ничего не найдено.
wf-encounter-admin-bad-input = Введите секунды, лимит и дистанцию целыми числами.
wf-encounter-admin-bad-settings = Интервалы должны быть от 30 до 86400 секунд, наибольший не меньше наименьшего, а лимит — от 0 до 10.
wf-encounter-admin-gone = Этого события или корабля больше нет.
wf-encounter-admin-expires = Истекает через {$time}
wf-encounter-admin-ship-gone = {$key}: исчез, сторона {$side}
wf-encounter-admin-teleport = Перейти
wf-encounter-admin-resolve = Разрешить
wf-encounter-admin-end = Завершить и удалить
wf-encounter-admin-crew = Экипаж
wf-encounter-admin-preset = Пресет
wf-encounter-admin-budget = Использовано бюджета: {$cost} из {$budget}
wf-encounter-admin-start-round = Разместить стартовые события
wf-encounter-admin-reveal = Раскрыть
wf-encounter-admin-tab-encounters = Идущие
wf-encounter-admin-tab-start = Запуск
wf-encounter-admin-tab-scheduler = Планировщик
wf-encounter-admin-show-resolved = Показывать завершённые
wf-encounter-admin-pick = Выберите событие слева.
wf-encounter-admin-start-search-hint = id прототипа
wf-encounter-admin-prototype = Событие
wf-encounter-admin-tier-label = Угроза
wf-encounter-admin-prototype-running = {$label} (идёт)
wf-encounter-admin-list-entry = {$rank}{$name} · {$ships} {$ships ->
    [one] корабль
    [few] корабля
   *[other] кораблей
}{$simulated ->
    [0] {""}
   *[other] , симулируется: {$simulated}
}{$resolved ->
    [1] {" "}(завершено)
   *[other] {""}
}
wf-encounter-admin-detail-prototype = Прототип: {$prototype}
wf-encounter-admin-detail-state = Состояние: {$state}
wf-encounter-admin-detail-age = Идёт {$age}
wf-encounter-admin-detail-pinned = Держится до завершения вручную
wf-encounter-admin-detail-threat = Угроза {$threat}
wf-encounter-admin-ships = Корабли
wf-encounter-admin-ship-line = {$key}: {$name} · {$side} · {$status} · экипаж: {$crew}
wf-encounter-admin-ship-status-gone = исчез
wf-encounter-admin-ship-status-building = появляется
wf-encounter-admin-ship-status-simulated = симулируется
wf-encounter-admin-ship-status-disabled = выбыл из боя
wf-encounter-admin-ship-status-real = создан
wf-encounter-admin-order = Отдать приказ
wf-encounter-admin-order-ship = Корабль
wf-encounter-admin-order-do = Приказ
wf-encounter-admin-order-target = Цель
wf-encounter-admin-order-go = Выполнить
wf-encounter-admin-target = {$name} ({$players}), {$distance}
wf-encounter-admin-target-distance = {$km} км
wf-encounter-admin-target-elsewhere = другая карта
wf-encounter-admin-target-none = Нет кораблей игроков
wf-encounter-admin-order-extort = Вымогать
wf-encounter-admin-order-board = Взять на абордаж
wf-encounter-admin-order-attack = Атаковать
wf-encounter-admin-order-follow = Следовать
wf-encounter-admin-order-cometome = Лететь ко мне
wf-encounter-admin-order-hold = Держать позицию
wf-encounter-admin-order-resume = Вернуться к своим приказам
wf-encounter-admin-order-spawnnow = Создать сейчас
wf-encounter-admin-order-sendaway = Отослать
wf-encounter-admin-order-extort-hint = Идёт за целью ради дани: сближается, вызывает на связь и берёт на абордаж тех, кто не платит.
wf-encounter-admin-order-board-hint = Настигает цель, стыкуется и совершает налёт.
wf-encounter-admin-order-attack-hint = Вступает в бой с целью, затем остаётся там, где окажется.
wf-encounter-admin-order-follow-hint = Держится рядом с целью, затем удерживает позицию.
wf-encounter-admin-order-cometome-hint = Летит туда, где вы находитесь, и остаётся там.
wf-encounter-admin-order-hold-hint = Останавливается на месте.
wf-encounter-admin-order-resume-hint = Возвращается к приказам, с которыми был создан.
wf-encounter-admin-order-spawnnow-hint = Сразу строит корпус и экипаж симулируемого корабля, где бы он ни был.
wf-encounter-admin-order-sendaway-hint = Сворачивает событие: корабли уходят в прыжок, как только на борту никого не останется.
wf-encounter-admin-order-no-target = Выберите корабль игрока, на который направить приказ.
wf-encounter-admin-order-done = {$key}: {$order}.
wf-encounter-admin-order-resolved = Это событие уже закончилось.
wf-encounter-admin-order-building = Корабль ещё появляется, попробуйте чуть позже.
wf-encounter-admin-order-failed = Корабль не смог принять этот приказ.
wf-encounter-admin-order-not-extorter = Вымогать может только вымогатель.
wf-encounter-admin-order-boarding = Он уже берёт корабль на абордаж.
wf-encounter-admin-order-not-hunter = Брать на абордаж может только абордажный корабль.
wf-encounter-admin-order-not-here = Вы должны быть на карте этого корабля.
wf-encounter-admin-order-not-simulated = Этот корабль уже создан.

# wf_encounter command
cmd-wf_encounter-desc = Показывает, создаёт и завершает события, а также управляет планировщиком событий.
cmd-wf_encounter-help = Использование: {$command} list | spawn <prototype> [distance] [keep|jump] [tier=N] | end <encounter> | schedule | pause | resume
cmd-wf_encounter-hint-sub = <подкоманда>
cmd-wf_encounter-hint-prototype = <прототип события>
cmd-wf_encounter-hint-distance = [метров к северу от вас] [keep|jump]
cmd-wf_encounter-hint-keep = [держать до завершения | уйти в прыжок как обычно]
cmd-wf_encounter-hint-tier = [tier=0..5, если не указан — уровень угрозы сектора]
cmd-wf_encounter-hint-uid = <сущность события>
cmd-wf_encounter-list-line = {$uid} {$prototype} "{$name}" {$state}, кораблей: {$ships}, начало {$x}, {$y}
cmd-wf_encounter-list-footer = Событий: {$count}.
cmd-wf_encounter-state-active = Активно
cmd-wf_encounter-no-player = Чтобы создать событие, нужно тело или призрак на карте.
cmd-wf_encounter-unknown = {$prototype} не является событием.
cmd-wf_encounter-bad-distance = {$arg} — не дистанция от 0 до 20000.
cmd-wf_encounter-bad-tier = {$arg} — не уровень угрозы от tier=0 до tier={$max}.
cmd-wf_encounter-spawned = Запущено «{$name}», {$uid}.
cmd-wf_encounter-spawn-failed = Не удалось запустить {$prototype}. Станционным событиям нужна станция на этой карте (маршрутам — две); иначе в логе сервера указано, какой корабль не создался.
cmd-wf_encounter-not-found = {$arg} не является событием.
cmd-wf_encounter-ended = Событие {$uid} завершено, его корабли удалены.
cmd-wf_encounter-scheduled = Планировщик запустил {$uid}.
cmd-wf_encounter-not-scheduled = Планировщик ничего не запустил, причина в логе сервера.
cmd-wf_encounter-paused = Планировщик событий приостановлен.
cmd-wf_encounter-resumed = Планировщик событий возобновлён.
wf-encounter-distress-attacked = Мэйдэй, мэйдэй! Говорит {$name}. Нас атакуют в точке {$x}, {$y}. Кто-нибудь, пожалуйста, нам нужна помощь!
wf-encounter-map-object = Контакт: {$name}
wf-encounter-map-object-ranked = Контакт: {$name} · Угроза: {$threat}
wf-encounter-threat-rank = Угроза: {$threat ->
    [0] нет
    [1] один шеврон
    [2] два шеврона
    [3] три шеврона
    [4] одна звезда
    [5] две звезды
   *[other] три звезды
}
wf-encounter-threat-retrofit = Переоборудованные гражданские суда
wf-encounter-threat-gunship = Пиратские канонерки
wf-encounter-name-trader-surplus = Торговец армейскими излишками {$designation}
wf-encounter-announce-trader-surplus = {$name}: в секторе списанное военное имущество. Оружие, снаряжение и патроны, цены что надо. Подходите к борту, и чтобы мы видели ваши руки.
wf-encounter-name-trader-curios = Торговец диковинками {$designation}
wf-encounter-announce-trader-curios = {$name}: идём через сектор с антиквариатом и редкостями из поместий со всего фронтира. Всё в единственном экземпляре, и завтра этого здесь уже не будет.
wf-encounter-name-trader-medic = Поставщик медикаментов {$designation}
wf-encounter-announce-trader-medic = {$name}: в секторе медицинские товары. Перевязка, инъекторы, таблетки и оборудование для клиник дешевле станционных цен, пока есть в наличии.
wf-encounter-name-trader-shipwright = Корабел {$designation}
wf-encounter-announce-trader-shipwright = {$name}: в секторе корабельная оснастка прямо со стапеля — двигатели, гироскопы, приводы, шлюзы и платы к ним. Подходите к борту со списком переделок.
wf-encounter-name-trader-fence = Пиратский барыга {$designation}
wf-encounter-announce-trader-fence = {$name}: толкаем товар по сектору, вопросов не задаём. Оружие, снаряга и дешёвая контрабанда. Кто подойдёт с миром — милости просим поглядеть.

# Larger ambush
wf-encounter-name-ambush-large = Атакованный грузовоз {$designation}
wf-encounter-announce-ambush-large = Мэйдэй, мэйдэй, мэйдэй. {$name}. Два рейдера зажали нас, наши орудия их не сдерживают. Всем судам поблизости: нужна помощь, немедленно. Заплатим, сколько сможем.

# Stranded freighters. The adrift call is wf-encounter-distress-adrift above.
wf-encounter-name-stranded = Обездвиженный грузовоз {$designation}
wf-encounter-reward-thanks-stranded = Тяга снова есть. Кто бы вы ни были — спасибо. Отправили всё, чем смогли поделиться.

# False mayday. It is made at once, on the common channel, by the ship that baits the trap. Unlike a real call it gives no
# registered name and no position, says only that the drive is gone, and names a hull class that is not the one on the scanner.
wf-encounter-announce-false-mayday = Мэйдэй, мэйдэй. Это грузовоз класса «Брут», дрейфуем и теряем энергию. Двигатель отказал. Любое судно, подойдите и состыкуйтесь. Долго мы не протянем.
# Dweller hulks
wf-encounter-name-hulk = Брошенный корпус {$designation}
wf-encounter-announce-hulk = Диспетчерская всем судам: {$name}, дрейфует без регистрации, без энергии и не отвечает ни на одном канале. Сканеры фиксируют движение на борту. Корпус ничейный: кто зачистит его и оформит бумаги, тот может забрать.
wf-salvage-claim-gone = Корабля, указанного в этих бумагах, больше нет.
wf-salvage-claim-taken = У этого корабля уже есть владелец.
wf-salvage-claim-not-aboard = Чтобы заявить права на корабль, нужно находиться на борту.
wf-salvage-claim-no-card = Чтобы зарегистрировать корабль, нужна ID-карта без привязанного судна.
wf-salvage-claim-failed = Регистр не принимает заявку.
wf-salvage-claim-done = Корабль {$ship} зарегистрирован на вас.
# Encounter ship deeds
wf-encounter-deed-name = документы на {$ship}
wf-encounter-deed-gone = Корабля, указанного в этих документах, больше нет.
wf-encounter-deed-already = Корабль {$ship} уже закреплён навсегда.
wf-encounter-deed-done = Корабль {$ship} теперь закреплён навсегда. Он никогда не исчезнет.
wf-encounter-ambush-sprung-1 = Как мило, что заглянули. Никакого мэйдэя не было. Глуши двигатели и открывай трюмы, наши друзья уже на подходе.
wf-encounter-ambush-sprung-2 = Достаточно близко. Двигатель, кстати, в порядке. Глуши всё и жди абордажа, не то корабли у тебя за спиной откроют огонь.
wf-encounter-ambush-sprung-3 = Спасибо, что откликнулись. Спасать тут некого, кроме вас самих. Глуши двигатели, корабль мы забираем.
wf-encounter-announce-false-mayday-large = Мэйдэй, мэйдэй. Это грузовоз класса «Олимп», дрейфуем, освещение отказывает. Двигатель не работает. Пожалуйста, подойдите и состыкуйтесь. Долго мы не протянем.

# Skirmishes
wf-encounter-name-skirmish-patrol = Бой патруля с налётчиками {$designation}
wf-encounter-announce-skirmish-patrol = Диспетчерская всем судам: {$name}. Патруль TSF настиг пиратов, сейчас начнётся перестрелка. На вызовы никто не отвечает. Держитесь подальше, если не собираетесь принять чью-то сторону.
wf-encounter-name-skirmish-bands = Схватка банд налётчиков {$designation}
wf-encounter-announce-skirmish-bands = Диспетчерская всем судам: {$name}. Две банды налётчиков встретились в открытом космосе и сводят старые счёты. На вызовы не отвечают. Держитесь подальше от обеих или выберите одну.
wf-encounter-name-skirmish-corsairs = Бой патруля с корсарами {$designation}
wf-encounter-announce-skirmish-corsairs = Диспетчерская всем судам: {$name}. Патруль TSF загнал в угол экипаж корсаров RedSail. Ожидается плотный огонь. Кто окажется между ними, пусть пеняет на себя.
wf-encounter-name-skirmish-hostile = Затяжной бой {$designation}
wf-encounter-announce-skirmish-hostile = Диспетчерская всем судам: {$name}. Две вооружённые группы сражаются в открытом космосе и стреляют по всему, что приближается. Не подходите ни к одной.
wf-encounter-reward-thanks-skirmish-tsf = Патруль TSF судам, что встали рядом с нами: ваша помощь отмечена и оплачена.
wf-encounter-reward-thanks-skirmish-pirates = Для чужака ты неплохо дерёшься. Вот твоя доля с того, что мы с них сняли.
wf-encounter-reward-thanks-skirmish-corsairs = RedSail помнит добро. Забирай долю и лети дальше.

# Black market transport. Only a rumour goes out, once someone has fought it.
wf-encounter-name-blackmarket = Незарегистрированный транспорт {$designation}
wf-encounter-announce-blackmarket = Диспетчерская служба сектора получает неподтверждённые сообщения о стрельбе: {$name}, судно не значится ни в одном манифесте. Что бы оно ни везло, лицензии на это нет. Держитесь на расстоянии.
wf-encounter-blackmarket-zone-warn-1 = {$intruder}, ты в {$distance} метрах от частного судна. Разворачивайся. Дважды просить не будем.
wf-encounter-blackmarket-zone-warn-2 = {$intruder}, это частный груз, и что бы тебе ни показалось, ты ничего не видел. Увеличь дистанцию.
wf-encounter-blackmarket-zone-warn-3 = Тебя несёт туда, что тебя не касается, {$intruder}. Лети мимо.
wf-encounter-blackmarket-zone-attack = {$intruder}, это был твой последний шанс. Открыть огонь.

# Phaethon Dynasty navy. Its zone lines name nobody, because the hostile skirmishes use them on every ship.
wf-encounter-name-pdv-patrol = Патруль Династии {$designation}
wf-encounter-name-pdv-transport = Конвой снабжения Династии {$designation}
wf-encounter-announce-pdv-transport = Всем судам, говорит {$name}, конвой снабжения Династии Фаэтон под эскортом Авангарда. Пункт назначения: {$destination}. Судам Федерации держаться дальше одного километра. Дважды предупреждать не будем.
wf-encounter-pdv-zone-warn-1 = {$intruder}, вы в {$distance} метрах от судна Авангарда. Именем Султана, немедленно увеличьте дистанцию.
wf-encounter-pdv-zone-warn-2 = {$intruder}, вы внутри зоны предупреждения Авангарда. Немедленно отворачивайте, или по вам откроют огонь.
wf-encounter-pdv-zone-warn-3 = Судно {$intruder}, говорит Авангард. Измените курс и держитесь от нас подальше. Это последняя наша любезность.
wf-encounter-pdv-zone-attack = {$intruder}, вас предупреждали. Орудия Султана открывают огонь.
wf-encounter-name-pdv-backup = Атакованный патруль Династии {$designation}
wf-encounter-announce-pdv-backup = Всем, кто слышит, говорит {$name}. На нас напали истребители Федерации, они превосходят нас в огневой мощи. Требуется немедленная поддержка. Авангард возвращает долги, и с процентами.
wf-encounter-reward-thanks-pdv = Всем судам, откликнувшимся на наш вызов: Авангард благодарит вас, и Султан это запомнит. Оплата произведена.
wf-encounter-name-skirmish-navies = Схватка патрулей {$designation}
wf-encounter-announce-skirmish-navies = Диспетчерская всем судам: {$name}. Патруль TSF и патруль Династии встретились в открытом космосе и вот-вот откроют огонь. На вызовы не отвечают. Держитесь подальше, если не собираетесь принять чью-то сторону.
wf-encounter-name-skirmish-pdv-corsairs = Бой патруля Династии с корсарами {$designation}
wf-encounter-announce-skirmish-pdv-corsairs = Диспетчерская всем судам: {$name}. Патруль Династии настиг экипаж корсаров RedSail и намерен их добить. Ожидается плотный огонь. Кто окажется между ними, пусть пеняет на себя.
wf-encounter-reward-thanks-skirmish-pdv = Патруль Авангарда судам, что встали рядом с нами: ваша помощь отмечена, и казна Султана её оплатила.

# Frigates under attack
wf-encounter-name-frigate = Атакованный фрегат TSF {$designation}
wf-encounter-announce-frigate = Мэйдэй, мэйдэй, всем судам, говорит {$name}. Нас окружила пиратская стая, рейдеры и истребители со всех сторон, наши орудия не справляются. Любое вооружённое судно, атакуйте пиратов. Федерация заплатит, и заплатит щедро.
wf-encounter-name-pdv-frigate = Атакованный фрегат Династии {$designation}
wf-encounter-announce-pdv-frigate = Всем судам, всем судам, говорит {$name}. Ударная группа Федерации наседает со всех сторон, мы получаем попадания быстрее, чем успеваем отвечать. Любое вооружённое судно, атакуйте истребители Федерации. Авангард возвращает долги, и с процентами.

# Heavier and stranger patrols
wf-encounter-name-patrol-heavy = Тяжёлый патруль TSF {$designation}
wf-encounter-announce-patrol-heavy = Диспетчерская всем судам: {$name}. Канонерка Федерации с эскортом некоторое время будет стоять в дозоре. Район: {$destination}. Судам Династии рекомендуется держаться на расстоянии.
wf-encounter-name-pdv-patrol-heavy = Тяжёлый патруль Династии {$designation}
wf-encounter-announce-pdv-patrol-heavy = Диспетчерская всем судам: {$name}. Канонерка Авангарда с эскортом некоторое время будет стоять в дозоре. Район: {$destination}. Судам Федерации рекомендуется держаться на расстоянии.
wf-encounter-name-ussp-patrol = Остатки Союза {$designation}
wf-encounter-announce-ussp-patrol = Диспетчерская всем судам: {$name}. Военные корабли Союза удерживают позицию в открытом космосе и не отвечают на вызовы. Всему трафику рекомендуется обходить их стороной.
wf-encounter-ussp-zone-warn-1 = {$intruder}, вы на {$distance} метров в пространстве Союза. На ваших картах пространства Союза нет. На наших есть. Разворачивайтесь.
wf-encounter-ussp-zone-warn-2 = Судно {$intruder}, это военный корабль Союза. Ваша компания здесь ничего не значит. Уходите от нас.
wf-encounter-ussp-zone-warn-3 = {$intruder}, мы не сдавались и переговоров не ведём. Увеличьте дистанцию.
wf-encounter-ussp-zone-attack = {$intruder}, за Союз! Огонь.

# Capital fleet battle
wf-encounter-name-fleet-battle = Сражение капитальных флотов {$designation}
wf-encounter-announce-fleet-battle = ТРЕВОГА «ГАММА». Диспетчерская всем судам: {$name}. Капитальный корабль Федерации с фрегатным прикрытием встретил боевую группу Династии и вступает в бой. Всем гражданским судам держаться как можно дальше. Оба флота зовут к себе любое вооружённое судно, готовое за них сражаться.

# Capitals under attack
wf-encounter-name-capital = Атакованный капитальный корабль TSF {$designation}
wf-encounter-announce-capital = Мэйдэй, мэйдэй, всем судам, говорит {$name}. Нас окружила пиратская флотилия, рейдеры и истребители со всех сторон, повреждённые отсеки берут на абордаж. Любое вооружённое судно в секторе, атакуйте пиратов. Федерация запомнит тех, кто пришёл.
wf-encounter-name-pdv-capital = Атакованный капитальный корабль Династии {$designation}
wf-encounter-announce-pdv-capital = Всем судам, всем судам, говорит {$name}. Ударное крыло Федерации обрушилось на нас, прикрытие не выдерживает. Любое вооружённое судно, атакуйте силы Федерации. Султан не забывает долгов.

# Supercapitals under attack
wf-encounter-name-supercapital = Атакованный сверхкапитальный корабль TSF {$designation}
wf-encounter-announce-supercapital = Мэйдэй, мэйдэй, всем судам, говорит {$name}. Вся пиратская флотилия навалилась на «Чэнду»: тяжёлые корабли, рейдеры и истребители со всех сторон, прикрытие рушится. Это флагман Федерации. Все вооружённые суда в секторе, атакуйте пиратов. Федерация не забудет тех, кто пришёл.
wf-encounter-name-pdv-supercapital = Атакованный сверхкапитальный корабль Династии {$designation}
wf-encounter-announce-pdv-supercapital = Всем судам, всем судам, говорит {$name}. Ударные силы Федерации обрушили на «Юпитер» всё, что у них есть, прикрытие не выдерживает. Это флагман Авангарда. Все вооружённые суда в секторе, атакуйте силы Федерации. Султан не забывает долгов, и этот он не забудет.

# Supercapital fleet battle
wf-encounter-name-fleet-battle-large = Генеральное сражение флотов {$designation}
wf-encounter-announce-fleet-battle-large = ТРЕВОГА «ЭПСИЛОН». Диспетчерская всем судам: {$name}. Федерация и Династия бросили в бой сверхкапитальные корабли вместе с капитальными кораблями и истребительными крыльями. В открытом космосе идёт полномасштабное сражение. Всем гражданским судам немедленно очистить трассы сектора. Оба флота призывают все вооружённые суда, готовые за них сражаться.
wf-encounter-name-trader-exotic = Торговцы экзотикой {$designation}
wf-encounter-announce-trader-exotic = {$name}: в секторе под эскортом Blackhawk, везём корабельные орудия, узлы подвески и системы, которых нет ни в одном каталоге. Серьёзные покупатели могут подойти к борту. Остальным напоминаем: эскорт здесь не для красоты.

# Frigate, capital and supercapital patrols
wf-encounter-name-frigate-patrol = Фрегатный патруль TSF {$designation}
wf-encounter-announce-frigate-patrol = Диспетчерская всем судам: {$name}. Фрегат Федерации с истребительным крылом некоторое время будет стоять в дозоре. Район: {$destination}. Судам Династии рекомендуется держаться как можно дальше.
wf-encounter-name-pdv-frigate-patrol = Фрегатный патруль Династии {$designation}
wf-encounter-announce-pdv-frigate-patrol = Диспетчерская всем судам: {$name}. Фрегат Авангарда с истребительным крылом некоторое время будет стоять в дозоре. Район: {$destination}. Судам Федерации рекомендуется держаться как можно дальше.
wf-encounter-name-capital-patrol = Капитальный патруль TSF {$designation}
wf-encounter-announce-capital-patrol = Диспетчерская всем судам: {$name}. Капитальный корабль Федерации «Флисса» с истребительным крылом стоит в дозоре. Район: {$destination}. Судам Династии рекомендуется держаться как можно дальше.
wf-encounter-name-pdv-capital-patrol = Капитальный патруль Династии {$designation}
wf-encounter-announce-pdv-capital-patrol = Диспетчерская всем судам: {$name}. Капитальный корабль Авангарда «Сатурн» с истребительным крылом стоит в дозоре. Район: {$destination}. Судам Федерации рекомендуется держаться как можно дальше.
wf-encounter-name-supercapital-patrol = Сверхкапитальный патруль TSF {$designation}
wf-encounter-announce-supercapital-patrol = Диспетчерская всем судам: {$name}. Сверхкапитальный корабль Федерации «Чэнду» с истребительным крылом стоит в дозоре. Район: {$destination}. Судам Династии рекомендуется держаться как можно дальше.
wf-encounter-name-pdv-supercapital-patrol = Сверхкапитальный патруль Династии {$designation}
wf-encounter-announce-pdv-supercapital-patrol = Диспетчерская всем судам: {$name}. Сверхкапитальный корабль Авангарда «Юпитер» с истребительным крылом стоит в дозоре. Район: {$destination}. Судам Федерации рекомендуется держаться как можно дальше.

# Traders answering a hail; the caller can ask them to hold position so they can dock.
wf-encounter-trader-hail-greet = Торговец на связи, идём своим курсом. Чем можем помочь?
wf-encounter-trader-hail-holding = Торговец на связи. Стоим на месте, подходите, когда будете готовы.
wf-encounter-trader-hail-stop = Остановитесь, мы идём на стыковку.
wf-encounter-trader-hail-leave = Неважно.
wf-encounter-trader-hail-stopping = Принято. Держим позицию {$minutes} мин. Стыкуйтесь, когда будете готовы.
wf-encounter-trader-hail-cannot = Извините, здесь мы остановиться не можем.
wf-encounter-trader-hail-farewell = Счастливого пути.

wf-encounter-kill-bounty-paid = На ваш счёт зачислено талеров: {$amount}. Награда за убийство бойца организации «{$company}».
wf-encounter-reward-capped = Достигнут часовой лимит выплат ({$cap} талеров), поэтому ваша доля ({$name}) урезана.
