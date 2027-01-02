## The contract board, its messages and the Contracts PDA app.

wg-contract-board-title = Менеджер контрактов
wg-contract-board-name = доска контрактов
wg-contract-program-name = Контракты
wg-contract-station-unknown = неизвестная станция
wg-contract-designation-unknown = (не подтверждено)
wg-contract-thalers = {$amount} {$amount ->
        [one] кредит
        [few] кредиты
       *[other] кредитов
        [default] кредит
    }

wg-contract-rank-hostile = Враждебность
wg-contract-rank-distrusted = Недоверие
wg-contract-rank-applicant = Соискатель
wg-contract-rank-junior = Младший подрядчик
wg-contract-rank-member = Подрядчик
wg-contract-rank-experienced = Опытный подрядчик
wg-contract-rank-senior = Старший подрядчик

wg-contract-category-all = Все заказы
wg-contract-category-delivery = Доставка
wg-contract-category-hauling = Грузоперевозки
wg-contract-category-supply = Снабжение
wg-contract-category-mining = Шахтёрство
wg-contract-category-bounty = Охота за головами
wg-contract-category-salvage = Утилизация
wg-contract-category-escort = Сопровождение
wg-contract-category-science = Наука
wg-contract-category-planetary = Планетарные

wg-contract-tier-short = Ур. {$tier}
wg-contract-tier = Уровень риска {$tier}

wg-contract-status-offered = Предложен
wg-contract-status-active = Выполняется
wg-contract-status-completed = Выполнен
wg-contract-status-failed = Провален
wg-contract-status-abandoned = Отменён
wg-contract-status-void = Отозван

wg-contract-time-left = Осталось {$time}
wg-contract-time-allowed = Лимит: {$minutes} мин

## Board window

wg-contract-tab-offers = Заказы ({$count})
wg-contract-tab-accepted = Взятые ({$count}/{$max})
wg-contract-tab-history = История
wg-contract-tab-standing = Репутация
wg-contract-rail-entry = {$name} ({$count})
wg-contract-board-slots = {$crew ->
    [1] В одиночку: {$slots} слот контракта. Экипаж из {$next} чел. вместит больше.
   *[other] Экипаж из {$crew} чел.: {$slots} общих слотов контрактов. Экипаж из {$next} чел. вместит на один больше.
} Отслеживайте их в приложении «Контракты» на вашем КПК.
wg-contract-board-no-character = Контракты оформляются на персонажа. Призраки могут только просматривать доску.
wg-contract-board-owed = Причитающиеся вам {$pay} {$pay ->
        [one] кредит
        [few] кредиты
       *[other] кредитов
    } будут выплачены, как только ваш счёт сможет их принять.

wg-contract-empty-offers = В этой категории сейчас нет заказов. Наниматели обновляют список каждые несколько минут.
wg-contract-empty-planetary = Планетарные операции откроются после выдачи лицензий на разведку поверхности. Загляните позже.
wg-contract-empty-accepted = У вас нет активных контрактов. Возьмите заказ на любой доске контрактов.
wg-contract-empty-history = В эту смену ещё ничего не завершено.

