# Forge-Change: Russian translation of the Wolfgate NPC dialogue and encounter strings.
wg-encounter-ship-name = {$vessel} {$designation}
wg-encounter-name-convoy = Конвой {$designation}
wg-encounter-open-space = открытый космос

wg-encounter-name-patrol = Патруль TSF {$designation}
wg-encounter-name-freighter = Независимый грузовоз {$designation}
wg-encounter-name-tsf-transport = Транспорт TSF {$designation}
wg-encounter-cargo-none = без груза
wg-encounter-cargo-general = генеральный груз
wg-encounter-cargo-food = продовольствие
wg-encounter-cargo-medical = медикаменты
wg-encounter-cargo-industrial = промышленные материалы
wg-encounter-cargo-parts = корабельные детали
wg-encounter-cargo-munitions = боеприпасы
wg-encounter-cargo-arms = оружие и снаряжение
wg-encounter-cargo-luxury = предметы роскоши
wg-encounter-cargo-salvage = утиль и металлолом
wg-encounter-announce-freight-run = Говорит {$name}, входим в сектор. Груз: {$cargo}. Остановок: {$stops}, первая — {$destination}. Всему трафику: освободите нашу трассу.
wg-encounter-announce-tsf-transport = Всем судам, говорит {$name}, транспорт Транс-Солнечной Федерации под эскортом. Пункт назначения: {$destination}. Держитесь дальше одного километра. Дважды предупреждать не будем.
# $need is fuel, thrusters or none. A real call gives the ship's registered name as scanners show it, its position and what it lacks.
wg-encounter-distress-adrift = Мэйдэй, мэйдэй. Говорит {$name}, дрейфуем в точке {$x}, {$y}. { $need ->
    [fuel] Генераторы пусты, аккумуляторы сели. Нужно, чтобы нам привезли топливо на борт и запустили их.
    [thrusters] Наши двигатели разбиты. Нужен кто-то с ремонтным устройством или запасными двигателями.
   *[none] Мы потеряли ход. Просим помощи у любого судна.
}
wg-encounter-zone-warn-label = ЗОНА ПРЕДУПРЕЖДЕНИЯ
wg-encounter-zone-attack-label = ЗОНА ПОРАЖЕНИЯ
wg-encounter-zone-warn-1 = {$intruder}, вы в {$distance} метрах от судна с ограниченным доступом. Измените курс и увеличьте дистанцию немедленно.
wg-encounter-zone-warn-2 = {$intruder}, вы внутри нашей зоны предупреждения. Немедленно отворачивайте, иначе откроем огонь.
wg-encounter-zone-warn-3 = Судно {$intruder}, это предупреждение. Уходите от нас. Не приближайтесь.
wg-encounter-zone-attack = {$intruder}, вас предупреждали. Огонь по готовности.
wg-encounter-zone-unknown = Неопознанное судно
wg-encounter-zone-identify = Неопознанное судно на дистанции {$distance} метров, вы в запретной зоне без опознавательного сигнала. Включите IFF или немедленно отворачивайте. Это были предупредительные выстрелы, следующие ими не будут.
wg-encounter-pirate-zone-warn-1 = {$intruder}, глуши двигатели и стой где стоишь. Мы подходим к борту.
wg-encounter-pirate-zone-warn-2 = Эй, там, {$intruder}! Ложись в дрейф, открывай трюм — и никто не пострадает.
wg-encounter-pirate-zone-warn-3 = {$intruder}, ты залез в наши охотничьи угодья на {$distance} метров. Глуши движок.
wg-encounter-pirate-zone-attack = Медленно соображаешь, {$intruder}. Поджарить их.
wg-encounter-name-pirates = Неопознанные налётчики {$designation}
wg-encounter-name-boarders = Пиратская абордажная команда {$designation}
wg-encounter-name-trader = Странствующий торговец {$designation}
wg-encounter-name-backup = Атакованный патруль TSF {$designation}
wg-encounter-announce-backup = Всем, кто слышит, говорит {$name}. Ведём бой с пиратами, они превосходят нас в огневой мощи. Требуется немедленная поддержка. Федерация платит по долгам.
wg-encounter-reward-paid = За помощь ({$name}) на ваш счёт зачислено: {$amount} { $amount ->
        [one] кредит
        [few] кредита
       *[other] кредитов
    }.
