# Forge-Change: Russian translation of the Wolfgate NPC dialogue and encounter strings.
wf-vehiclecrew-desc = Создаёт, показывает и удаляет технику с экипажем из NPC.
wf-vehiclecrew-help = Использование: wf_vehiclecrew spawn <crew> [behaviour] [distance] | list | clear [group]
wf-vehiclecrew-unknown-sub = Неизвестная подкоманда {$sub}.
wf-vehiclecrew-no-entity = Чтобы создать технику рядом, нужно тело.
wf-vehiclecrew-unknown-crew = Неизвестный экипаж техники {$crew}.
wf-vehiclecrew-bad-behaviour = Неизвестное поведение {$behaviour}. Доступны Hold, Patrol, Hunt, Escort или Flee.
wf-vehiclecrew-bad-distance = Дистанция должна быть числом тайлов, 0 или больше.
wf-vehiclecrew-spawn-failed = Не удалось создать {$crew}, смотрите лог сервера.
wf-vehiclecrew-spawned = Создана техника {$vehicle}, группа экипажа {$group}.
wf-vehiclecrew-list-empty = Нет техники с экипажем из NPC.
wf-vehiclecrew-list-line = {$vehicle} ({$crew}), группа {$group}: {$behaviour}, в живых: {$alive}
wf-vehiclecrew-list-line-bailed = {$vehicle} ({$crew}), группа {$group}: покинута, в живых: {$alive}
wf-vehiclecrew-cleared = Удалено: {$count} {$count ->
    [one] машина
    [few] машины
   *[other] машин
}.
wf-vehiclecrew-hint-sub = spawn, list или clear
wf-vehiclecrew-hint-crew = экипаж техники
wf-vehiclecrew-hint-group = группа экипажа
wf-vehiclecrew-hint-behaviour = поведение
wf-vehiclecrew-hint-distance = тайлов от вас, по умолчанию 6

# The vehicle crew panel
wf-vehiclecrew-panel-title = Экипажи техники NPC
wf-vehiclecrew-panel-roster = Экипажи
wf-vehiclecrew-panel-search = Поиск экипажей
wf-vehiclecrew-panel-setup = Создание
wf-vehiclecrew-panel-pick = Выберите экипаж слева.
wf-vehiclecrew-panel-details = { $vehicle }, { $faction }. Мест: { $seats }, навык: { $skill }. Вступает в бой на { $range } тайлах.
wf-vehiclecrew-panel-unarmed = { $vehicle }, { $faction }. Мест: { $seats }. Без оружия: под обстрелом спасается бегством.
wf-vehiclecrew-panel-orders = Приказы
wf-vehiclecrew-panel-orders-default = Свои ({ $behaviour })
wf-vehiclecrew-panel-count = Сколько
wf-vehiclecrew-panel-distance = Тайлов от вас
wf-vehiclecrew-panel-spawn = Создать рядом
wf-vehiclecrew-panel-live = Активные экипажи
wf-vehiclecrew-panel-none = Пока нет.
wf-vehiclecrew-panel-clear-all = Удалить все
wf-vehiclecrew-panel-row = { $name } ({ $crew }): { $behaviour }, экипаж { $alive }/{ $total }, корпус { $integrity }%. { $location }
wf-vehiclecrew-panel-row-bailed = { $name } ({ $crew }): покинута, экипаж { $alive }/{ $total }. { $location }
wf-vehiclecrew-panel-order = Приказать
wf-vehiclecrew-panel-home = База здесь
wf-vehiclecrew-panel-home-tooltip = Назначить это место базой: здесь техника держит позицию, вокруг патрулирует и сюда отступает.
wf-vehiclecrew-panel-goto = Перейти
wf-vehiclecrew-panel-delete = Удалить
wf-vehiclecrew-panel-escort-tooltip = При эскорте следует за вами.
wf-vehiclecrew-panel-spawned = Создано: { $count }, { $crew }.
wf-vehiclecrew-panel-ordered = { $vehicle }: { $behaviour }.
wf-vehiclecrew-panel-homed = { $vehicle }: новая база назначена.
wf-vehiclecrew-panel-deleted = { $vehicle }: удалено вместе с экипажем.
wf-vehiclecrew-panel-bailed = { $vehicle }: экипаж покинул машину и приказов не принимает.
wf-vehiclecrew-panel-other-map = { $vehicle }: находится на другой карте.
wf-vehiclecrew-behaviour-hold = Держать позицию
wf-vehiclecrew-behaviour-patrol = Патруль
wf-vehiclecrew-behaviour-hunt = Охота
wf-vehiclecrew-behaviour-escort = Сопровождать меня
wf-vehiclecrew-behaviour-flee = Бегство
wf-vehiclecrew-behaviour-retreat = Отступление
wf-vehiclecrew-behaviour-bail = Покинута