wg-contract-details-none = Выберите контракт.
wg-contract-details-title = [font size=14][bold]{$title}[/bold][/font]
wg-contract-details-objectives = ЗАДАЧИ
wg-contract-details-objective = {$done ->
    [true] [color=#7fd18b]+[/color] [color=#8b98a5]{$text}[/color]
   *[false] [color=#5fc3e4]>[/color] {$text}
}
wg-contract-details-location = МЕСТОПОЛОЖЕНИЕ
wg-contract-details-coordinates = Координаты: {$x}, {$y} (введите их на панели путевых точек за штурвалом)
wg-contract-details-terms = УСЛОВИЯ
wg-contract-details-reward = Награда
wg-contract-details-deposit = Залог
wg-contract-details-deposit-none = Нет
wg-contract-details-time = Лимит времени
wg-contract-details-deadline = Осталось времени
wg-contract-details-offer-ends = Предложение истекает через

wg-contract-action-accept = {$deposit ->
    [0] Принять контракт
   *[other] Принять контракт (внести залог {$deposit})
}
wg-contract-action-abandon = Отказаться от контракта
wg-contract-action-abandon-confirm = {$deposit ->
    [0] Нажмите ещё раз для отказа
   *[other] Нажмите ещё раз для отказа с потерей залога ({$deposit})
}

wg-contract-standing-help = Репутация сохраняется между сменами. Она растёт с каждым выполненным контрактом и падает при провале, отказе, работе против интересов нанимателя или атаке цели по чужому контракту. Плохая репутация каждую смену немного смещается обратно к нейтральной, заработанная остаётся. Для 2-го уровня нужен ранг «Соискатель», для 3-го и выше — ещё больше; при «Недоверии» доступен только 1-й уровень, а наниматели со статусом «Враждебность» не станут иметь с вами дел.
wg-contract-standing-absent = {$description} (отсутствует в секторе в эту смену)
wg-contract-standing-progress = {$points} / {$next} до следующего ранга
wg-contract-standing-max = {$points}: максимальный ранг

wg-contract-pda-hint = На досках доступно заказов: {$offers}. {$crew ->
    [1] В одиночку: {$slots} слот.
   *[other] Экипаж из {$crew} чел.: {$slots} общих слотов.
}

## Why an offer cannot be taken

wg-contract-locked-no-character = Чтобы брать контракты, нужно играть за персонажа.
wg-contract-locked-rank = Требуется ранг «{$rank}» у этого нанимателя.
wg-contract-locked-full = Ваш экипаж уже взял {$max ->
    [one] свой единственный контракт. Более крупный экипаж сможет взять больше.
   *[other] все {$max} доступных контракта. Более крупный экипаж сможет взять больше.
}
wg-contract-locked-requires = Необходимо иметь при себе: {$items}.
wg-contract-locked-crew = Требуется экипаж из {$needed} чел. в секторе; в вашем сейчас {$size}. Соберите команду в меню настройки экипажа.
wg-contract-locked-company = {$contractor} работает только со своими людьми.
wg-contract-locked-hostile = {$contractor} не станет иметь с вами дел. Ваша репутация у них — «Враждебность».
wg-contract-error-gone = Кто-то другой уже забрал этот контракт.
wg-contract-error-deposit = На вашем счёте недостаточно средств для залога в {$deposit} {$deposit ->
        [one] кредит
        [few] кредиты
       *[other] кредитов
    }.
wg-contract-error-start = Контракт сорвался ещё до начала. Ваш залог возвращён.

## Messages to the holder

wg-contract-message-wrap = [color=#9fd3e0][bold]Контракты:[/bold] {$message}[/color]
wg-contract-accepted = Принят контракт «{$title}». У вас есть {$deadline} мин. Отслеживайте его в приложении «Контракты» на вашем КПК.
wg-contract-abandoned = Вы отказались от контракта «{$title}». Залог удержан.
wg-contract-completed = Контракт «{$title}» выполнен. На ваш счёт зачислено {$pay} {$pay ->
        [one] кредит
        [few] кредиты
       *[other] кредитов
    }{$crew ->
        [1] .
       *[other] — ваша доля от общей выплаты экипажу.
    }
wg-contract-completed-owed = Контракт «{$title}» выполнен. Причитающиеся вам {$pay} {$pay ->
        [one] кредит будет выплачен
        [few] кредиты будут выплачены
       *[other] кредитов будут выплачены
    }, как только ваш счёт сможет принять перевод.
wg-contract-failed = Контракт «{$title}» провален: {$reason} Залог удержан.
wg-contract-void = Контракт «{$title}» отозван: {$reason} {$deposit ->
    [0] {""}
   *[other] Ваш залог в {$deposit} {$deposit ->
        [one] кредит возвращён
        [few] кредиты возвращены
       *[other] кредитов возвращены
    }.
}
wg-contract-owed-paid = Задолженность по завершённым контрактам в размере {$pay} {$pay ->
        [one] кредит зачислена
        [few] кредиты зачислены
       *[other] кредитов зачислены
    } на ваш счёт.
wg-contract-package-delivered = «{$title}»: доставлено {$done} из {$count}.
wg-contract-anomaly-surveyed = «{$title}»: просканировано аномалий — {$done} из {$count}.

wg-contract-reason-expired = время вышло.
wg-contract-reason-lost = груз был уничтожен или утерян.
wg-contract-reason-escaped = цель ушла.
wg-contract-reason-target-gone = цель больше не находится в секторе.
wg-contract-reason-escort-lost = сопровождаемое судно было потеряно.
wg-contract-reason-anomaly-collapsed = аномалия схлопнулась до завершения сканирования.
wg-contract-reason-hull-lost = корпус был уничтожен.

wg-contract-interfered = Вы открыли огонь по цели, закреплённой за {$claimant} по контракту от {$contractor}. Ваша репутация у {$contractor} снизилась на {$points}.

## Contract cargo

wg-contract-package-name = {$name} для {$destination}
wg-contract-crate-name = контрактный ящик №{$id} для {$destination}
wg-contract-crate-void-name = пустой контрактный ящик
wg-contract-wreck-name = Обломки (контракт №{$id})
wg-contract-item-examine = [color=#9fd3e0]Контракт №{$id}, «{$title}», исполнитель: {$holder}. Доставить на {$destination}.[/color]
wg-contract-crate-line = {$done ->
    [true] [color=#7fd18b]{$name}: {$have}/{$count}[/color]
   *[false] {$name}: {$have}/{$count}
}
wg-contract-crate-missing-line = {$count} {$name}
wg-contract-crate-short = Недостача по накладной: {$missing}.

## Where to go, and what to do

wg-contract-location-courier = Заберите на {$origin}, доставьте на {$destination} ({$km} км).
wg-contract-location-supply = Заберите ящик по накладной у доски и доставьте его закрытым на {$destination} ({$km} км).
wg-contract-location-bounty = {$active ->
    [true] Последний раз цель видели примерно в {$km} км от {$home}. Она отмечена на радаре сектора.
   *[false] Цель замечена примерно в {$km} км от {$home}. Точные координаты — после принятия.
}
wg-contract-location-recovery = {$active ->
    [true] Обломки примерно в {$km} км от {$home}. Доставьте находку на {$destination}.
   *[false] Обломки обнаружены примерно в {$km} км от {$home}. Точные координаты — после принятия; доставьте находку на {$destination}.
}

wg-contract-objective-courier = Доставить груз на {$destination} ({$done}/{$count})
wg-contract-objective-goods = {$active ->
    [true] Упаковать {$name} ({$have}/{$count})
   *[false] Упаковать {$count} {$name}
}
wg-contract-objective-crate = Закрыть ящик на борту {$destination}
wg-contract-objective-bounty = Уничтожить: {$target}
wg-contract-objective-recover = Забрать с обломков: {$item}
wg-contract-objective-return = Доставить {$item} на {$destination}
wg-contract-location-survey = {$active ->
    [true] Заброшенное судно примерно в {$km} км от {$home}. На борту возможны враги.
   *[false] Заброшенное судно обнаружено примерно в {$km} км от {$home}. Точные координаты — после принятия.
}
wg-contract-location-tow = {$active ->
    [true] Заброшенное судно примерно в {$km} км от {$home}. Отбуксируйте его в радиус {$range} м от {$home}.
   *[false] Заброшенное судно обнаружено примерно в {$km} км от {$home}. Точные координаты — после принятия.
}
wg-contract-objective-tow = {$gap ->
    [-1] Отбуксировать заброшенное судно в радиус {$range} м от {$destination}
   *[other] Отбуксировать заброшенное судно в радиус {$range} м от {$destination} (осталось {$gap} м)
}
wg-contract-objective-survey = Просканировать все аномалии на борту сканером аномалий ({$done}/{$count})
wg-contract-objective-escort-meet = Встретить {$target} в точке рандеву
wg-contract-objective-escort = Безопасно сопроводить {$target} до {$destination}
wg-contract-location-escort = {$active ->
    [true] Точка рандеву примерно в 1–2 км от {$home}; сопровождение до {$destination} ({$km} км). Судно ждёт вас там.
   *[false] Точка рандеву у {$home}, сопровождение до {$destination} ({$km} км). Точные координаты — после принятия.
}

wg-contract-claimed-name = {$name} [взято: {$claimant}]
wg-contract-marker-name = Контракт №{$id}
wg-contract-row-holder = исполнитель: {$holder}
wg-contract-harms = -{$points} репутации у {$contractor}
wg-contract-credits = {$amount} {$credit}
wg-contract-details-bonus = Бонус
wg-contract-details-holder = Исполнитель
wg-contract-details-harms = Репутация
wg-contract-employer = Работа на {$contractor}, в интересах {$employer}.
wg-contract-details-requires = Взять с собой
wg-contract-requires-rope = моток прочного троса или буксировочный кабель
wg-contract-requires-tether-installer = установщик привязи
wg-contract-row-crew = экипаж от {$crew} чел.
wg-contract-details-crew = Требуется
wg-contract-details-crew-bonus = Бонус за экипаж
wg-contract-details-share = Доля экипажа
wg-contract-crew-bonus = +{$percent}% за каждого члена экипажа сверх {$past}, но не более +{$most}%
wg-contract-share = {$pool} кредитов на экипаж из {$size} чел., по {$each} каждому

wg-contract-goods-entry = {$count} {$name}

## Admin commands

cmd-contractpost-desc = Размещает заказ на доске контрактов по шаблону контракта.
cmd-contractpost-help = Использование: contractpost <wgContract id>
cmd-contractpost-hint = ID прототипа wgContract
cmd-contractpost-invalid = Ожидался один ID прототипа wgContract.
cmd-contractpost-failed = Не удалось разместить {$template}: отсутствует доска, станция нанимателя не в раунде или нет подходящего пункта назначения.
cmd-contractpost-done = Размещён заказ №{$id} «{$title}» с наградой {$reward} {$reward ->
        [one] кредит
        [few] кредиты
       *[other] кредитов
    }.
cmd-contractlist-desc = Выводит список всех предложений и активных контрактов на доске.
cmd-contractlist-help = Использование: contractlist
cmd-contractlist-none = На доске контрактов пусто.
cmd-contractlist-entry = №{$id} [{$status}] {$title}: {$reward} {$reward ->
        [one] кредит
        [few] кредиты
       *[other] кредитов
    }, исполнитель: {$holder}

## Guidebook

guide-entry-wg-contracts = Контракты

## The second set of objectives.

wg-contract-location-mail = Заберите посылки у доски; доставьте каждую на свою станцию (остановок: {$count}, около {$km} км).
wg-contract-objective-mail = Доставить посылку для {$destination}
wg-contract-location-sweep = {$active ->
    [true] {$count} точек от {$home}, до {$km} км. Следующая отмечена в ваших путевых точках.
   *[false] {$count} точек от {$home}, до {$km} км. Координаты — после принятия.
}
wg-contract-objective-sweep-count = Зафиксировать {$count} точек в открытом космосе
wg-contract-objective-sweep = Зафиксировать точку по координатам {$x}, {$y}
wg-contract-location-derelict = {$active ->
    [true] Заброшенное судно примерно в {$km} км от {$home}.
   *[false] Заброшенное судно обнаружено примерно в {$km} км от {$home}. Точные координаты — после принятия.
}
wg-contract-objective-clear = Уничтожить все гнёзда на борту ({$done}/{$count})
wg-contract-objective-repair-weld = Заварить маяк
wg-contract-objective-repair-cell = Вставить батарею
wg-contract-objective-download = Находиться у терминала до завершения загрузки ({$percent}%, всего {$minutes} мин)
wg-contract-objective-inspect = Найти подозрительный грузовой ящик и осмотреть его

wg-contract-point-logged = «{$title}»: зафиксировано точек — {$done} из {$count}.
wg-contract-download-started = «{$title}»: загрузка начата. Оставайтесь у терминала — она остановится, если рядом никого не будет.
wg-contract-follow-up = Новая зацепка: заказ «{$title}» зарезервирован на доске для вашего экипажа на ближайшие {$minutes} мин.
wg-contract-inspect-verb = Осмотреть груз
wg-contract-inspect-done = Вы сверяете содержимое ящика с накладной и фиксируете, что там находится на самом деле.
wg-contract-reason-device-lost = цель на борту заброшенного судна была уничтожена.

## Cargo pickup terminal

wg-contract-pickup-title = Выдача контрактного груза
wg-contract-pickup-station = Станция: {$station}
wg-contract-pickup-ready-count = Ожидает выдачи: {$count}
wg-contract-pickup-empty = На этой станции нет грузов вашего экипажа к выдаче.
wg-contract-pickup-destination = Доставить на {$destination}
wg-contract-pickup-cargo = {$package} × {$count}
wg-contract-pickup-claim = Забрать груз ({$count} шт.)
wg-contract-pickup-claimed = Контрактный груз выдан.
wg-contract-pickup-error-unavailable = Этот терминал выдачи не привязан к станции.
wg-contract-pickup-error-gone = Этот груз больше не ожидает выдачи вашему экипажу здесь.
wg-contract-pickup-error-space = Недостаточно свободного места вокруг терминала или площадки выдачи.
wg-contract-pickup-fallback = «{$title}»: терминал выдачи на {$origin} недоступен — груз размещён на стандартной точке выдачи станции.
wg-contract-reason-pickup-unavailable = станция отправления больше не может выдать груз.
wg-contract-objective-courier-pickup = Забрать груз в терминале выдачи на {$origin}
