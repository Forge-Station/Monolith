# Управление доступом к кораблю: режимы, двери, коды и сообщения.
id-card-access-level-wf-ship-locked = Заблокированный корабль

ship-access-mode-button = ДОСТУП

ship-access-title = Доступ к кораблю

ship-access-owner = Владелец

ship-access-owner-none = Не зарегистрирован

ship-access-mode = Режим

ship-access-mode-private = Личный

ship-access-mode-faction = Фракционный

ship-access-mode-crew = Экипаж

ship-access-mode-company = Компания

ship-access-no-company =
    Вступите в компанию игроков и войдите в раунд этим персонажем, прежде
    чем выбирать доступ для компании.

ship-access-linked-company =
    Связанная компания: { $name } (выдано ID-карт: { $count }). Участники,
    играющие в этом раунде, открывают эти двери; выход из компании лишает
    доступа.

ship-access-mode-hint =
    Личный режим допускает владельца и разрешённые ID-карты. Режим экипажа
    также допускает выданные ID-карты текущих участников экипажа.
    Фракционный режим также учитывает доступ организации. Правила
    отдельных дверей имеют приоритет над этим режимом.

ship-access-no-crew =
    Присоединитесь к экипажу через «Набор экипажа» и войдите в раунд,
    прежде чем выбирать доступ для экипажа.

ship-access-mode-unavailable = Этот корабль не поддерживает выбранный режим доступа.

ship-access-linked-crew =
    Связанный экипаж: { $name } (выдано ID-карт: { $count }). Выход из
    экипажа или повторное появление убирает доступ экипажа; право владения
    и явно разрешённые ID-карты сохраняются.

ship-access-rule-crew-name = Экипаж

ship-access-rule-company-name = Компания

ship-access-rule-company-desc =
    Владелец и участники связанной компании, играющие в этом раунде,
    независимо от режима корабля и его блокировки.

ship-access-rule-crew-desc =
    Владелец и текущие участники связанного экипажа, независимо от режима
    корабля и его блокировки. Выход из экипажа или повторное появление
    убирает доступ экипажа. Перед выбором правила вступите в экипаж через
    «Набор экипажа».

ship-access-lock = Замок

ship-access-locked-check = Закрыт

ship-access-locked-yes = Закрыт

ship-access-locked-no = Открыт

ship-access-read-only = Изменять допуск на борт может только владелец корабля.

ship-access-allow-list = Разрешённые ID-карты

ship-access-allow-list-empty = Разрешённые ID-карты пока не добавлены.

ship-access-builder = Строитель

ship-access-remove = Удалить

ship-access-nearby = Рядом с консолью

ship-access-nearby-empty = Рядом с консолью никого нет.

ship-access-add = Добавить

ship-access-no-card = нет ID-карты

ship-access-no-record = нет записи

ship-access-held = в руке

ship-access-label-guest = Гость

ship-access-not-owner = Ваша ID-карта не подтверждает владение этим кораблём.

ship-access-added = ID-карте { $name } разрешён доступ на корабль.

ship-access-add-no-card = У этого персонажа нет ID-карты.

ship-access-add-no-record = У его ID-карты нет записи об экипаже, поэтому привязать к ней дверь нельзя.

ship-access-add-card-no-record = У этой ID-карты нет записи об экипаже, поэтому привязать к ней дверь нельзя.

ship-access-add-out-of-range = Персонаж должен подойти ближе к консоли.

ship-access-add-already = Этой ID-карте уже разрешён доступ на борт.

ship-access-allow-list-cleared = Список допуска очищен. Удалено: { $count }.

ship-access-door = Выбранная дверь

ship-access-door-none = Выберите дверь на схеме.

ship-access-door-name = Дверь

ship-access-door-rule = Правило доступа

ship-access-door-label = { $name } ({ $x }, { $y })

ship-access-doors-empty =
    Двери не обнаружены. Удалённые от консоли двери появятся после того,
    как вы побываете рядом с ними. Противопожарные шлюзы не отображаются.

