wf-execution-verb-text = Добить
wf-execution-verb-message = Завершить жизнь выбранного тела

# All the below localisation strings have access to the following variables
# target (the person being executed)
# attacker (the person executing the target)
# item (the item being used to execute the target)
wf-execution-popup-gun-initial-internal = Вы приставляете дуло { GENITIVE($item) } к своей голове.
wf-execution-popup-gun-initial-external = { CAPITALIZE(THE($attacker)) } приставляет дуло { GENITIVE($item) } к голове { GENITIVE($target) }.
wf-execution-popup-gun-complete-internal = Вы нажимаете на спусковой крючок { GENITIVE($item) }!
wf-execution-popup-gun-complete-external = { CAPITALIZE(THE($attacker)) } нажимает на спусковой крючок { GENITIVE($item) }!
wf-execution-popup-gun-clumsy-internal = Вы промахиваетесь мимо головы и вышибаете себе мозги! Упс.
wf-execution-popup-gun-clumsy-external = { CAPITALIZE(THE($attacker)) } промахивается мимо головы и сносит себе полчерепа! Упс.
wf-execution-popup-gun-empty = { CAPITALIZE(THE($item)) } издаёт сухой щелчок.

wf-execution-popup-melee-initial-internal = Вы готовитесь перерезать себе горло { INSTRUMENTAL($item) }.
wf-execution-popup-melee-initial-external = { CAPITALIZE(THE($attacker)) } замахивается { INSTRUMENTAL($item) }, готовясь добить { ACCUSATIVE($target) }.
wf-execution-popup-melee-complete-internal = Вы перерезаете себе горло { INSTRUMENTAL($item) }!
wf-execution-popup-melee-complete-external = { CAPITALIZE(THE($attacker)) } перерезает горло { DATIVE($target) } { INSTRUMENTAL($item) }!

wf-execution-popup-self-suicide-disabled = Самоубийство отключено.
wf-execution-popup-target-alive = Цель всё ещё в сознании или сопротивляется.
wf-execution-popup-target-not-crit = Цель должна быть в критическом состоянии или без сознания.
wf-execution-popup-no-item = У вас в руках нет подходящего оружия.
wf-execution-popup-invalid-item = { CAPITALIZE($item) } не подходит для добивания.

wf-execution-window-title = Завершить текущую сессию
wf-execution-window-confirm-self = Оборвать жизнь этого тела с помощью { INSTRUMENTAL($item) }? Вы не сможете вернуться в это тело.
wf-execution-window-confirm-other = Убить { ACCUSATIVE($target) } с помощью { INSTRUMENTAL($item) }? Это действие необратимо.
wf-execution-window-confirm-button = Подтвердить
wf-execution-window-cancel-button = Отмена
