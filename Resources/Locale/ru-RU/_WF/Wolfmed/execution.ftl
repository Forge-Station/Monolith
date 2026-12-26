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

wolfmed-execution-ballistic-weak = Голова { $victim } дёргается назад, из раны толчками бьёт кровь!
wolfmed-execution-ballistic-weak-machine = Голова { $victim } дёргается назад, из пробоины течёт жидкость!
wolfmed-execution-ballistic-medium = Затылок { $victim } разрывает выстрелом!
wolfmed-execution-ballistic-heavy = Голова { $victim } разлетается на куски!
wolfmed-execution-energy-weak = В голове { $victim } прожжена дымящаяся дыра!
wolfmed-execution-energy-medium = Голова { $victim } прожжена насквозь и почернела!
wolfmed-execution-energy-heavy = Голова { $victim } сгорает в пепел!
wolfmed-execution-energy-heavy-machine = Голова { $victim } расплавляется в шлак!
wolfmed-execution-blade-weak = Горло { $victim } раскрывается, толчками бьёт кровь!
wolfmed-execution-blade-weak-machine = Шея { $victim } рассечена, из неё течёт жидкость!
wolfmed-execution-blade-medium = Горло { $victim } разрезано до кости!
wolfmed-execution-blade-medium-machine = Шея { $victim } прорублена наполовину!
wolfmed-execution-blade-heavy = Голова { $victim } слетает с плеч!
wolfmed-execution-blunt-weak = Череп { $victim } трещит под ударом!
wolfmed-execution-blunt-weak-machine = Корпус головы { $victim } гнётся под ударом!
wolfmed-execution-blunt-medium = Череп { $victim } проломлен!
wolfmed-execution-blunt-medium-machine = Голова { $victim } смята до неузнаваемости!
wolfmed-execution-blunt-heavy = Голова { $victim } превращается в месиво!
wolfmed-execution-blunt-heavy-machine = Голова { $victim } разбита в металлолом!
wolfmed-execution-bludgeon-initial-internal = Вы заносите { $weapon } над головой { $victim }.
wolfmed-execution-bludgeon-initial-external = { $attacker } заносит { $weapon } над головой { $victim }.
wolfmed-execution-bludgeon-complete-internal = Вы обрушиваете { $weapon } на череп { $victim }!
wolfmed-execution-bludgeon-complete-external = { $attacker } обрушивает { $weapon } на череп { $victim }!
wolfmed-execution-bludgeon-self-initial-internal = Вы заносите { $weapon } над своей головой.
wolfmed-execution-bludgeon-self-initial-external = { $attacker } заносит { $weapon } над своей головой.
wolfmed-execution-bludgeon-self-complete-internal = Вы обрушиваете { $weapon } на собственный череп!
wolfmed-execution-bludgeon-self-complete-external = { $attacker } обрушивает { $weapon } на собственный череп!
wolfmed-execution-confirm-title = Казнить
wolfmed-execution-confirm-text = Убить { $victim }, используя { $weapon }? Отменить это будет нельзя.
wolfmed-execution-confirm-accept = Казнить
wolfmed-execution-confirm-deny = Отмена
wolfmed-execution-confirm-self-title = Покончить с собой
wolfmed-execution-confirm-self-text = Покончить с собой, используя { $weapon }? Вернуться в это тело вы не сможете.
wolfmed-execution-confirm-self-text-plain = Выстрелить себе в голову, используя { $weapon }?
wolfmed-execution-confirm-self-accept = Сделать это
wolfmed-execution-confirm-self-deny = Отмена
wolfmed-execution-refuse = { CAPITALIZE($weapon) }: этим никого не убить.