wg-encounter-reward-paid-credits = За помощь ({$name}) на ваш счёт зачислено: {$amount} { $amount ->
        [one] кредит
        [few] кредита
       *[other] кредитов
    }. Выдано военных кредитов: {$credits}.
wg-encounter-reward-thanks-tsf = Всем судам, откликнувшимся на наш вызов: Федерация благодарит вас. Оплата произведена.
wg-encounter-reward-thanks-hauler = Кто бы вы ни были — спасибо. Отправили всё, чем смогли поделиться.
wg-encounter-announce-trader = {$name}: идём через сектор и торгуем со всеми, кто подойдёт к борту. Товара немного, цены низкие, возврата нет.
wg-encounter-name-ambush = Атакованный грузовоз {$designation}
wg-encounter-name-station-blockade = Пиратская блокада {$designation}
wg-encounter-announce-station-blockade = Всему трафику: налётчики перекрыли подходы к станции ({$origin}). Снабжение прервано, грузовозы поворачивают назад. Любому вооружённому судну, способному их отогнать, заплатят.
wg-encounter-blockade-zone-warn-1 = {$intruder}, ты в {$distance} метрах от нашей линии. На эту станцию никто не входит и никто не выходит. Поворачивай.
wg-encounter-blockade-zone-warn-2 = {$intruder}, этот коридор закрыт. Разворачивайся, живо.
wg-encounter-blockade-zone-warn-3 = Последнее предупреждение, {$intruder}. Блокаду никто не прорывает.
wg-encounter-blockade-zone-attack = {$intruder}, хотел прорваться? Открыть огонь.
wg-encounter-sender-traffic = Диспетчерская служба сектора
wg-encounter-announce-freighter = {$name} входит в сектор. Отправление: {$origin}, назначение: {$destination}, груз генеральный.
wg-encounter-announce-ambush = Мэйдэй, мэйдэй, мэйдэй. {$name}. На нас напали налётчики, уйти не можем. Всем судам поблизости: нам нужна огневая поддержка. Пожалуйста, скорее.

wg-encounter-preset-quiet = Спокойный сектор
wg-encounter-preset-standard = Обычный сектор
wg-encounter-preset-dangerous = Опасный сектор
wg-encounter-vote-title = Насколько опасным будет сектор в этом раунде?
wg-encounter-vote-initiator = Диспетчерская служба сектора
wg-encounter-vote-result = В этом раунде: {$preset}.

wg-encounter-resolution-expired = Истекло
wg-encounter-resolution-completed = Выполнено
wg-encounter-resolution-decided = Решено
wg-encounter-resolution-destroyed = Уничтожено
wg-encounter-resolution-ended = Завершено

