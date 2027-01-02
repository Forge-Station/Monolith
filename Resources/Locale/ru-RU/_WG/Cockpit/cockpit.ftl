# Выход из полноэкранной кабины.
wg-cockpit-exit = Выход

# Бортовой дисплей: вкладки навигации и состояния корабля.
wg-cockpit-mfd = БОРТОВОЙ ДИСПЛЕЙ
# Вкладка стратегической карты и управления блюспейс-переходом.
wg-cockpit-map-short = БСС
wg-cockpit-map = Блюспейс-скачок
wg-cockpit-nav-short = НАВ
wg-cockpit-nav = Навигация
wg-cockpit-ship-short = БОРТ
wg-cockpit-ship = Состояние корабля.

# Расположение и размеры бортового дисплея; подсказки кнопок.
wg-cockpit-swap = Обмен
wg-cockpit-swap-help =
    Поменять местами основной вид
    и бортовой дисплей.
wg-cockpit-expand = Шире
wg-cockpit-expand-help = Увеличить ширину бортового дисплея.
wg-cockpit-collapse = Уже
wg-cockpit-collapse-help = Вернуть обычную ширину бортового дисплея.
wg-cockpit-maximise = Макс.
wg-cockpit-maximise-help = Занять бортовым дисплеем место основного вида.
wg-cockpit-restore = Вернуть
wg-cockpit-restore-help =
    Вернуть основной вид
    и прежний размер бортового дисплея.

# Сводный индикатор состояния корпуса.
wg-cockpit-hull = КОРПУС

# Компактная панель управления щитом: заголовок, ширина сектора и концентрация защиты.
wg-cockpit-shields = УПРАВЛЕНИЕ ЩИТОМ
wg-cockpit-shield-arc = УГОЛ
wg-cockpit-shield-power = Усиление · { $amount }%
wg-cockpit-shield-page-short = { wg-shield-helm-tab }
wg-cockpit-shield-page = Настройки и состояние щита.

# Верхний индикатор координат центра масс корабля на карте.
wg-cockpit-coordinates = КООРДИНАТЫ
wg-cockpit-coordinates-x = X
wg-cockpit-coordinates-y = Y
wg-cockpit-coordinates-help =
    Положение центра масс корабля на карте.
    Те же координаты указаны на странице систем.

# Прибор запаса топлива и лампа малого запаса; общая составная подсказка.
wg-cockpit-fuel = ТОПЛИВО
wg-cockpit-fuel-low = МАЛО
wg-cockpit-fuel-sources = Данные о запасах получены от установленных источников топлива: { $sources }.
wg-cockpit-fuel-no-signal = Данные о топливе корабля недоступны.
wg-cockpit-fuel-no-sources = Ни один установленный источник топлива не сообщает о запасах.
wg-cockpit-fuel-incomplete = Данные о топливе недоступны для { $unknown } из { $sources } установленных источников.
wg-cockpit-fuel-help =
    Средний запас топлива установленных генераторов и реакторов,
    включая выключенные. Для ядерного топлива учитывается
    остаточная активность топливных стержней.
    Незакреплённые генераторы и запасное топливо не учитываются.
    Этот процент не показывает оставшееся время работы.
wg-cockpit-fuel-low-help =
    Индикатор малого запаса топлива горит красным
    при { $low }% и ниже, мигает при запасе ниже { $critical }%.
    Он не загорается, если данные о запасах
    получены не от всех установленных источников.

# Бортовая система предупреждения столкновений: четыре лампы и подсказки состояния.
wg-cockpit-tcas-label = БСПС
wg-cockpit-tcas-caution = ВНИМАНИЕ
wg-cockpit-tcas-warning = ОПАСНОСТЬ
wg-cockpit-tcas-ok = ОК
wg-cockpit-tcas-fault = СБОЙ
wg-cockpit-tcas-ok-detail = Курс на столкновение не обнаружен.
wg-cockpit-tcas-off-detail = Предупреждения о столкновении отключены.
wg-cockpit-tcas-unavailable-detail = Данные об угрозе столкновения недоступны.

# Компактные кнопки камер в кабине; подсказки используют общие тексты камер.
wg-cockpit-camera-helm = РУБКА
wg-cockpit-camera-front = { wg-cockpit-velocity-forward }
wg-cockpit-camera-rear = { wg-cockpit-velocity-aft }
wg-cockpit-camera-left = ЛЕВО
wg-cockpit-camera-right = ПРАВО
wg-cockpit-camera-external = ОБЗОР
wg-cockpit-camera-night = НВ

