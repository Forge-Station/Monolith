# Консоль банковских ячеек: интерфейс и состояния.
safety-deposit-console-title = Банковские ячейки
safety-deposit-console-header = Управление защищёнными ячейками
safety-deposit-console-purchase-section = Купить ячейку
safety-deposit-console-bank-payment-note = Оплата с банковского счёта.
safety-deposit-console-purchase-small = Малая (2×2) - ${ $cost }
safety-deposit-console-purchase-medium = Средняя (2×4) - ${ $cost }
safety-deposit-console-purchase-large = Большая (2×6) - ${ $cost }
safety-deposit-console-deposit-section = Сдать ячейку
safety-deposit-console-box-in-slot = Ячейка { $id } в слоте
safety-deposit-console-no-box-in-slot = Слот пуст
safety-deposit-console-deposit-button = Сдать ячейку
safety-deposit-console-withdraw-button = Забрать
safety-deposit-console-reclaim-button = Восстановить
safety-deposit-console-owned-boxes = Ваши защищённые ячейки:
safety-deposit-console-no-boxes = У вас пока нет защищённых ячеек.
safety-deposit-console-box-id = ID ячейки: { $id }... - { $status }
safety-deposit-console-box-id-short = ID ячейки: { $id }...
safety-deposit-console-box-unnamed = Ячейка { $id }
safety-deposit-console-box-deposited = На хранении
safety-deposit-console-box-not-deposited = Не на хранении
safety-deposit-console-box-in-world = Выдана
safety-deposit-console-box-lost = Утеряна
safety-deposit-console-box-small = малая защищённая ячейка
safety-deposit-console-box-medium = средняя защищённая ячейка
safety-deposit-console-box-large = большая защищённая ячейка

# Подтверждение покупки.
safety-deposit-console-confirm-title = Подтверждение покупки
safety-deposit-console-confirm-text = Купить: { $box }, цена: ${ $cost }? Деньги будут сразу списаны с вашего банковского счёта.
safety-deposit-console-confirm-buy = Купить
safety-deposit-console-confirm-cancel = Отмена

# Слот консоли.
safety-deposit-box-boxSlot = Слот ячейки
safety-deposit-console-boxSlot = { safety-deposit-box-boxSlot }

# Уведомления и ошибки.
safety-deposit-console-error-invalid-box-size = Ошибка: неверный размер ячейки.
safety-deposit-console-error-no-character-data = Ошибка: не удалось загрузить данные персонажа.
safety-deposit-console-error-no-bank-account = Ошибка: банковский счёт не найден.
safety-deposit-console-error-insufficient-funds = Недостаточно средств. Требуется ${ $cost }, на вашем банковском счёте только ${ $bank }.
safety-deposit-console-error-transaction-failed = Не удалось провести платёж.
safety-deposit-console-error-database = Хранилище защищённых ячеек недоступно. Попробуйте позже.
safety-deposit-console-purchase-success = Защищённая ячейка куплена! ID ячейки: { $id }...
safety-deposit-console-error-no-box-in-slot = Вставьте защищённую ячейку.
safety-deposit-console-error-invalid-box = Недопустимая защищённая ячейка.
safety-deposit-console-error-not-owner = Эта ячейка вам не принадлежит.
safety-deposit-console-error-no-storage = Ошибка: у ячейки нет хранилища.
safety-deposit-console-deposit-success = Содержимое защищённой ячейки сохранено. Ячейка сдана на хранение.
safety-deposit-console-deposit-nested-refused = { $count ->
    [one] { $count } вложенный предмет нельзя хранить, он возвращён вам.
    [few] { $count } вложенных предмета нельзя хранить, они возвращены вам.
   *[other] { $count } вложенных предметов нельзя хранить, они возвращены вам.
}
safety-deposit-console-error-box-not-found = Ячейка не найдена.
safety-deposit-console-error-not-lost = Эта ячейка не утеряна, её нельзя восстановить.
safety-deposit-console-reclaim-success = Утерянная ячейка восстановлена! Выдана новая пустая ячейка.
safety-deposit-console-error-already-withdrawn = Ячейка уже выдана.
safety-deposit-console-withdraw-success = Защищённая ячейка получена.
safety-deposit-console-withdraw-refused = Защищённая ячейка получена. { $count ->
    [one] { $count } предмет больше нельзя в ней хранить, он оставлен у ваших ног.
    [few] { $count } предмета больше нельзя в ней хранить, они оставлены у ваших ног.
   *[other] { $count } предметов больше нельзя в ней хранить, они оставлены у ваших ног.
}

# Осмотр ячеек и предметов, побывавших на хранении.
safety-deposit-stored-examine = [color=gray]На этом предмете есть отметка о том, что он когда-то хранился в защищённой ячейке.[/color]
safety-deposit-box-examine-id = [color=cyan]ID ячейки:[/color] { $id }...
safety-deposit-box-examine-owner = [color=yellow]Владелец:[/color] { $owner }

# Список запрещённых к хранению предметов в руководстве.
safety-deposit-refused-component-idcard = ID-карты
safety-deposit-refused-component-currency = Валюта и LPC
safety-deposit-refused-component-store = Предметы со встроенным магазином
safety-deposit-refused-component-encryptionkey = Ключи шифрования
safety-deposit-refused-component-headset = Гарнитуры
safety-deposit-refused-component-implant = Импланты
safety-deposit-refused-component-implanter = Имплантеры
safety-deposit-refused-component-storage = Предметы с хранилищем (сумки, коробки, другие защищённые ячейки)
safety-deposit-refused-component-safetydepositbox = Защищённые ячейки
safety-deposit-refused-component-shipyardvoucher = Ваучеры верфи
safety-deposit-refused-component-secretstash = Тайники (плюшевые игрушки и подобные предметы)
safety-deposit-refused-component-overwatchconsole = Консоли наблюдения
safety-deposit-refused-component-ghostrolemobspawner = Источники гост-ролей (например, рации подкрепления)
safety-deposit-refused-component-doorremote = Пульты управления дверьми
safety-deposit-refused-component-solutioncontainermanager = Ёмкости с реагентами (мензурки, бутылки)
safety-deposit-refused-component-nukedisk = Диски ядерной аутентификации
safety-deposit-refused-component-contraband = Контрабанда (предметы, обмениваемые на FMC или DC, большая часть фракционной экипировки)
safety-deposit-refused-component-thiefundeterminedbackpack = Наборы вора
safety-deposit-refused-component-accessoverrider = Устройства переопределения доступа
safety-deposit-refused-component-pda = КПК
safety-deposit-refused-component-pill = Таблетки
safety-deposit-refused-component-machineboard = Платы машин
safety-deposit-refused-component-flatpack = Упаковки оборудования
safety-deposit-refused-tag-unstashable = Предметы с запретом хранения (некоторые виды оружия и добычи)
safety-deposit-refused-tag-safetydepositblacklist = { safety-deposit-refused-tag-unstashable }
