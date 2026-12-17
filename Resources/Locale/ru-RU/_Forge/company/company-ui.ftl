## Company management window: overview, diplomacy map, journal

company-ui-confirm = Точно? { $action }
company-ui-open = Открыть
company-ui-online = в сети
company-ui-offline = не в сети

company-ui-tab-people-count = Люди ({ $online }/{ $total })
company-ui-tab-relations-wars = Связи (войн: { $count })
company-ui-tab-jobs-count = Заказы ({ $count })

company-ui-war-banner-title = ВОЙНА
company-ui-war-banner = Против: { $enemies }. { $frozen }

## Overview

company-ui-hero-line = Лидер: { $leader } · Ваш доступ: { $tier }
company-ui-stat-treasury = Казна
company-ui-stat-spendable = Можно тратить
company-ui-stat-members = В сети / всего
company-ui-stat-members-value = { $online } / { $total }
company-ui-stat-wars = Войны
company-ui-stat-allies = Союзы
company-ui-stat-archive = Архив исследований

company-ui-attention = Требует внимания
company-ui-attn-none = Ничего не ждёт вашего ответа.
company-ui-attn-invite = Приглашение в { $company }
company-ui-attn-alliance = { $other } предлагает союз
company-ui-attn-peace = { $other } предлагает мир без выкупа
company-ui-attn-ransom = { $other } требует выкуп { $amount } за мир
company-ui-attn-job-review = { $taker } сдал ваш заказ — нужно проверить
company-ui-attn-job-reward = Заказ принят — заберите награду на доске заданий
company-ui-attn-contract = Активный контракт «{ $title }»: привезти { $count } шт.

company-ui-recent = Последние события
company-ui-recent-all = Весь журнал ({ $count })
company-ui-recruiting-note = Пока набор открыт, вступить может любой без приглашения.
company-ui-amount-all = Всё
company-ui-withdraw-war = Во время войны снимать деньги из казны нельзя.

## Journal

company-ui-log-filter = { $name } ({ $count })
company-ui-log-cat-all = Все
company-ui-log-cat-money = Деньги
company-ui-log-cat-people = Люди
company-ui-log-cat-diplomacy = Дипломатия
company-ui-log-cat-roles = Управление
company-ui-log-cat-work = Работа
company-ui-log-search = Поиск по журналу
company-ui-log-nothing = Под фильтр ничего не подходит.

company-log-type-joined = Вступление
company-log-type-left = Уход
company-log-type-kicked = Исключение
company-log-type-invited = Приглашение
company-log-type-wardeclared = Война
company-log-type-alliancedeclared = Союз
company-log-type-relationcleared = Дипломатия
company-log-type-bankdeposit = Пополнение казны
company-log-type-bankwithdraw = Снятие из казны
company-log-type-rolecreated = Новая роль
company-log-type-roleupdated = Роль изменена
company-log-type-roledeleted = Роль удалена
company-log-type-roleassigned = Назначение роли
company-log-type-bulletinupdated = Объявление
company-log-type-ownerchanged = Смена лидера
company-log-type-treasuryspent = Траты казны
company-log-type-projectunlocked = Цель достигнута
company-log-type-contractposted = Заказы и контракты
company-log-type-contractcompleted = Работа выполнена

