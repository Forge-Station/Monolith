## Игры, которые НПС играют за ставку (Content.Server/_WG/Minigames).

## Имена диллеров
ent-WGMinigameDealer = Весна Кейд
    .desc = Раздает карты, бросает кости и хранит банк. Платит за игру - казино выплачивает крупную сумму, когда проигрывает.
    .suffix = Мини-игры, Дилер
ent-WGMinigameSage = Старушка Тэмсин
    .desc = Старушка с головой, полной загадок, и кучей руды, которую она, кажется, никогда не теряет.
    .suffix = Мини-игры, Мудрец
ent-WGMinigameGambler = Дасти Рурк
    .desc = Бродяга с колодой карт, стаканом игральных костей и привычкой медленно проигрывать.
    .suffix = Мини-игры, Игрок
ent-WGMinigameOldMiner = Эзра Холлоуэй
    .desc = Шахтер-отшельник, старше туннелей, в которых он живет. Он играет ради руды, а не ради денег.
    .suffix = Мини-игры, Старый Мудрый Шахтёр

wg-minigame-name-orepiles = Рудные Отвалы
wg-minigame-name-liarsdice = Кости лжеца
wg-minigame-name-lockbox = Сейф
wg-minigame-name-higherlower = Выше или Ниже
wg-minigame-name-memory = Память
wg-minigame-name-riddles = Загадки

wg-minigame-difficulty-easy = легкий стол
wg-minigame-difficulty-normal = обычный стол
wg-minigame-difficulty-hard = сложный стол

## Предложение

wg-minigame-offer = {$game}, {$difficulty}. Ставка {$stake}. Победа приносит {$prize}. Играете?
wg-minigame-offer-ladder = {$game}, {$difficulty}. Ставка {$stake}. Полный заход приносит {$prize}; снятие раньше — меньше. Играете?
wg-minigame-declined = Как хотите...
wg-minigame-cooldown = Вы уже получили выигрыш от меня. Вернитесь через {$minutes ->
    [one] минуту
    *[other] {$minutes} минут
}.
wg-minigame-house-broke = Я выплатил всё, что мог сегодня. Попробуйте завтра.
wg-minigame-begin = Начнем играть!
wg-minigame-reward-item = {$count ->
    [one] {$item}
    *[other] {$count}x {$item}
}

## Окно

wg-minigame-window-title = Игра
wg-minigame-window-header = {$game}, {$difficulty}
wg-minigame-window-stakes = Ставка {$stake}. Приз {$prize}.
wg-minigame-window-won = Вы выиграли.
wg-minigame-window-lost = Вы проиграли.
wg-minigame-window-thinking = Они думают...
wg-minigame-line-start = Ваш ход.

## Рудные Отвалы

wg-minigame-ore-rules = Взять 1–3 руды за ход. Тот, кто берет последнюю, проигрывает.
wg-minigame-ore-take = Взять {$count}
wg-minigame-ore-pile = Осталось {$pile} руды
wg-minigame-ore-start = {$pile} руды на столе. Вы ходите первыми.
wg-minigame-ore-player-took = Вы взяли {$count}. Осталось {$pile}.
wg-minigame-ore-npc-took = Они взяли {$count}. Осталось {$pile}.
wg-minigame-ore-player-last = Вы взяли последнюю руду.
wg-minigame-ore-npc-last = Им пришлось взять последнюю руду.

## Кости лжеца