ship-access-door-players = ID-карты для этой двери

ship-access-door-players-empty = Сначала добавьте ID-карты в список допуска.

ship-access-rule-default-name = Как на корабле

ship-access-rule-owner-only-name = Только владелец

ship-access-rule-players-name = Выбранные ID-карты

ship-access-rule-code-name = Код

ship-access-rule-players-or-code-name = ID-карты или код

ship-access-rule-public-name = Общий доступ

ship-access-rule-sealed-name = Заблокирована болтами

ship-access-rule-default-desc =
    Следует настройкам корабля. Пока он заблокирован, допускает владельца
    по документу на корабль или надетой ID-карте, разрешённые ID-карты, а
    также экипаж или организацию согласно выбранному режиму. На
    разблокированном корабле дверь сохраняет собственные требования
    доступа; владелец и разрешённые ID-карты также открывают её.

ship-access-rule-owner-only-desc =
    Независимо от блокировки корабля дверь открывает только владелец: по
    документу на корабль или надетой ID-карте игрока, на которого
    зарегистрирован корабль.

ship-access-rule-players-desc = Владелец и отмеченные ниже ID-карты.

ship-access-rule-code-desc = Владелец или любой, кто введёт код двери либо корабля на её клавиатуре.

ship-access-rule-players-or-code-desc = Владелец, отмеченные ниже ID-карты или ввод кода на клавиатуре.

ship-access-rule-public-desc =
    Дверь открывается для всех, даже на заблокированном корабле,
    независимо от требований её электроники.

ship-access-rule-sealed-desc =
    Дверь закрыта болтами для всех, включая владельца. Выберите другое
    правило, чтобы снять блокировку.

ship-access-all-doors = Все двери

ship-access-all-doors-apply = Применить ко всем

ship-access-all-doors-confirm = Подтвердить

ship-access-all-doors-hint =
    Назначает это правило всем дверям корабля. Противопожарные шлюзы не
    затрагиваются; шкафы и блокируемые кнопки всегда следуют настройкам
    корабля. { $desc }

ship-access-all-doors-set =
    { $count ->
        [0] Ни одна дверь не изменена.
        [one] Изменена { $count } дверь.
        [few] Изменены { $count } двери.
       *[many] Изменено { $count } дверей.
    }

ship-access-door-not-on-ship = Эта дверь не принадлежит кораблю.

ship-access-seal-pending = Дверь заблокируется болтами, когда закроется и получит питание.

ship-access-no-owner-key =
    У документа на корабль и вашей ID-карты нет записи об экипаже, поэтому
    привязать дверь к вам нельзя. Блокировка лишит вас доступа.

ship-access-ship-code = Код корабля

ship-access-door-code = Код двери

ship-access-code-none = Не задан

ship-access-code-masked = ****

ship-access-code-placeholder = 4 цифры

ship-access-code-set = ОК

ship-access-code-clear = Сбр.

ship-access-code-reveal = Код

ship-access-ship-code-hint = Открывает все двери корабля с кодовым доступом. Здесь его видите только вы.

ship-access-door-code-hint = Дверь без собственного кода принимает код корабля; дверь со своим кодом принимает оба.

ship-access-code-alert = Неверных попыток: { $misses }. Блокировок: { $locked }.

ship-access-keypad-verb = Ввести код

ship-access-keypad-title = Кодовая панель двери

ship-access-keypad-clear = С

ship-access-keypad-enter = ОК

ship-access-code-invalid = Код должен состоять ровно из 4 цифр.

ship-access-code-wrong = Неверный код.

ship-access-code-locked-out = Слишком много неверных попыток. Повторите позже.

ship-access-code-out-of-range = Подойдите ближе к двери.

ship-access-code-bolted = Дверь закрыта болтами.

ship-access-code-no-response = Код принят, но дверь не отвечает.

ship-access-code-not-closed = Дверь не закрыта.

ship-access-code-no-keypad = У этой двери нет кодовой панели.
