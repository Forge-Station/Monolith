# Выход из полноэкранной кабины.
wf-cockpit-exit = Выход

# Бортовой дисплей: вкладки навигации и состояния корабля.
wf-cockpit-mfd = БОРТОВОЙ ДИСПЛЕЙ
# Вкладка стратегической карты и управления блюспейс-переходом.
wf-cockpit-map-short = БСС
wf-cockpit-map = Блюспейс-скачок
wf-cockpit-nav-short = НАВ
wf-cockpit-nav = Навигация
wf-cockpit-ship-short = БОРТ
wf-cockpit-ship = Состояние корабля.

# Расположение и размеры бортового дисплея; подсказки кнопок.
wf-cockpit-swap = Обмен
wf-cockpit-swap-help =
    Поменять местами основной вид
    и бортовой дисплей.
wf-cockpit-expand = Шире
wf-cockpit-expand-help = Увеличить ширину бортового дисплея.
wf-cockpit-collapse = Уже
wf-cockpit-collapse-help = Вернуть обычную ширину бортового дисплея.
wf-cockpit-maximise = Макс.
wf-cockpit-maximise-help = Занять бортовым дисплеем место основного вида.
wf-cockpit-restore = Вернуть
wf-cockpit-restore-help =
    Вернуть основной вид
    и прежний размер бортового дисплея.

# Сводный индикатор состояния корпуса.
wf-cockpit-hull = КОРПУС

# Компактная панель управления щитом: заголовок, ширина сектора и концентрация защиты.
wf-cockpit-shields = УПРАВЛЕНИЕ ЩИТОМ
wf-cockpit-shield-arc = УГОЛ
wf-cockpit-shield-power = Усиление · { $amount }%
wf-cockpit-shield-page-short = { wf-shield-helm-tab }
wf-cockpit-shield-page = Настройки и состояние щита.

# Верхний индикатор координат центра масс корабля на карте.
wf-cockpit-coordinates = КООРДИНАТЫ
wf-cockpit-coordinates-x = X
wf-cockpit-coordinates-y = Y
wf-cockpit-coordinates-help =
    Положение центра масс корабля на карте.
    Те же координаты указаны на странице систем.

# Прибор запаса топлива и лампа малого запаса; общая составная подсказка.
wf-cockpit-fuel = ТОПЛИВО
wf-cockpit-fuel-low = МАЛО
wf-cockpit-fuel-sources = Данные о запасах получены от установленных источников топлива: { $sources }.
wf-cockpit-fuel-no-signal = Данные о топливе корабля недоступны.
wf-cockpit-fuel-no-sources = Ни один установленный источник топлива не сообщает о запасах.
wf-cockpit-fuel-incomplete = Данные о топливе недоступны для { $unknown } из { $sources } установленных источников.
wf-cockpit-fuel-help =
    Средний запас топлива установленных генераторов и реакторов,
    включая выключенные. Для ядерного топлива учитывается
    остаточная активность топливных стержней.
    Незакреплённые генераторы и запасное топливо не учитываются.
    Этот процент не показывает оставшееся время работы.
wf-cockpit-fuel-low-help =
    Индикатор малого запаса топлива горит красным
    при { $low }% и ниже, мигает при запасе ниже { $critical }%.
    Он не загорается, если данные о запасах
    получены не от всех установленных источников.

# Бортовая система предупреждения столкновений: четыре лампы и подсказки состояния.
wf-cockpit-tcas-label = БСПС
wf-cockpit-tcas-caution = ВНИМАНИЕ
wf-cockpit-tcas-warning = ОПАСНОСТЬ
wf-cockpit-tcas-ok = ОК
wf-cockpit-tcas-fault = СБОЙ
wf-cockpit-tcas-ok-detail = Курс на столкновение не обнаружен.
wf-cockpit-tcas-off-detail = Предупреждения о столкновении отключены.
wf-cockpit-tcas-unavailable-detail = Данные об угрозе столкновения недоступны.

# Компактные кнопки камер в кабине; подсказки используют общие тексты камер.
wf-cockpit-camera-helm = РУБКА
wf-cockpit-camera-front = { wf-cockpit-velocity-forward }
wf-cockpit-camera-rear = { wf-cockpit-velocity-aft }
wf-cockpit-camera-left = ЛЕВО
wf-cockpit-camera-right = ПРАВО
wf-cockpit-camera-external = ОБЗОР
wf-cockpit-camera-night = НВ