company-log-msg-deposit = В казну внесено { $amount }
company-log-msg-withdraw = Из казны снято { $amount }
company-log-msg-bulletin = Обновлено объявление компании
company-log-msg-recruiting-open = Свободный набор открыт
company-log-msg-recruiting-closed = Свободный набор закрыт
company-log-msg-role-created = Создана роль «{ $role }»
company-log-msg-role-updated = Изменена роль «{ $role }»
company-log-msg-role-deleted = Удалена роль «{ $role }»
company-log-msg-role-assigned = { $name } получает роль «{ $role }»
company-log-msg-kicked = Исключён: { $name }
company-log-msg-left = { $name } покидает компанию
company-log-msg-joined = { $name } вступает в компанию
company-log-msg-invited = Отправлено приглашение: { $name }
company-log-msg-owner = { $name } становится лидером
company-log-msg-owner-lost = { $name } больше не лидер
company-log-msg-war-joined = Вступили в войну против { $enemy } после нападения на { $victim }
company-log-msg-war = Объявлена война: { $other }
company-log-msg-alliance = Заключён союз: { $other }
company-log-msg-cleared = Отношения с { $other } сброшены до нейтралитета
company-log-msg-alliance-offered = Предложен союз: { $other }
company-log-msg-alliance-withdrawn = Отозвано предложение союза: { $other }
company-log-msg-alliance-declined = Отклонено предложение союза от { $other }
company-log-msg-peace-declined = Отклонены условия мира от { $other }
company-log-msg-peace-offered = Предложен мир без выкупа: { $other }
company-log-msg-ransom-set = Назначен выкуп { $percent }% для { $other }
company-log-msg-ransom-paid = Выплачен выкуп { $amount } ({ $percent }%) компании { $other }
company-log-msg-ransom-received = Получен выкуп { $amount }
company-log-msg-ordered = Заказано снабжение «{ $item }» за { $amount }
company-log-msg-ship = Куплен ваучер корабля «{ $item }» за { $amount }
company-log-msg-unlocked = Достигнута цель «{ $item }» за { $amount }
company-log-msg-contract-funded = Профинансирован контракт «{ $item }» на { $amount }
company-log-msg-contract-market = Взят рыночный контракт «{ $item }»
company-log-msg-contract-done = Контракт «{ $item }» выполнен: исполнителю { $member }, в казну { $treasury }
company-log-msg-job-credits = Выставлен заказ на { $amount }: { $text }
company-log-msg-job-items = Выставлен заказ за { $item } ×{ $count }: { $text }
company-log-msg-job-accepted = Взят заказ от { $other }
company-log-msg-job-abandoned = Брошен взятый заказ
company-log-msg-job-cancelled = Снят свой заказ
company-log-msg-job-reported = Заказ сдан на проверку
company-log-msg-job-confirmed = Подтверждено выполнение заказа для { $other }
company-log-msg-job-rejected = Отчёт по заказу отклонён
company-log-msg-job-finished = Награда за заказ от { $other } получена

## Relations and diplomacy map

company-ui-relations-list = Список
company-ui-relations-map = Карта
company-ui-relations-search = Поиск компании
company-ui-map-legend-war = война
company-ui-map-legend-alliance = союз
company-ui-map-legend-pending = предложение союза
company-ui-map-legend-others = чужие войны и союзы
company-ui-map-hint = Наведите — связи, нажмите — открыть справа
company-ui-map-ring-inner = важны для нас
company-ui-map-ring-outer = нейтральные
company-ui-map-card-stance = К нам: { $stance }
company-ui-map-card-members = Участников: { $count }
company-ui-map-card-wars = Воюет с: { $list }
company-ui-map-card-no-wars = Ни с кем не воюет
company-ui-map-card-allies = Союзники: { $list }
company-ui-map-card-no-allies = Союзников нет
company-ui-map-card-more = { $list } и ещё { $count }
company-ui-map-card-click = Нажмите, чтобы открыть
company-ui-help-show = Как это работает ▸
company-ui-help-hide = Скрыть пояснения ▾
company-ui-dossier-show = Показать досье ▸
company-ui-dossier-hide = Скрыть досье ▾

## People and roles

company-ui-roster-search = Поиск по имени или роли
company-ui-role-title = { $name } — { $tier } · { $count } чел.{ $default }
company-ui-role-default = {" "}· по умолчанию

company-ui-perm-desc-editbulletin = Менять текст объявления компании.
company-ui-perm-desc-invite = Приглашать игроков в компанию.
company-ui-perm-desc-kick = Исключать участников (кроме лидера).
company-ui-perm-desc-manageroles = Создавать, менять и удалять роли.
company-ui-perm-desc-assignaccess = Назначать участникам роли.
company-ui-perm-desc-bankdeposit = Вносить личные деньги в казну.
company-ui-perm-desc-bankwithdraw = Снимать деньги из казны на личный счёт.
company-ui-perm-desc-declarewar = Объявлять войну, предлагать и принимать мир.
company-ui-perm-desc-declarealliance = Предлагать, принимать и разрывать союзы.
company-ui-perm-desc-viewlogs = Видеть журнал компании.
company-ui-perm-desc-configuredoors = Настраивать доступ к шлюзам компании.
company-ui-perm-desc-warehouse = Пользоваться складом компании.
company-ui-perm-desc-ordersupplies = Заказывать снабжение за счёт казны.
company-ui-perm-desc-orderships = Покупать ваучеры кораблей за счёт казны.
company-ui-perm-desc-fundprojects = Оплачивать цели компании из казны.
company-ui-perm-desc-postcontracts = Выставлять заказы и брать контракты.
company-ui-perm-desc-vault = Класть и забирать вещи из сейфа компании.