# Переключение режимов полёта и вооружения; подсказка режима «ОРУЖИЕ».
wg-cockpit-mode-flight = ПОЛЁТ
wg-cockpit-mode-guns = ОРУЖИЕ
wg-cockpit-mode-guns-help =
    Выберите оружие, сохранённые огневые группы
    и средства противодействия.
    Нажмите или удерживайте левую кнопку мыши
    над основным видом или навигационным радаром,
    чтобы стрелять из выбранного оружия.
    Выбранное оружие остаётся готовым к стрельбе
    и в режиме «ПОЛЁТ».
    Правая кнопка мыши перемещает вид.
# Заголовок панели полётных приборов.
wg-cockpit-instruments = БОРТОВЫЕ ПРИБОРЫ

# Заголовок панели связи и игрового чата.
wg-cockpit-comms = СВЯЗЬ

# Заголовок панели управления движением корабля.
wg-cockpit-flight = УПРАВЛЕНИЕ ПОЛЁТОМ

# Подписи шести индикаторов состояния внизу панели управления полётом.
wg-cockpit-status-autopilot = АВТОПИЛОТ
wg-cockpit-status-ftl = БСС
wg-cockpit-status-damp = СТАБИЛИЗАЦИЯ
wg-cockpit-status-park = ЯКОРЬ
wg-cockpit-status-dock = СТЫКОВКА
wg-cockpit-status-shield = ЩИТ

# Подсказки индикатора автопилота.
wg-cockpit-status-autopilot-active = Автопилот ведёт корабль к точке назначения.
wg-cockpit-status-autopilot-off = Автопилот не управляет кораблём.
wg-cockpit-status-autopilot-unavailable = Состояние автопилота недоступно.

# Подсказки индикатора БСС.
wg-cockpit-status-ftl-ready = БСС готов к работе.
wg-cockpit-status-ftl-starting = БСС заряжается для скачка.
wg-cockpit-status-ftl-travelling = Полёт через гиперпространство.
wg-cockpit-status-ftl-arriving = Выполняется выход из гиперпространства.
wg-cockpit-status-ftl-cooldown = БСС остывает.
wg-cockpit-status-ftl-unavailable = Состояние БСС недоступно.

# Подсказки индикатора инерциальной стабилизации.
wg-cockpit-status-damp-on = Инерциальная стабилизация включена.
wg-cockpit-status-damp-off = Инерциальная стабилизация отключена.
# Общая подсказка отсутствия данных для индикаторов стабилизации и якоря.
wg-cockpit-status-stabilizer-unavailable = Состояние стабилизации недоступно.

# Подсказки индикатора парковочного якоря.
wg-cockpit-status-park-on = Парковочный якорь включён.
wg-cockpit-status-park-off = Парковочный якорь отключён.

# Подсказки индикатора стыковки.
wg-cockpit-status-docked = Один или несколько стыковочных портов состыкованы.
wg-cockpit-status-undocked = Корабль не пристыкован.
wg-cockpit-status-dock-unavailable = Состояние стыковки недоступно.

# Подсказки индикатора состояния щита.
wg-cockpit-status-shield-online = Защитное поле активно.
wg-cockpit-status-shield-lowered = Щит отключен вручную.
wg-cockpit-status-shield-offline =
    Генератор щита включен;
    защитное поле не работает или восстанавливается.
wg-cockpit-status-shield-unavailable = Состояние щита недоступно.

# Прибор вектора скорости: название, направления относительно корабля и подсказка.
wg-cockpit-velocity = СКОРОСТЬ
wg-cockpit-velocity-forward = НОС
wg-cockpit-velocity-aft = КОРМА
wg-cockpit-velocity-port = Л
wg-cockpit-velocity-starboard = П
wg-cockpit-velocity-help =
    Движение корабля относительно носа:
    вперёд сверху, назад снизу,
    левый борт слева, правый справа.

    Стрелка показывает направление дрейфа
    с повышенной чувствительностью на малых скоростях.
    Она плавно достигает полной длины при 100 м/с
    без смены масштаба; индикатор показывает точную скорость.

    Точка в центре означает остановку.
    Прибор не следует за камерой.

wg-cockpit-dock-short = СТЫК
wg-cockpit-dock = Управление стыковкой.

wg-cockpit-access-short = ДОСТ
wg-cockpit-access = Управление доступом к кораблю.

wg-cockpit-systems-short = СИС
wg-cockpit-systems = Настройки систем корабля.

wg-cockpit-alarms-short = ГС
wg-cockpit-alarms = Громкая связь и тревоги.

wg-cockpit-dock-recenter = Центрировать
wg-cockpit-speed-limit = Ограничение скорости

wg-cockpit-gunnery = УПРАВЛЕНИЕ ОРУЖИЕМ

wg-cockpit-enter = Войти в кабину

wg-cockpit-seat-required = Пристегнитесь к сиденью на этом корабле, управляя его консолью.

wg-cockpit-title = FORGESPACE / КАБИНА
