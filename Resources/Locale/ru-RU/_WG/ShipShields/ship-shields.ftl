# Кнопка включения щита и её обратное состояние.
wg-shield-helm-disable = Отключить
wg-shield-helm-enable = Включить

# Подсказки концентрации защиты и выбора направления сектора на схеме.
wg-shield-helm-power-help =
    Усиливает защиту выбранного сектора
    за счёт ослабления щита в остальных направлениях.
wg-shield-helm-click-bearing =
    Нажмите на схему, чтобы выбрать
    направление защищаемого сектора.

# Заголовки панели и настройки защищаемого сектора.
wg-shield-generator-title = Генератор щита
wg-shield-helm-tab = ЩИТ
wg-shield-helm-heading = Управление щитом
wg-shield-helm-forward = { wg-cockpit-velocity-forward }
wg-shield-helm-aft = { wg-cockpit-velocity-aft }
wg-shield-helm-bearing = Направление
wg-shield-helm-arc = { wg-cockpit-shield-arc }
wg-shield-helm-arc-help = Ширина защищаемого сектора в градусах.
wg-shield-helm-concentration = Усиление: { $amount }%
wg-shield-helm-preset-fore = { wg-shield-helm-forward }
wg-shield-helm-preset-starboard = { wg-cockpit-camera-right }
wg-shield-helm-preset-aft = { wg-shield-helm-aft }
wg-shield-helm-preset-port = { wg-cockpit-camera-left }
wg-shield-helm-power-balanced = Равномерно
wg-shield-helm-power-half = 50%
wg-shield-helm-power-all = 100%

# Текущее состояние и распределение защиты; проценты силы не являются прочностью.
wg-shield-helm-health = Щит активен: { $health }%
wg-shield-helm-offline = Щит неактивен: { $health }%
wg-shield-helm-unavailable = Данные щита недоступны.
wg-shield-helm-result = Распределение защиты
wg-shield-helm-strength = Защита сектора: { $strength }%
wg-shield-helm-outside = Защита вне сектора: { $outside }%
wg-shield-helm-unprotected = Вне выбранного сектора защита отсутствует.
wg-shield-helm-current = Текущее состояние
wg-shield-helm-adjusting = Перенастройка
wg-shield-helm-adjusting-help = Щит перестраивается под заданные настройки.
wg-shield-helm-live = Настройки применены.
wg-shield-helm-reset = Сбросить настройки

# Автоматическое восстановление: время, причина ожидания и блокирующие состояния.
wg-shield-recovery-time = { $minutes }:{ $seconds }
wg-shield-recovery-ready = готов
wg-shield-recovery-recharging = зарядка
wg-shield-recovery-overloaded = перегрузка
wg-shield-recovery-both = зарядка и перегрузка
wg-shield-recovery-countdown = Восстановление через { $time }: { $reason }
wg-shield-recovery-no-power = Восстановление недоступно: нет питания.
wg-shield-recovery-lowered = Щит опущен вручную.
wg-shield-recovery-disabled = Генератор щита отключён.
wg-shield-recovery-ftl-locked = Щит заблокирован на время блюспейс-скачка.
wg-shield-recovery-stalled = Восстановление приостановлено.
wg-shield-recovery-help =
    Ожидаемое время до автоматического включения щита
    при неизменном питании и без новых повреждений.

# Окно характеристик генератора; скорости восстановления указаны в единицах в секунду.
wg-shield-stats-title = Характеристики щита
wg-shield-stats-generator = Генератор: { $name }
wg-shield-stats-capacity = Ёмкость щита: { $value }
wg-shield-stats-overload-limit = Порог перегрузки: { $value }
wg-shield-stats-online-repair = Восстановление активного щита: { $value }/с
wg-shield-stats-offline-repair = Восстановление неактивного щита: { $value }/с
wg-shield-stats-idle-power = Базовое энергопотребление: { $value } кВт
wg-shield-stats-max-power = Максимальное энергопотребление: { $value } кВт
wg-shield-stats-overload-lockout = Блокировка после перегрузки: { $value } с
wg-shield-stats-recovery-note =
    Время восстановления рассчитывается при неизменном питании
    и без новых повреждений щита.

# Характеристики при осмотре генератора до или после установки.
wg-shield-examine-capacity = Ёмкость щита: { $capacity }. Порог перегрузки: { $overload }.
wg-shield-examine-capacity-note = Доступная ёмкость ограничена энергопотреблением раньше порога перегрузки.
wg-shield-examine-recharge = Восстановление: { $online }/с при активном щите, { $offline }/с при неактивном.
wg-shield-examine-power = Энергопотребление: { $idle } кВт базовое, до { $maximum } кВт максимальное.
wg-shield-examine-overload = Блокировка после перегрузки: { $seconds } с.