## Development tab
company-ui-dev-section-count = { $title } ({ $owned }/{ $total })
company-ui-dev-spendable = Можно потратить
company-ui-dev-archive = Архив исследований
company-ui-dev-research-open = Исследований открыто
company-ui-dev-goals-owned = Целей куплено
company-ui-dev-next-research = Следующее исследование: { $name }
company-ui-dev-next-goal = Ближайшая цель: { $name }
company-ui-dev-left = Осталось { $amount }
company-ui-dev-ready = Хватает — можно открывать
company-ui-dev-track-hint = Архив растёт сам: 10% стоимости каждой изученной технологии. Наведите на этап, чтобы увидеть бонус.
company-ui-dev-discounted = Цена уже со скидкой

## Jobs tab
company-ui-jobs-all = Все ({ $count })
company-ui-jobs-others = Чужие ({ $count })
company-ui-jobs-ours = Наши ({ $count })
company-ui-jobs-sort-reward = Дороже выше
company-ui-jobs-sort-board = По порядку
company-ui-jobs-post-show = + Новый заказ
company-ui-jobs-post-hide = Скрыть форму
company-ui-jobs-filter-empty = Здесь пока пусто.
company-ui-jobs-pay-credits = Оплата кредитами
company-ui-jobs-pay-item = Оплата вещью
company-ui-jobs-in-hand = В руке: { $item }
company-ui-jobs-hand-empty = Рука пуста — возьмите вещь в активную руку
company-ui-jobs-item-note = Отдаётся то, что в активной руке. Сумки, люди и сейф не подходят.
company-ui-jobs-amount-free = Свободно в казне: { $amount }
company-ui-jobs-amount-split = Исполнителю { $pay }, в казну его компании { $treasury }
company-ui-jobs-reward-credits = { $amount } кр.
company-ui-jobs-ours-tip = Это заказ вашей компании.
company-ui-job-stage-0 = Выставлен
company-ui-job-stage-1 = Взят
company-ui-job-stage-2 = Сдан
company-ui-job-stage-3 = Подтверждён

## Fundraiser and job reliability
company-ui-fund-summary = Сбор на цель: { $name }
company-ui-fund-start = Начать сбор
company-ui-fund-start-tip = Участники скидываются на эту цель со своих личных счетов. Как только сумма набрана, цель покупается сама.
company-ui-fund-start-busy = Сбор уже идёт на другую цель. Одновременно идёт только один сбор.
company-ui-fund-title = Идёт сбор на эту цель
company-ui-fund-progress = Собрано { $pool } из { $cost }, осталось { $left }
company-ui-fund-empty = Пока никто не скинулся. Будьте первым.
company-ui-fund-more = и ещё { $count }
company-ui-fund-amount = Сколько внести (на счёте { $personal })
company-ui-fund-rest = Остаток
company-ui-fund-pledge = Скинуться
company-ui-fund-finish = Докупить из казны ({ $amount })
company-ui-fund-finish-tip = Собранное идёт в оплату первым, казна доплачивает остаток. Во время войны действует заморозка казны.
company-ui-fund-cancel = Отменить сбор
company-ui-fund-cancel-tip = Собранные деньги уйдут в казну компании, а не обратно участникам.
company-ui-jobs-our-record = Наша надёжность: { $record }
company-ui-jobs-taker-record = Надёжность исполнителя: { $record }
company-ui-jobs-record = { $percent }% · выполнено { $done }, сорвано { $failed }
company-ui-jobs-record-none = пока нет истории
company-ui-jobs-record-tip = Сколько взятых заказов компания довела до конца и сколько сорвала: бросила или не успела в срок.
company-ui-jobs-deadline = До срока: { $time }
company-ui-jobs-deadline-tip = Если не сообщить о выполнении до срока, заказ вернётся на доску и засчитается как сорванный.
company-ui-map-card-record = Заказы: { $record }