wg-minigame-dice-rules = Сделайте ставку на количество костей с определенной гранью или обвините в лжи предыдущую ставку.
wg-minigame-dice-bid = Ставка
wg-minigame-dice-call = Лжец!
wg-minigame-dice-pick = {$count} x {$face}
wg-minigame-dice-round = Раунд {$round} из {$rounds}
wg-minigame-dice-yours = Ваши кости: {$dice}
wg-minigame-dice-theirs = Их кости: {$count} под чашкой
wg-minigame-dice-theirs-shown = Их кости в прошлом раунде: {$dice}
wg-minigame-dice-no-bid = Нет ставки. Вы открываете.
wg-minigame-dice-your-bid = Ваша ставка: {$count} x {$face}
wg-minigame-dice-their-bid = Их ставка: {$count} x {$face}
wg-minigame-dice-start = Пять костей каждому, без джокеров. Выиграйте {$rounds} раундов подряд.
wg-minigame-dice-player-bid = Вы поставили {$count} x {$face}.
wg-minigame-dice-npc-bid = Они поставили {$count} x {$face}.
wg-minigame-dice-player-called-wrong = Вы обвинили. Было {$count} x {$face}. Ставка осталась в силе.
wg-minigame-dice-npc-called-right = Они обвинили. Было только {$count} x {$face}.
wg-minigame-dice-player-called-right = Вы обвинили. Было только {$count} x {$face}.
wg-minigame-dice-npc-called-wrong = Они обвинили. Было {$count} x {$face}. Ваша ставка осталась в силе.
wg-minigame-dice-round-won = Раунд за вами: было {$count} x {$face}. {$won} из {$rounds}. Новые кости.

## Сейф

wg-minigame-lock-rules = Угадайте код. Попадание: правильная цифра, правильное место. Близко: правильная цифра, неправильное место.
wg-minigame-lock-placeholder = Код
wg-minigame-lock-try = Попробовать
wg-minigame-lock-tries = {$left ->
    [one] 1 попытка осталась
    *[other] {$left} попыток осталось
}
wg-minigame-lock-code = Код был {$code}.
wg-minigame-lock-guess = {$code}: {$hits} попаданий, {$near} близко
wg-minigame-lock-start = Код из {$digits} цифр. У вас есть {$tries} попыток.
wg-minigame-lock-feedback = {$hits} попаданий, {$near} близко. Осталось {$left}.
wg-minigame-lock-open = Он щелкает открытым на попытке {$tries}.
wg-minigame-lock-jammed = Заклинило. Код был {$code}.

## Выше или Ниже

wg-minigame-cards-rules = Назовите следующую карту выше или ниже. Ничья проигрывает. Получаете выигрыш после любого правильного хода.
wg-minigame-cards-higher = Выше
wg-minigame-cards-lower = Ниже
wg-minigame-cards-cash-out = Снять выигрыш
wg-minigame-cards-card = {$rank} из {$suit}
wg-minigame-cards-run = Серия {$streak} из {$max}. Следующий правильный ход приносит {$next}x.
wg-minigame-cards-run-top = Серия {$streak}. Вершина лестницы.
wg-minigame-cards-start = Поднимайтесь по лестнице до {$top}x. Новая колода после каждой карты.
wg-minigame-cards-right = Правильно. Серия из {$streak}, стоит {$multiple}x.
wg-minigame-cards-wrong = Неправильный ход.
wg-minigame-cards-tie = Та же масть. Ничья проигрывает.
wg-minigame-cards-cashed = Вы сняли выигрыш на {$multiple}x.
wg-minigame-cards-top = Вершина лестницы: {$multiple}x.
wg-minigame-cards-rank-1 = Два
wg-minigame-cards-rank-2 = Три
wg-minigame-cards-rank-3 = Четыре
wg-minigame-cards-rank-4 = Пять
wg-minigame-cards-rank-5 = Шесть
wg-minigame-cards-rank-6 = Семь
wg-minigame-cards-rank-7 = Восемь
wg-minigame-cards-rank-8 = Девять
wg-minigame-cards-rank-9 = Десять
wg-minigame-cards-rank-10 = Джек
wg-minigame-cards-rank-11 = Дама
wg-minigame-cards-rank-12 = Король
wg-minigame-cards-rank-13 = Туз
wg-minigame-cards-suit-0 = Червы
wg-minigame-cards-suit-1 = Бубны
wg-minigame-cards-suit-2 = Крести
wg-minigame-cards-suit-3 = Пики

## Память