# Admin encounter window
wg-encounter-admin-title = События
wg-encounter-admin-scheduler = Планировщик
wg-encounter-admin-enabled = Запускать события автоматически
wg-encounter-admin-paused = Пауза
wg-encounter-admin-next = Следующая попытка через {$time}
wg-encounter-admin-next-none = Не работает
wg-encounter-admin-interval = Каждые (секунд)
wg-encounter-admin-to = до
wg-encounter-admin-cap = Максимум одновременно
wg-encounter-admin-apply = Применить
wg-encounter-admin-schedule-now = Выбрать сейчас
wg-encounter-admin-start = Запустить событие
wg-encounter-admin-distance = Метров к северу от вас
wg-encounter-admin-spawn = Запустить
wg-encounter-admin-prototype-manual = {$id} (только вручную)
wg-encounter-admin-search = Поиск
wg-encounter-admin-keep = Держать до завершения вручную
wg-encounter-admin-tier-sector = Уровень угрозы сектора
wg-encounter-admin-tier = Уровень {$tier}
wg-encounter-admin-search-hint = название, прототип, корабль или состояние
wg-encounter-admin-none = Событий нет.
wg-encounter-admin-none-match = Ничего не найдено.
wg-encounter-admin-bad-input = Введите секунды, лимит и дистанцию целыми числами.
wg-encounter-admin-bad-settings = Интервалы должны быть от 30 до 86400 секунд, наибольший не меньше наименьшего, а лимит — от 0 до 10.
wg-encounter-admin-gone = Этого события или корабля больше нет.
wg-encounter-admin-expires = Истекает через {$time}
wg-encounter-admin-ship-gone = {$key}: исчез, сторона {$side}
wg-encounter-admin-teleport = Перейти
wg-encounter-admin-resolve = Разрешить
wg-encounter-admin-end = Завершить и удалить
wg-encounter-admin-crew = Экипаж
wg-encounter-admin-preset = Пресет
wg-encounter-admin-budget = Использовано бюджета: {$cost} из {$budget}
wg-encounter-admin-start-round = Разместить стартовые события
wg-encounter-admin-reveal = Раскрыть
wg-encounter-admin-tab-encounters = Идущие
wg-encounter-admin-tab-start = Запуск
wg-encounter-admin-tab-scheduler = Планировщик
wg-encounter-admin-show-resolved = Показывать завершённые
wg-encounter-admin-pick = Выберите событие слева.
wg-encounter-admin-start-search-hint = id прототипа
wg-encounter-admin-prototype = Событие
wg-encounter-admin-tier-label = Угроза
wg-encounter-admin-prototype-running = {$label} (идёт)
wg-encounter-admin-list-entry = {$rank}{$name} · {$ships} {$ships ->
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
wg-encounter-admin-detail-prototype = Прототип: {$prototype}
wg-encounter-admin-detail-state = Состояние: {$state}
wg-encounter-admin-detail-age = Идёт {$age}
wg-encounter-admin-detail-pinned = Держится до завершения вручную
wg-encounter-admin-detail-threat = Угроза {$threat}
wg-encounter-admin-ships = Корабли
wg-encounter-admin-ship-line = {$key}: {$name} · {$side} · {$status} · экипаж: {$crew}
wg-encounter-admin-ship-status-gone = исчез
wg-encounter-admin-ship-status-building = появляется
wg-encounter-admin-ship-status-simulated = симулируется
wg-encounter-admin-ship-status-disabled = выбыл из боя
wg-encounter-admin-ship-status-real = создан
wg-encounter-admin-order = Отдать приказ
wg-encounter-admin-order-ship = Корабль
wg-encounter-admin-order-do = Приказ
wg-encounter-admin-order-target = Цель
wg-encounter-admin-order-go = Выполнить
wg-encounter-admin-target = {$name} ({$players}), {$distance}
wg-encounter-admin-target-distance = {$km} км
wg-encounter-admin-target-elsewhere = другая карта
wg-encounter-admin-target-none = Нет кораблей игроков
wg-encounter-admin-order-extort = Вымогать
wg-encounter-admin-order-board = Взять на абордаж
wg-encounter-admin-order-attack = Атаковать
wg-encounter-admin-order-follow = Следовать
wg-encounter-admin-order-cometome = Лететь ко мне
wg-encounter-admin-order-hold = Держать позицию
wg-encounter-admin-order-resume = Вернуться к своим приказам
wg-encounter-admin-order-spawnnow = Создать сейчас
wg-encounter-admin-order-sendaway = Отослать
wg-encounter-admin-order-extort-hint = Идёт за целью ради дани: сближается, вызывает на связь и берёт на абордаж тех, кто не платит.
wg-encounter-admin-order-board-hint = Настигает цель, стыкуется и совершает налёт.
wg-encounter-admin-order-attack-hint = Вступает в бой с целью, затем остаётся там, где окажется.
wg-encounter-admin-order-follow-hint = Держится рядом с целью, затем удерживает позицию.
wg-encounter-admin-order-cometome-hint = Летит туда, где вы находитесь, и остаётся там.
wg-encounter-admin-order-hold-hint = Останавливается на месте.
wg-encounter-admin-order-resume-hint = Возвращается к приказам, с которыми был создан.
wg-encounter-admin-order-spawnnow-hint = Сразу строит корпус и экипаж симулируемого корабля, где бы он ни был.
wg-encounter-admin-order-sendaway-hint = Сворачивает событие: корабли уходят в прыжок, как только на борту никого не останется.
wg-encounter-admin-order-no-target = Выберите корабль игрока, на который направить приказ.
wg-encounter-admin-order-done = {$key}: {$order}.
wg-encounter-admin-order-resolved = Это событие уже закончилось.
wg-encounter-admin-order-building = Корабль ещё появляется, попробуйте чуть позже.
wg-encounter-admin-order-failed = Корабль не смог принять этот приказ.
wg-encounter-admin-order-not-extorter = Вымогать может только вымогатель.
wg-encounter-admin-order-boarding = Он уже берёт корабль на абордаж.
wg-encounter-admin-order-not-hunter = Брать на абордаж может только абордажный корабль.
wg-encounter-admin-order-not-here = Вы должны быть на карте этого корабля.
wg-encounter-admin-order-not-simulated = Этот корабль уже создан.

# wg_encounter command
cmd-wg_encounter-desc = Показывает, создаёт и завершает события, а также управляет планировщиком событий.
cmd-wg_encounter-help = Использование: {$command} list | spawn <prototype> [distance] [keep|jump] [tier=N] | end <encounter> | schedule | pause | resume
cmd-wg_encounter-hint-sub = <подкоманда>
cmd-wg_encounter-hint-prototype = <прототип события>
cmd-wg_encounter-hint-distance = [метров к северу от вас] [keep|jump]
cmd-wg_encounter-hint-keep = [держать до завершения | уйти в прыжок как обычно]
cmd-wg_encounter-hint-tier = [tier=0..5, если не указан — уровень угрозы сектора]
cmd-wg_encounter-hint-uid = <сущность события>
cmd-wg_encounter-list-line = {$uid} {$prototype} "{$name}" {$state}, кораблей: {$ships}, начало {$x}, {$y}
cmd-wg_encounter-list-footer = Событий: {$count}.
cmd-wg_encounter-state-active = Активно
cmd-wg_encounter-no-player = Чтобы создать событие, нужно тело или призрак на карте.
cmd-wg_encounter-unknown = {$prototype} не является событием.
cmd-wg_encounter-bad-distance = {$arg} — не дистанция от 0 до 20000.
cmd-wg_encounter-bad-tier = {$arg} — не уровень угрозы от tier=0 до tier={$max}.
cmd-wg_encounter-spawned = Запущено «{$name}», {$uid}.
cmd-wg_encounter-spawn-failed = Не удалось запустить {$prototype}. Станционным событиям нужна станция на этой карте (маршрутам — две); иначе в логе сервера указано, какой корабль не создался.
cmd-wg_encounter-not-found = {$arg} не является событием.
cmd-wg_encounter-ended = Событие {$uid} завершено, его корабли удалены.
cmd-wg_encounter-scheduled = Планировщик запустил {$uid}.
cmd-wg_encounter-not-scheduled = Планировщик ничего не запустил, причина в логе сервера.
cmd-wg_encounter-paused = Планировщик событий приостановлен.
cmd-wg_encounter-resumed = Планировщик событий возобновлён.
wg-encounter-distress-attacked = Мэйдэй, мэйдэй! Говорит {$name}. Нас атакуют в точке {$x}, {$y}. Кто-нибудь, пожалуйста, нам нужна помощь!
wg-encounter-map-object = Контакт: {$name}
wg-encounter-map-object-ranked = Контакт: {$name} · Угроза: {$threat}
wg-encounter-threat-rank = Угроза: {$threat ->
    [0] нет
    [1] один шеврон
    [2] два шеврона
    [3] три шеврона
    [4] одна звезда
    [5] две звезды
   *[other] три звезды
}
wg-encounter-threat-retrofit = Переоборудованные гражданские суда
wg-encounter-threat-gunship = Пиратские канонерки
wg-encounter-name-trader-surplus = Торговец армейскими излишками {$designation}
wg-encounter-announce-trader-surplus = {$name}: в секторе списанное военное имущество. Оружие, снаряжение и патроны, цены что надо. Подходите к борту, и чтобы мы видели ваши руки.
wg-encounter-name-trader-curios = Торговец диковинками {$designation}
wg-encounter-announce-trader-curios = {$name}: идём через сектор с антиквариатом и редкостями из поместий со всего фронтира. Всё в единственном экземпляре, и завтра этого здесь уже не будет.
wg-encounter-name-trader-medic = Поставщик медикаментов {$designation}
wg-encounter-announce-trader-medic = {$name}: в секторе медицинские товары. Перевязка, инъекторы, таблетки и оборудование для клиник дешевле станционных цен, пока есть в наличии.
wg-encounter-name-trader-shipwright = Корабел {$designation}
wg-encounter-announce-trader-shipwright = {$name}: в секторе корабельная оснастка прямо со стапеля — двигатели, гироскопы, приводы, шлюзы и платы к ним. Подходите к борту со списком переделок.
wg-encounter-name-trader-fence = Пиратский барыга {$designation}
wg-encounter-announce-trader-fence = {$name}: толкаем товар по сектору, вопросов не задаём. Оружие, снаряга и дешёвая контрабанда. Кто подойдёт с миром — милости просим поглядеть.

# Larger ambush
wg-encounter-name-ambush-large = Атакованный грузовоз {$designation}
wg-encounter-announce-ambush-large = Мэйдэй, мэйдэй, мэйдэй. {$name}. Два рейдера зажали нас, наши орудия их не сдерживают. Всем судам поблизости: нужна помощь, немедленно. Заплатим, сколько сможем.

# Stranded freighters. The adrift call is wg-encounter-distress-adrift above.
wg-encounter-name-stranded = Обездвиженный грузовоз {$designation}
wg-encounter-reward-thanks-stranded = Тяга снова есть. Кто бы вы ни были — спасибо. Отправили всё, чем смогли поделиться.

# False mayday. It is made at once, on the common channel, by the ship that baits the trap. Unlike a real call it gives no
# registered name and no position, says only that the drive is gone, and names a hull class that is not the one on the scanner.
wg-encounter-announce-false-mayday = Мэйдэй, мэйдэй. Это грузовоз класса «Брут», дрейфуем и теряем энергию. Двигатель отказал. Любое судно, подойдите и состыкуйтесь. Долго мы не протянем.
# Dweller hulks
wg-encounter-name-hulk = Брошенный корпус {$designation}
wg-encounter-announce-hulk = Диспетчерская всем судам: {$name}, дрейфует без регистрации, без энергии и не отвечает ни на одном канале. Сканеры фиксируют движение на борту. Корпус ничейный: кто зачистит его и оформит бумаги, тот может забрать.
wg-salvage-claim-gone = Корабля, указанного в этих бумагах, больше нет.
wg-salvage-claim-taken = У этого корабля уже есть владелец.
wg-salvage-claim-not-aboard = Чтобы заявить права на корабль, нужно находиться на борту.
wg-salvage-claim-no-card = Чтобы зарегистрировать корабль, нужна ID-карта без привязанного судна.
wg-salvage-claim-failed = Регистр не принимает заявку.
wg-salvage-claim-done = Корабль {$ship} зарегистрирован на вас.
# Encounter ship deeds
wg-encounter-deed-name = документы на {$ship}
wg-encounter-deed-gone = Корабля, указанного в этих документах, больше нет.
wg-encounter-deed-already = Корабль {$ship} уже закреплён навсегда.
wg-encounter-deed-done = Корабль {$ship} теперь закреплён навсегда. Он никогда не исчезнет.
wg-encounter-ambush-sprung-1 = Как мило, что заглянули. Никакого мэйдэя не было. Глуши двигатели и открывай трюмы, наши друзья уже на подходе.
wg-encounter-ambush-sprung-2 = Достаточно близко. Двигатель, кстати, в порядке. Глуши всё и жди абордажа, не то корабли у тебя за спиной откроют огонь.
wg-encounter-ambush-sprung-3 = Спасибо, что откликнулись. Спасать тут некого, кроме вас самих. Глуши двигатели, корабль мы забираем.
wg-encounter-announce-false-mayday-large = Мэйдэй, мэйдэй. Это грузовоз класса «Олимп», дрейфуем, освещение отказывает. Двигатель не работает. Пожалуйста, подойдите и состыкуйтесь. Долго мы не протянем.

# Skirmishes
wg-encounter-name-skirmish-patrol = Бой патруля с налётчиками {$designation}
wg-encounter-announce-skirmish-patrol = Диспетчерская всем судам: {$name}. Патруль TSF настиг пиратов, сейчас начнётся перестрелка. На вызовы никто не отвечает. Держитесь подальше, если не собираетесь принять чью-то сторону.
wg-encounter-name-skirmish-bands = Схватка банд налётчиков {$designation}
wg-encounter-announce-skirmish-bands = Диспетчерская всем судам: {$name}. Две банды налётчиков встретились в открытом космосе и сводят старые счёты. На вызовы не отвечают. Держитесь подальше от обеих или выберите одну.
wg-encounter-name-skirmish-corsairs = Бой патруля с корсарами {$designation}
wg-encounter-announce-skirmish-corsairs = Диспетчерская всем судам: {$name}. Патруль TSF загнал в угол экипаж корсаров RedSail. Ожидается плотный огонь. Кто окажется между ними, пусть пеняет на себя.
wg-encounter-name-skirmish-hostile = Затяжной бой {$designation}
wg-encounter-announce-skirmish-hostile = Диспетчерская всем судам: {$name}. Две вооружённые группы сражаются в открытом космосе и стреляют по всему, что приближается. Не подходите ни к одной.
wg-encounter-reward-thanks-skirmish-tsf = Патруль TSF судам, что встали рядом с нами: ваша помощь отмечена и оплачена.
wg-encounter-reward-thanks-skirmish-pirates = Для чужака ты неплохо дерёшься. Вот твоя доля с того, что мы с них сняли.
wg-encounter-reward-thanks-skirmish-corsairs = RedSail помнит добро. Забирай долю и лети дальше.

# Black market transport. Only a rumour goes out, once someone has fought it.
wg-encounter-name-blackmarket = Незарегистрированный транспорт {$designation}
wg-encounter-announce-blackmarket = Диспетчерская служба сектора получает неподтверждённые сообщения о стрельбе: {$name}, судно не значится ни в одном манифесте. Что бы оно ни везло, лицензии на это нет. Держитесь на расстоянии.
wg-encounter-blackmarket-zone-warn-1 = {$intruder}, ты в {$distance} метрах от частного судна. Разворачивайся. Дважды просить не будем.
wg-encounter-blackmarket-zone-warn-2 = {$intruder}, это частный груз, и что бы тебе ни показалось, ты ничего не видел. Увеличь дистанцию.
wg-encounter-blackmarket-zone-warn-3 = Тебя несёт туда, что тебя не касается, {$intruder}. Лети мимо.
wg-encounter-blackmarket-zone-attack = {$intruder}, это был твой последний шанс. Открыть огонь.

# Phaethon Dynasty navy. Its zone lines name nobody, because the hostile skirmishes use them on every ship.
wg-encounter-name-pdv-patrol = Патруль Династии {$designation}
wg-encounter-name-pdv-transport = Конвой снабжения Династии {$designation}
wg-encounter-announce-pdv-transport = Всем судам, говорит {$name}, конвой снабжения Династии Фаэтон под эскортом Авангарда. Пункт назначения: {$destination}. Судам Федерации держаться дальше одного километра. Дважды предупреждать не будем.
wg-encounter-pdv-zone-warn-1 = {$intruder}, вы в {$distance} метрах от судна Авангарда. Именем Султана, немедленно увеличьте дистанцию.
wg-encounter-pdv-zone-warn-2 = {$intruder}, вы внутри зоны предупреждения Авангарда. Немедленно отворачивайте, или по вам откроют огонь.
wg-encounter-pdv-zone-warn-3 = Судно {$intruder}, говорит Авангард. Измените курс и держитесь от нас подальше. Это последняя наша любезность.
wg-encounter-pdv-zone-attack = {$intruder}, вас предупреждали. Орудия Султана открывают огонь.
wg-encounter-name-pdv-backup = Атакованный патруль Династии {$designation}
wg-encounter-announce-pdv-backup = Всем, кто слышит, говорит {$name}. На нас напали истребители Федерации, они превосходят нас в огневой мощи. Требуется немедленная поддержка. Авангард возвращает долги, и с процентами.
wg-encounter-reward-thanks-pdv = Всем судам, откликнувшимся на наш вызов: Авангард благодарит вас, и Султан это запомнит. Оплата произведена.
wg-encounter-name-skirmish-navies = Схватка патрулей {$designation}
wg-encounter-announce-skirmish-navies = Диспетчерская всем судам: {$name}. Патруль TSF и патруль Династии встретились в открытом космосе и вот-вот откроют огонь. На вызовы не отвечают. Держитесь подальше, если не собираетесь принять чью-то сторону.
wg-encounter-name-skirmish-pdv-corsairs = Бой патруля Династии с корсарами {$designation}
wg-encounter-announce-skirmish-pdv-corsairs = Диспетчерская всем судам: {$name}. Патруль Династии настиг экипаж корсаров RedSail и намерен их добить. Ожидается плотный огонь. Кто окажется между ними, пусть пеняет на себя.
wg-encounter-reward-thanks-skirmish-pdv = Патруль Авангарда судам, что встали рядом с нами: ваша помощь отмечена, и казна Султана её оплатила.

# Frigates under attack
wg-encounter-name-frigate = Атакованный фрегат TSF {$designation}
wg-encounter-announce-frigate = Мэйдэй, мэйдэй, всем судам, говорит {$name}. Нас окружила пиратская стая, рейдеры и истребители со всех сторон, наши орудия не справляются. Любое вооружённое судно, атакуйте пиратов. Федерация заплатит, и заплатит щедро.
wg-encounter-name-pdv-frigate = Атакованный фрегат Династии {$designation}
wg-encounter-announce-pdv-frigate = Всем судам, всем судам, говорит {$name}. Ударная группа Федерации наседает со всех сторон, мы получаем попадания быстрее, чем успеваем отвечать. Любое вооружённое судно, атакуйте истребители Федерации. Авангард возвращает долги, и с процентами.

# Heavier and stranger patrols
wg-encounter-name-patrol-heavy = Тяжёлый патруль TSF {$designation}
wg-encounter-announce-patrol-heavy = Диспетчерская всем судам: {$name}. Канонерка Федерации с эскортом некоторое время будет стоять в дозоре. Район: {$destination}. Судам Династии рекомендуется держаться на расстоянии.
wg-encounter-name-pdv-patrol-heavy = Тяжёлый патруль Династии {$designation}
wg-encounter-announce-pdv-patrol-heavy = Диспетчерская всем судам: {$name}. Канонерка Авангарда с эскортом некоторое время будет стоять в дозоре. Район: {$destination}. Судам Федерации рекомендуется держаться на расстоянии.
wg-encounter-name-ussp-patrol = Остатки Союза {$designation}
wg-encounter-announce-ussp-patrol = Диспетчерская всем судам: {$name}. Военные корабли Союза удерживают позицию в открытом космосе и не отвечают на вызовы. Всему трафику рекомендуется обходить их стороной.
wg-encounter-ussp-zone-warn-1 = {$intruder}, вы на {$distance} метров в пространстве Союза. На ваших картах пространства Союза нет. На наших есть. Разворачивайтесь.
wg-encounter-ussp-zone-warn-2 = Судно {$intruder}, это военный корабль Союза. Ваша компания здесь ничего не значит. Уходите от нас.
wg-encounter-ussp-zone-warn-3 = {$intruder}, мы не сдавались и переговоров не ведём. Увеличьте дистанцию.
wg-encounter-ussp-zone-attack = {$intruder}, за Союз! Огонь.

# Capital fleet battle
wg-encounter-name-fleet-battle = Сражение капитальных флотов {$designation}
wg-encounter-announce-fleet-battle = ТРЕВОГА «ГАММА». Диспетчерская всем судам: {$name}. Капитальный корабль Федерации с фрегатным прикрытием встретил боевую группу Династии и вступает в бой. Всем гражданским судам держаться как можно дальше. Оба флота зовут к себе любое вооружённое судно, готовое за них сражаться.

# Capitals under attack
wg-encounter-name-capital = Атакованный капитальный корабль TSF {$designation}
wg-encounter-announce-capital = Мэйдэй, мэйдэй, всем судам, говорит {$name}. Нас окружила пиратская флотилия, рейдеры и истребители со всех сторон, повреждённые отсеки берут на абордаж. Любое вооружённое судно в секторе, атакуйте пиратов. Федерация запомнит тех, кто пришёл.
wg-encounter-name-pdv-capital = Атакованный капитальный корабль Династии {$designation}
wg-encounter-announce-pdv-capital = Всем судам, всем судам, говорит {$name}. Ударное крыло Федерации обрушилось на нас, прикрытие не выдерживает. Любое вооружённое судно, атакуйте силы Федерации. Султан не забывает долгов.

# Supercapitals under attack
wg-encounter-name-supercapital = Атакованный сверхкапитальный корабль TSF {$designation}
wg-encounter-announce-supercapital = Мэйдэй, мэйдэй, всем судам, говорит {$name}. Вся пиратская флотилия навалилась на «Чэнду»: тяжёлые корабли, рейдеры и истребители со всех сторон, прикрытие рушится. Это флагман Федерации. Все вооружённые суда в секторе, атакуйте пиратов. Федерация не забудет тех, кто пришёл.
wg-encounter-name-pdv-supercapital = Атакованный сверхкапитальный корабль Династии {$designation}
wg-encounter-announce-pdv-supercapital = Всем судам, всем судам, говорит {$name}. Ударные силы Федерации обрушили на «Юпитер» всё, что у них есть, прикрытие не выдерживает. Это флагман Авангарда. Все вооружённые суда в секторе, атакуйте силы Федерации. Султан не забывает долгов, и этот он не забудет.

# Supercapital fleet battle
wg-encounter-name-fleet-battle-large = Генеральное сражение флотов {$designation}
wg-encounter-announce-fleet-battle-large = ТРЕВОГА «ЭПСИЛОН». Диспетчерская всем судам: {$name}. Федерация и Династия бросили в бой сверхкапитальные корабли вместе с капитальными кораблями и истребительными крыльями. В открытом космосе идёт полномасштабное сражение. Всем гражданским судам немедленно очистить трассы сектора. Оба флота призывают все вооружённые суда, готовые за них сражаться.
wg-encounter-name-trader-exotic = Торговцы экзотикой {$designation}
wg-encounter-announce-trader-exotic = {$name}: в секторе под эскортом Blackhawk, везём корабельные орудия, узлы подвески и системы, которых нет ни в одном каталоге. Серьёзные покупатели могут подойти к борту. Остальным напоминаем: эскорт здесь не для красоты.

# Frigate, capital and supercapital patrols
wg-encounter-name-frigate-patrol = Фрегатный патруль TSF {$designation}
wg-encounter-announce-frigate-patrol = Диспетчерская всем судам: {$name}. Фрегат Федерации с истребительным крылом некоторое время будет стоять в дозоре. Район: {$destination}. Судам Династии рекомендуется держаться как можно дальше.
wg-encounter-name-pdv-frigate-patrol = Фрегатный патруль Династии {$designation}
wg-encounter-announce-pdv-frigate-patrol = Диспетчерская всем судам: {$name}. Фрегат Авангарда с истребительным крылом некоторое время будет стоять в дозоре. Район: {$destination}. Судам Федерации рекомендуется держаться как можно дальше.
wg-encounter-name-capital-patrol = Капитальный патруль TSF {$designation}
wg-encounter-announce-capital-patrol = Диспетчерская всем судам: {$name}. Капитальный корабль Федерации «Флисса» с истребительным крылом стоит в дозоре. Район: {$destination}. Судам Династии рекомендуется держаться как можно дальше.
wg-encounter-name-pdv-capital-patrol = Капитальный патруль Династии {$designation}
wg-encounter-announce-pdv-capital-patrol = Диспетчерская всем судам: {$name}. Капитальный корабль Авангарда «Сатурн» с истребительным крылом стоит в дозоре. Район: {$destination}. Судам Федерации рекомендуется держаться как можно дальше.
wg-encounter-name-supercapital-patrol = Сверхкапитальный патруль TSF {$designation}
wg-encounter-announce-supercapital-patrol = Диспетчерская всем судам: {$name}. Сверхкапитальный корабль Федерации «Чэнду» с истребительным крылом стоит в дозоре. Район: {$destination}. Судам Династии рекомендуется держаться как можно дальше.
wg-encounter-name-pdv-supercapital-patrol = Сверхкапитальный патруль Династии {$designation}
wg-encounter-announce-pdv-supercapital-patrol = Диспетчерская всем судам: {$name}. Сверхкапитальный корабль Авангарда «Юпитер» с истребительным крылом стоит в дозоре. Район: {$destination}. Судам Федерации рекомендуется держаться как можно дальше.

# Traders answering a hail; the caller can ask them to hold position so they can dock.
wg-encounter-trader-hail-greet = Торговец на связи, идём своим курсом. Чем можем помочь?
wg-encounter-trader-hail-holding = Торговец на связи. Стоим на месте, подходите, когда будете готовы.
wg-encounter-trader-hail-stop = Остановитесь, мы идём на стыковку.
wg-encounter-trader-hail-leave = Неважно.
wg-encounter-trader-hail-stopping = Принято. Держим позицию {$minutes} мин. Стыкуйтесь, когда будете готовы.
wg-encounter-trader-hail-cannot = Извините, здесь мы остановиться не можем.
wg-encounter-trader-hail-farewell = Счастливого пути.

wg-encounter-kill-bounty-paid = На ваш счёт зачислено талеров: {$amount}. Награда за убийство бойца организации «{$company}».
wg-encounter-reward-capped = Достигнут часовой лимит выплат ({$cap} талеров), поэтому ваша доля ({$name}) урезана.
