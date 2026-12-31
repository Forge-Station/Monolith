## Окно

forge-auction-window-title = Аукцион сектора
forge-auction-program-name = Аукцион
forge-auction-pda-window = Аукцион открыт в отдельном окне.
forge-auction-pda-open = Открыть аукцион
forge-auction-balance = Баланс
forge-auction-pending = К получению
forge-auction-claim-balance = Получить
forge-auction-slots = Слоты лотов
forge-auction-buy-slot = + слот · {$price}
forge-auction-buy-slot-confirm = Купить слот за {$price}?
forge-auction-disabled = Аукцион закрыт
forge-auction-mode-terminal = Терминал · паллет рядом: {$pallets}
forge-auction-mode-pda = КПК · выставлять и забирать товар — у терминала
forge-auction-rules = Сбор за выставление {$fee} (не меньше {$minFee}) · комиссия с продажи {$commission} · шаг ставки {$step} · всё живёт до конца раунда
forge-auction-tab-market = Торги ({$count})
forge-auction-tab-sell = Выставить
forge-auction-tab-my-lots = Мои лоты ({$count})
forge-auction-tab-purchases = { $count ->
    [0] Покупки
   *[other] Покупки · ждут: {$count}
}
forge-auction-time-hours = {$hours} ч {$minutes} мин
forge-auction-time-minutes = {$minutes} мин
forge-auction-time-seconds = {$seconds} с

## Торги

forge-auction-search-placeholder = Поиск по названию, предмету или продавцу...
forge-auction-sort-newest = Сначала новые
forge-auction-sort-endingsoon = Скоро закончатся
forge-auction-sort-priceascending = Сначала дешёвые
forge-auction-sort-pricedescending = Сначала дорогие
forge-auction-sort-mostbids = Больше ставок
forge-auction-filter-all = Все
forge-auction-filter-buyout = С выкупом
forge-auction-filter-mybids = Мои ставки
forge-auction-market-empty = Сейчас ничего не продаётся.
forge-auction-market-no-match = Ничего не найдено.
forge-auction-select-lot = Выберите лот слева.
forge-auction-current-bid = Ставка
forge-auction-start-price = Старт
forge-auction-buyout-short = выкуп {$price}
forge-auction-badge-mine = Ваш лот
forge-auction-badge-leading = Вы лидируете
forge-auction-badge-outbid = Ставку перебили
forge-auction-badge-buyout = Выкуп
forge-auction-badge-bids = { $count ->
    [one] {$count} ставка
    [few] {$count} ставки
   *[other] {$count} ставок
}
forge-auction-badge-items = { $count ->
    [one] {$count} предмет
    [few] {$count} предмета
   *[other] {$count} предметов
}
forge-auction-seller = Продавец: {$seller}
forge-auction-time-left = Осталось: {$time}
forge-auction-current-bid-by = Текущая ставка · {$bidder}
forge-auction-no-bids-yet = Ставок ещё нет · стартовая цена
forge-auction-min-bid = Минимальная ставка: {$amount}
forge-auction-bid-min = Мин.
forge-auction-bid = Сделать ставку
forge-auction-bid-amount = Поставить {$amount}
forge-auction-buyout = Выкупить за {$price}
forge-auction-buyout-confirm = Точно выкупить? Спишется {$price}
forge-auction-note-mine = Это ваш лот. Управлять им — во вкладке «Мои лоты».
forge-auction-note-leading = Ваша ставка лидирует. Если её перебьют, деньги вернутся.
forge-auction-note-terminal = Ставка списывается сразу и возвращается, если её перебьют. Выигранный лот можно забрать на паллет у этого терминала.
forge-auction-note-pda = Ставка списывается сразу и возвращается, если её перебьют. Выигранный лот забирается у любого терминала аукциона.
forge-auction-detail-items = Состав лота
forge-auction-detail-history = История ставок
forge-auction-history-empty = Ставок пока нет.
forge-auction-ago = {$time} назад

## Выставить

