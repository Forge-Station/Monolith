# Кнопка включения щита и её обратное состояние.
wf-shield-helm-disable = Отключить
wf-shield-helm-enable = Включить

# Подсказки концентрации защиты и выбора направления сектора на схеме.
wf-shield-helm-power-help =
    Усиливает защиту выбранного сектора
    за счёт ослабления щита в остальных направлениях.
wf-shield-helm-click-bearing =
    Нажмите на схему, чтобы выбрать
    направление защищаемого сектора.

# Заголовки панели и настройки защищаемого сектора.
wf-shield-generator-title = Генератор щита
wf-shield-helm-tab = ЩИТ
wf-shield-helm-heading = Управление щитом
wf-shield-helm-forward = { wf-cockpit-velocity-forward }
wf-shield-helm-aft = { wf-cockpit-velocity-aft }
wf-shield-helm-bearing = Направление
wf-shield-helm-arc = { wf-cockpit-shield-arc }
wf-shield-helm-arc-help = Ширина защищаемого сектора в градусах.
wf-shield-helm-concentration = Усиление: { $amount }%
wf-shield-helm-preset-fore = { wf-shield-helm-forward }
wf-shield-helm-preset-starboard = { wf-cockpit-camera-right }
wf-shield-helm-preset-aft = { wf-shield-helm-aft }
wf-shield-helm-preset-port = { wf-cockpit-camera-left }
wf-shield-helm-power-balanced = Равномерно
wf-shield-helm-power-half = 50%
wf-shield-helm-power-all = 100%

# Текущее состояние и распределение защиты; проценты силы не являются прочностью.
wf-shield-helm-health = Щит активен: { $health }%
wf-shield-helm-offline = Щит неактивен: { $health }%
wf-shield-helm-unavailable = Данные щита недоступны.
wf-shield-helm-result = Распределение защиты
wf-shield-helm-strength = Защита сектора: { $strength }%
wf-shield-helm-outside = Защита вне сектора: { $outside }%
wf-shield-helm-unprotected = Вне выбранного сектора защита отсутствует.
wf-shield-helm-current = Текущее состояние
wf-shield-helm-adjusting = Перенастройка
wf-shield-helm-adjusting-help = Щит перестраивается под заданные настройки.
wf-shield-helm-live = Настройки применены.
wf-shield-helm-reset = Сбросить настройки

# Автоматическое восстановление: время, причина ожидания и блокирующие состояния.
wf-shield-recovery-time = { $minutes }:{ $seconds }
wf-shield-recovery-ready = готов
wf-shield-recovery-recharging = зарядка
wf-shield-recovery-overloaded = перегрузка
wf-shield-recovery-both = зарядка и перегрузка
wf-shield-recovery-countdown = Восстановление через { $time }: { $reason }
wf-shield-recovery-no-power = Восстановление недоступно: нет питания.
wf-shield-recovery-lowered = Щит опущен вручную.
wf-shield-recovery-disabled = Генератор щита отключён.
wf-shield-recovery-ftl-locked = Щит заблокирован на время блюспейс-скачка.
wf-shield-recovery-stalled = Восстановление приостановлено.
wf-shield-recovery-help =
    Ожидаемое время до автоматического включения щита
    при неизменном питании и без новых повреждений.

# Окно характеристик генератора; скорости восстановления указаны в единицах в секунду.
wf-shield-stats-title = Характеристики щита
wf-shield-stats-generator = Генератор: { $name }
wf-shield-stats-capacity = Ёмкость щита: { $value }
wf-shield-stats-overload-limit = Порог перегрузки: { $value }
wf-shield-stats-online-repair = Восстановление активного щита: { $value }/с
wf-shield-stats-offline-repair = Восстановление неактивного щита: { $value }/с
wf-shield-stats-idle-power = Базовое энергопотребление: { $value } кВт
wf-shield-stats-max-power = Максимальное энергопотребление: { $value } кВт
wf-shield-stats-overload-lockout = Блокировка после перегрузки: { $value } с
wf-shield-stats-recovery-note =
    Время восстановления рассчитывается при неизменном питании
    и без новых повреждений щита.

# Характеристики при осмотре генератора до или после установки.
wf-shield-examine-capacity = Ёмкость щита: { $capacity }. Порог перегрузки: { $overload }.
wf-shield-examine-capacity-note = Доступная ёмкость ограничена энергопотреблением раньше порога перегрузки.
wf-shield-examine-recharge = Восстановление: { $online }/с при активном щите, { $offline }/с при неактивном.
wf-shield-examine-power = Энергопотребление: { $idle } кВт базовое, до { $maximum } кВт максимальное.
wf-shield-examine-overload = Блокировка после перегрузки: { $seconds } с.