# Переключение режимов полёта и вооружения; подсказка режима «ОРУЖИЕ».
wf-cockpit-mode-flight = ПОЛЁТ
wf-cockpit-mode-guns = ОРУЖИЕ
wf-cockpit-mode-guns-help =
    Выберите оружие, сохранённые огневые группы
    и средства противодействия.
    Нажмите или удерживайте левую кнопку мыши
    над основным видом или навигационным радаром,
    чтобы стрелять из выбранного оружия.
    Выбранное оружие остаётся готовым к стрельбе
    и в режиме «ПОЛЁТ».
    Правая кнопка мыши перемещает вид.
# Заголовок панели полётных приборов.
wf-cockpit-instruments = БОРТОВЫЕ ПРИБОРЫ

# Заголовок панели связи и игрового чата.
wf-cockpit-comms = СВЯЗЬ

# Заголовок панели управления движением корабля.
wf-cockpit-flight = УПРАВЛЕНИЕ ПОЛЁТОМ

# Подписи шести индикаторов состояния внизу панели управления полётом.
wf-cockpit-status-autopilot = АВТОПИЛОТ
wf-cockpit-status-ftl = БСС
wf-cockpit-status-damp = СТАБИЛИЗАЦИЯ
wf-cockpit-status-park = ЯКОРЬ
wf-cockpit-status-dock = СТЫКОВКА
wf-cockpit-status-shield = ЩИТ

# Подсказки индикатора автопилота.
wf-cockpit-status-autopilot-active = Автопилот ведёт корабль к точке назначения.
wf-cockpit-status-autopilot-off = Автопилот не управляет кораблём.
wf-cockpit-status-autopilot-unavailable = Состояние автопилота недоступно.

# Подсказки индикатора БСС.
wf-cockpit-status-ftl-ready = БСС готов к работе.
wf-cockpit-status-ftl-starting = БСС заряжается для скачка.
wf-cockpit-status-ftl-travelling = Полёт через гиперпространство.
wf-cockpit-status-ftl-arriving = Выполняется выход из гиперпространства.
wf-cockpit-status-ftl-cooldown = БСС остывает.
wf-cockpit-status-ftl-unavailable = Состояние БСС недоступно.

# Подсказки индикатора инерциальной стабилизации.
wf-cockpit-status-damp-on = Инерциальная стабилизация включена.
wf-cockpit-status-damp-off = Инерциальная стабилизация отключена.
# Общая подсказка отсутствия данных для индикаторов стабилизации и якоря.
wf-cockpit-status-stabilizer-unavailable = Состояние стабилизации недоступно.

# Подсказки индикатора парковочного якоря.
wf-cockpit-status-park-on = Парковочный якорь включён.
wf-cockpit-status-park-off = Парковочный якорь отключён.

# Подсказки индикатора стыковки.
wf-cockpit-status-docked = Один или несколько стыковочных портов состыкованы.
wf-cockpit-status-undocked = Корабль не пристыкован.
wf-cockpit-status-dock-unavailable = Состояние стыковки недоступно.

# Подсказки индикатора состояния щита.
wf-cockpit-status-shield-online = Защитное поле активно.
wf-cockpit-status-shield-lowered = Щит отключен вручную.
wf-cockpit-status-shield-offline =
    Генератор щита включен;
    защитное поле не работает или восстанавливается.
wf-cockpit-status-shield-unavailable = Состояние щита недоступно.

# Прибор вектора скорости: название, направления относительно корабля и подсказка.
wf-cockpit-velocity = СКОРОСТЬ
wf-cockpit-velocity-forward = НОС
wf-cockpit-velocity-aft = КОРМА
wf-cockpit-velocity-port = Л
wf-cockpit-velocity-starboard = П
wf-cockpit-velocity-help =
    Движение корабля относительно носа:
    вперёд сверху, назад снизу,
    левый борт слева, правый справа.

    Стрелка показывает направление дрейфа
    с повышенной чувствительностью на малых скоростях.
    Она плавно достигает полной длины при 100 м/с
    без смены масштаба; индикатор показывает точную скорость.

    Точка в центре означает остановку.
    Прибор не следует за камерой.

wf-cockpit-dock-short = СТЫК
wf-cockpit-dock = Управление стыковкой.

wf-cockpit-access-short = ДОСТ
wf-cockpit-access = Управление доступом к кораблю.

wf-cockpit-systems-short = СИС
wf-cockpit-systems = Настройки систем корабля.

wf-cockpit-alarms-short = ГС
wf-cockpit-alarms = Громкая связь и тревоги.

wf-cockpit-dock-recenter = Центрировать
wf-cockpit-speed-limit = Ограничение скорости

wf-cockpit-gunnery = УПРАВЛЕНИЕ ОРУЖИЕМ

wf-cockpit-enter = Войти в кабину

wf-cockpit-seat-required = Пристегнитесь к сиденью на этом корабле, управляя его консолью.

wf-cockpit-title = FORGESPACE / КАБИНА