forge-auction-sell-pda-title = Выставлять лоты можно только у терминала
forge-auction-sell-pda-text = Положите вещи на грузовой паллет рядом с терминалом аукциона — на станции или на своём шаттле — и откройте терминал.
forge-auction-no-pallets = Рядом с терминалом нет грузовых паллет.
forge-auction-pallet-info = Паллет: {$pallets} · предметов на них: {$items}
forge-auction-pallet-empty = Положите товар на грузовой паллет рядом с терминалом и нажмите «Обновить».
forge-auction-select-all = Выбрать всё / снять
forge-auction-refresh = Обновить
forge-auction-appraisal = оценка {$value}
forge-auction-new-lot = Новый лот
forge-auction-selection = Выбрано {$count} из {$max} · оценка карго {$value}
forge-auction-field-title = Название
forge-auction-field-title-placeholder = Если пусто — по первому предмету
forge-auction-field-description = Описание
forge-auction-field-description-placeholder = Необязательно
forge-auction-field-start = Стартовая цена
forge-auction-suggest-price = По оценке
forge-auction-field-buyout-enable = Цена выкупа (купить сразу)
forge-auction-field-buyout-placeholder = Больше стартовой цены
forge-auction-field-duration = Срок торгов
forge-auction-fee-preview = Сбор за выставление: {$fee} (не возвращается)
forge-auction-net-preview = Получите при продаже: от {$min}
forge-auction-net-preview-buyout = Получите при продаже: от {$min} до {$max}
forge-auction-create-lot = Выставить на торги
forge-auction-hint-no-slots = Все слоты заняты. Купите слот или дождитесь окончания лотов.
forge-auction-hint-select = Выберите предметы слева.
forge-auction-hint-start = Укажите стартовую цену.
forge-auction-hint-buyout = Цена выкупа должна быть больше стартовой.

## Мои лоты и покупки

forge-auction-my-lots-empty = У вас нет лотов.
forge-auction-purchases-empty = Вы ещё ничего не купили.
forge-auction-status-active = Идут торги
forge-auction-status-sold = Продан
forge-auction-status-expired = Не продан
forge-auction-status-cancelled = Снят с продажи
forge-auction-status-returned = Забран
forge-auction-status-awaiting = Ждёт получения
forge-auction-status-picked-up = Получен
forge-auction-sell-now = Продать сейчас за {$amount}
forge-auction-sell-now-confirm = Точно продать за {$amount}?
forge-auction-withdraw = Снять с продажи
forge-auction-withdraw-confirm = Точно снять? Сбор не вернётся
forge-auction-take-back = Забрать на паллет
forge-auction-pickup = Забрать на паллет
forge-auction-pickup-at-terminal = Забрать можно у терминала аукциона.
forge-auction-paid = Куплено за {$price} · продавец {$seller}
forge-auction-line-bids = {$count} ст. · лидирует {$leader} · осталось {$time}
forge-auction-line-no-bids = Ставок нет · старт {$start} · осталось {$time}
forge-auction-line-sold = Покупатель: {$buyer} · цена {$price}
forge-auction-line-expired = Срок вышел без ставок. Заберите предметы.
forge-auction-line-cancelled = Снят с продажи. Заберите предметы.
forge-auction-line-returned = Предметы забраны.

## Ответы сервера

forge-auction-default-title = {$name} и ещё {$more}
forge-auction-listed = Лот «{$title}» выставлен. Сбор: {$fee}.
forge-auction-bid-placed = Ставка {$amount} на «{$title}» принята.
forge-auction-bid-placed-extended = Ставка {$amount} на «{$title}» принята. Торги продлены.
forge-auction-bought = Вы выкупили «{$title}» за {$price}. Товар на паллете.
forge-auction-bought-pickup = Вы выкупили «{$title}» за {$price}. Заберите его у терминала аукциона.
forge-auction-sold-now = «{$title}» продан {$buyer} за {$amount}.
forge-auction-returned = «{$title}» возвращён на паллет.
forge-auction-picked-up = «{$title}» на паллете.
forge-auction-cancelled-go-terminal = Лот «{$title}» снят. Заберите предметы у терминала аукциона.
forge-auction-cancelled-no-pallet = Лот снят с продажи. Освободите паллет, чтобы забрать предметы.
forge-auction-balance-claimed = {$amount} переведено на ваш счёт.
forge-auction-slot-bought = Слот куплен за {$price}. Теперь слотов: {$total}.