## Lobby company tab (character editor)
company-ui-lobby-catalog = Каталог
company-ui-lobby-search = Поиск компании
company-ui-lobby-map-hint = Наведите — связи, нажмите — открыть карточку
company-ui-lobby-profile-company = Компания персонажа: { $company }
company-ui-lobby-profile-none = Персонаж без компании
company-ui-lobby-row-sub = { $status } · { $count } чел.
company-ui-lobby-status-none = Вольный наёмник
company-ui-lobby-status-member = Вы в составе
company-ui-lobby-status-open = Можно вступить
company-ui-lobby-status-invite = Только по приглашению
company-ui-lobby-at-war = Сейчас воюет
company-ui-lobby-yours = Компания этого персонажа
company-ui-lobby-members = { $count } чел. в составе
company-ui-lobby-recruiting-open = Набор открыт
company-ui-lobby-recruiting-closed = Набор закрыт
company-ui-lobby-pick = Выбрать для персонажа
company-ui-lobby-pick-none = Остаться без компании
company-ui-lobby-pick-tip = Персонаж будет числиться в этой компании, когда зайдёт в раунд.
company-ui-lobby-leave = Выйти из компании
company-ui-lobby-leave-tip = Персонаж больше не будет числиться в компании.
company-ui-lobby-none-description = Без компании персонаж сам себе хозяин: ни казны, ни приказов, ни чужих войн.
company-ui-lobby-word = Слово компании
company-ui-lobby-word-empty = Лидер ещё ничего не написал. Здесь можно рассказать, кого вы ищете и чем живёт компания.
company-ui-lobby-word-edit = Изменить текст
company-ui-lobby-word-limit = До { $max } символов. Текст увидят все игроки в каталоге.
company-ui-lobby-save = Сохранить
company-ui-lobby-cancel = Отмена
company-ui-lobby-diplomacy = Дипломатия
company-ui-lobby-wars = Воюет с:
company-ui-lobby-allies = Союзники:
company-ui-lobby-open-company = Открыть карточку компании
company-ui-lobby-about = О компании
company-ui-lobby-manage = Управление
company-ui-lobby-manage-note = Действует от лица выбранного персонажа ({ $character }). В составе { $count } из { $max }.
company-ui-lobby-recruit-open = Открыть набор
company-ui-lobby-recruit-close = Закрыть набор
company-ui-lobby-recruit-tip = Пока набор открыт, вступить может любой без приглашения.
company-ui-lobby-invite-hint = Ник игрока
company-ui-lobby-invite-send = Пригласить
company-ui-lobby-no-outgoing = Отправленных приглашений нет.
company-ui-lobby-outgoing = Приглашён: { $name }
company-ui-lobby-invite-cancel = Отозвать
company-ui-lobby-invite-title = Приглашение в { $company }
company-ui-lobby-invite-body = Пригласил { $from }. Принять сможет выбранный персонаж: { $character }.
company-ui-lobby-accept = Принять
company-ui-lobby-decline = Отклонить
company-ui-lobby-war-tag = война
company-ui-lobby-yours-tag = ваша
company-ui-lobby-hint-yours = Персонаж числится в этой компании.
company-ui-lobby-hint-open = Можно выбрать для этого персонажа.
company-ui-lobby-hint-closed = Вступить можно только по приглашению.

## Lobby: my company, roster and roles
company-ui-lobby-mine = Моя компания: { $company }
company-ui-lobby-open-mine = Управление составом и должностями
company-ui-lobby-self = { $character }
company-ui-lobby-self-role = Должность: { $role } · доступ { $tier } · в составе { $count } из { $max }
company-ui-lobby-self-rights = Ваши права: { $list }
company-ui-lobby-self-no-rights = Особых прав у вашей должности нет.
company-ui-lobby-leader = Лидер
company-ui-lobby-recruiting = Набор и приглашения
company-ui-lobby-roster = Состав ({ $count })
company-ui-lobby-member-sub = { $player } · { $role }
company-ui-lobby-online = В сети
company-ui-lobby-offline = Не в сети
company-ui-lobby-kick = Исключить
company-ui-lobby-confirm = Точно?
company-ui-lobby-roles = Должности ({ $count })
company-ui-lobby-roles-readonly = Менять должности может лидер или тот, у кого есть право управлять должностями.
company-ui-lobby-role-new = Новая должность
company-ui-lobby-role-edit = Изменить
company-ui-lobby-role-delete = Удалить
company-ui-lobby-role-default = по умолчанию
company-ui-lobby-role-holders = { $count } чел.
company-ui-lobby-role-member = Участник
company-ui-lobby-role-creating = Новая должность
company-ui-lobby-role-editing = Правка должности
company-ui-lobby-role-name = Название должности
company-ui-lobby-role-tier = Доступ:
company-ui-lobby-role-grant-note = Выдать можно только те права и тот доступ, что есть у вас самих.