wg-minigame-memory-rules = Следите, как загораются панели, затем нажмите их в том же порядке.
wg-minigame-memory-progress = {$entered} из {$length} нажато. Достигните {$target}, чтобы выиграть.
wg-minigame-memory-start = Достигните последовательности из {$length}.
wg-minigame-memory-next = Правильно. Теперь {$length} из {$target}.
wg-minigame-memory-wrong = Неправильная панель. Вы достигли {$reached}.
wg-minigame-memory-won = Все правильно.

## Загадки

wg-minigame-riddle-number = Загадка {$number} из {$total}
wg-minigame-riddle-start = Ответьте правильно на {$count} загадок подряд.
wg-minigame-riddle-right = Правильно. Осталось {$left}.
wg-minigame-riddle-wrong = Неправильно.
wg-minigame-riddle-won = Все правильно.

## Хосты

wg-minigame-prompt-rules = Как это работает?

wg-minigame-dealer-greeting = Присаживайтесь. Карты, кости или сейф?
wg-minigame-dealer-farewell = Вернитесь, когда ваша удача вновь улыбнётся вам.
wg-minigame-dealer-prompt-cards = Давайте поиграем в Выше или Ниже.
wg-minigame-dealer-response-cards = Новая колода после каждой карты.
wg-minigame-dealer-prompt-dice = Кости лжеца.
wg-minigame-dealer-response-dice = Перемешайте кубик.
wg-minigame-dealer-prompt-lock = Я взломаю ваш сейф.
wg-minigame-dealer-response-lock = Четыре цифры. Не так много попыток.
wg-minigame-dealer-response-rules = Деньги на стол или покажите мне свой ID. Выиграйте, и я заплачу в несколько раз больше. Выиграйте один раз, и вам придется подождать перед следующей игрой.

wg-minigame-sage-greeting = Ах, посетитель. Вам нравятся головоломки?
wg-minigame-sage-farewell = Подумайте об этом.
wg-minigame-sage-prompt-riddles = Задавайте свои загадки.
wg-minigame-sage-response-riddles = Три подряд, без угадывания.
wg-minigame-sage-prompt-memory = Игра на память.
wg-minigame-sage-response-memory = Следите внимательно.
wg-minigame-sage-prompt-ore = Рудные отвалы, высокие ставки.
wg-minigame-sage-response-ore = Никто не побеждает меня в этой игре. Вы можете попробовать.
wg-minigame-sage-response-rules = Деньги на стол или ваш ID. Выиграйте, и я хорошо заплачу. Проиграете — останетесь без ничего.

# Forge-Change-Start: credits are called thalers
wg-minigame-gambler-greeting = Эй, приятель. У тебя есть несколько талеров? Повысим интерес.
# Forge-Change-End
wg-minigame-gambler-farewell = Увидимся по пути.
wg-minigame-gambler-prompt-ore = Рудные отвалы.
wg-minigame-gambler-response-ore = Последний проигрывает. Легко, правда?
wg-minigame-gambler-prompt-dice = Кости лжеца.
wg-minigame-gambler-response-dice = Не обманывайте меня сейчас.
wg-minigame-gambler-prompt-cards = Выше или Ниже.
wg-minigame-gambler-response-cards = Вот ваша первая карта.
wg-minigame-gambler-response-rules = Деньги на стол или ваш ID. Я заплачу три к одному. Не выигрывайте слишком часто.

wg-minigame-miner-greeting = Хм. Редко бывают посетители в этом секторе. Вы играете?
wg-minigame-miner-farewell = Берегите потолок.
wg-minigame-miner-prompt-ore-easy = Дружеская игра в рудные отвалы.
wg-minigame-miner-response-ore-easy = Я буду мягок. Золото и серебро, если вы победите.
wg-minigame-miner-prompt-dice = Кости лжеца за алмазы.
wg-minigame-miner-response-dice = Алмазы и уран в кульке.
wg-minigame-miner-prompt-ore-hard = Рудные отвалы. Ваша лучшая игра.
wg-minigame-miner-response-ore-hard = Победите меня, и алмазный бур будет вашим. Вы этого не сделаете.
wg-minigame-miner-response-rules = Ставка наличными или из сейфа с вашего счета. Я не платчу деньгами. Я платчу рудой и лучшим буром, который вы когда-либо держали.