forge-auction-error-disabled = Аукцион закрыт.
forge-auction-error-need-terminal = Это делается у терминала аукциона.
forge-auction-error-price = Укажите цену от 1 до {$max}.
forge-auction-error-buyout = Цена выкупа должна быть больше стартовой и не больше {$max}.
forge-auction-error-duration = Выберите срок из списка.
forge-auction-error-no-items = Выберите хотя бы один предмет.
forge-auction-error-too-many-items = В одном лоте не больше {$max} предметов.
forge-auction-error-no-slots = Все {$max} слотов заняты.
forge-auction-error-item-gone = Часть выбранных предметов уже не лежит на паллетах.
forge-auction-error-fee = Не хватает денег на сбор ({$fee}).
forge-auction-error-store = Не удалось снять предметы с паллета.
forge-auction-error-lot-gone = Этот лот больше недоступен.
forge-auction-error-own-lot = Нельзя делать ставки на свой лот.
forge-auction-error-already-leading = Ваша ставка уже лидирует.
forge-auction-error-bid-low = Ставка должна быть не меньше {$min}.
forge-auction-error-bid-over-buyout = Ставка не может быть больше выкупа ({$buyout}) — просто выкупите лот.
forge-auction-error-funds = Не хватает денег: нужно {$price}.
forge-auction-error-no-bids = На лот нет ставок.
forge-auction-error-bid-changed = Пришла новая ставка: {$amount}. Проверьте и подтвердите снова.
forge-auction-error-has-bids = На лот уже есть ставки — снять нельзя, но можно продать сейчас.
forge-auction-error-no-pallet = Рядом с терминалом нет свободного грузового паллета.
forge-auction-error-deposit = Не удалось перевести деньги на счёт.
forge-auction-error-slots-max = Больше слотов купить нельзя.
forge-auction-error-slot-price = Цена слота изменилась: {$price}.

forge-auction-refund-account = Деньги вернулись на счёт.
forge-auction-refund-pending = Деньги ждут вас в аукционе («К получению»).
forge-auction-notify-outbid = Аукцион: вашу ставку {$amount} на «{$title}» перебили. {$where}
forge-auction-notify-bought-out = Аукцион: лот «{$title}» выкупили. Ваша ставка {$amount} возвращена. {$where}
forge-auction-notify-new-bid = Аукцион: новая ставка {$amount} на ваш лот «{$title}».
forge-auction-notify-sold = Аукцион: ваш лот «{$title}» купил(а) {$buyer}. На счёт зачислено {$amount}.
forge-auction-notify-sold-pending = Аукцион: ваш лот «{$title}» купил(а) {$buyer}. {$amount} ждёт вас в аукционе («К получению»).
forge-auction-notify-won = Аукцион: вы выиграли «{$title}» за {$price}. Заберите его у любого терминала аукциона до конца раунда.
forge-auction-notify-expired = Аукцион: ваш лот «{$title}» не получил ставок. Заберите его у любого терминала аукциона.

## Сущности

ent-ComputerForgeAuction = терминал аукциона
    .desc = Выставляет товары с ближайших грузовых паллет на торги всему сектору и выдаёт купленное.
ent-ComputerForgeAuctionStation = { ent-ComputerForgeAuction }
    .desc = { ent-ComputerForgeAuction.desc }
    .suffix = Станция, Неразрушимый
ent-ForgeAuctionComputerCircuitboard = плата терминала аукциона
    .desc = Печатная плата для терминала аукциона.
ent-AuctionCartridge = картридж аукциона
    .desc = Торги, ставки и управление лотами из любой точки сектора.
