# Forge-Change: Russian translation of the Wolfgate NPC dialogue and encounter strings.
wg-vehiclecrew-desc = Создаёт, показывает и удаляет технику с экипажем из NPC.
wg-vehiclecrew-help = Использование: wg_vehiclecrew spawn <crew> [behaviour] [distance] | list | clear [group]
wg-vehiclecrew-unknown-sub = Неизвестная подкоманда {$sub}.
wg-vehiclecrew-no-entity = Чтобы создать технику рядом, нужно тело.
wg-vehiclecrew-unknown-crew = Неизвестный экипаж техники {$crew}.
wg-vehiclecrew-bad-behaviour = Неизвестное поведение {$behaviour}. Доступны Hold, Patrol, Hunt, Escort или Flee.
wg-vehiclecrew-bad-distance = Дистанция должна быть числом тайлов, 0 или больше.
wg-vehiclecrew-spawn-failed = Не удалось создать {$crew}, смотрите лог сервера.
wg-vehiclecrew-spawned = Создана техника {$vehicle}, группа экипажа {$group}.
wg-vehiclecrew-list-empty = Нет техники с экипажем из NPC.
wg-vehiclecrew-list-line = {$vehicle} ({$crew}), группа {$group}: {$behaviour}, в живых: {$alive}
wg-vehiclecrew-list-line-bailed = {$vehicle} ({$crew}), группа {$group}: покинута, в живых: {$alive}
wg-vehiclecrew-cleared = Удалено: {$count} {$count ->
    [one] машина
    [few] машины
   *[other] машин
}.
wg-vehiclecrew-hint-sub = spawn, list или clear
wg-vehiclecrew-hint-crew = экипаж техники
wg-vehiclecrew-hint-group = группа экипажа
wg-vehiclecrew-hint-behaviour = поведение
wg-vehiclecrew-hint-distance = тайлов от вас, по умолчанию 6

# The vehicle crew panel
wg-vehiclecrew-panel-title = Экипажи техники NPC
wg-vehiclecrew-panel-roster = Экипажи
wg-vehiclecrew-panel-search = Поиск экипажей
wg-vehiclecrew-panel-setup = Создание
wg-vehiclecrew-panel-pick = Выберите экипаж слева.
wg-vehiclecrew-panel-details = { $vehicle }, { $faction }. Мест: { $seats }, навык: { $skill }. Вступает в бой на { $range } тайлах.
wg-vehiclecrew-panel-unarmed = { $vehicle }, { $faction }. Мест: { $seats }. Без оружия: под обстрелом спасается бегством.
wg-vehiclecrew-panel-orders = Приказы
wg-vehiclecrew-panel-orders-default = Свои ({ $behaviour })
wg-vehiclecrew-panel-count = Сколько
wg-vehiclecrew-panel-distance = Тайлов от вас
wg-vehiclecrew-panel-spawn = Создать рядом
wg-vehiclecrew-panel-live = Активные экипажи
wg-vehiclecrew-panel-none = Пока нет.
wg-vehiclecrew-panel-clear-all = Удалить все
wg-vehiclecrew-panel-row = { $name } ({ $crew }): { $behaviour }, экипаж { $alive }/{ $total }, корпус { $integrity }%. { $location }
wg-vehiclecrew-panel-row-bailed = { $name } ({ $crew }): покинута, экипаж { $alive }/{ $total }. { $location }
wg-vehiclecrew-panel-order = Приказать
wg-vehiclecrew-panel-home = База здесь
wg-vehiclecrew-panel-home-tooltip = Назначить это место базой: здесь техника держит позицию, вокруг патрулирует и сюда отступает.
wg-vehiclecrew-panel-goto = Перейти
wg-vehiclecrew-panel-delete = Удалить
wg-vehiclecrew-panel-escort-tooltip = При эскорте следует за вами.
wg-vehiclecrew-panel-spawned = Создано: { $count }, { $crew }.
wg-vehiclecrew-panel-ordered = { $vehicle }: { $behaviour }.
wg-vehiclecrew-panel-homed = { $vehicle }: новая база назначена.
wg-vehiclecrew-panel-deleted = { $vehicle }: удалено вместе с экипажем.
wg-vehiclecrew-panel-bailed = { $vehicle }: экипаж покинул машину и приказов не принимает.
wg-vehiclecrew-panel-other-map = { $vehicle }: находится на другой карте.
wg-vehiclecrew-behaviour-hold = Держать позицию
wg-vehiclecrew-behaviour-patrol = Патруль
wg-vehiclecrew-behaviour-hunt = Охота
wg-vehiclecrew-behaviour-escort = Сопровождать меня
wg-vehiclecrew-behaviour-flee = Бегство
wg-vehiclecrew-behaviour-retreat = Отступление
wg-vehiclecrew-behaviour-bail = Покинута
