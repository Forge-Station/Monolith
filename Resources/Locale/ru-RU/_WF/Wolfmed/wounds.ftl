wolfmed-wound-name-graze = царапина
wolfmed-wound-name-gunshot = огнестрельное ранение
wolfmed-wound-name-lodged-round = застрявшая пуля
wolfmed-wound-name-shrapnel = осколочное ранение

wolfmed-embedded-removal-start = { CAPITALIZE(THE($user)) } начинает извлекать инородное тело из { THE($target) }.
wolfmed-embedded-removal-start-self = { CAPITALIZE(THE($user)) } начинает извлекать инородное тело из себя.
wolfmed-embedded-removal-success = Инородное тело извлечено.
wolfmed-embedded-removal-partial = Инородное тело извлечено. Осталось внутри: { $count }.

health-analyzer-wound-embedded-short = инородные тела: { $count }

wolfmed-wound-name-arterial-bleed = артериальное кровотечение
wolfmed-wound-name-tendon-cut = разрыв сухожилия
wolfmed-wound-name-avulsion = рваная рана

wolfmed-tourniquet-nowhere-to-tie = Здесь не на что наложить жгут.

wolfmed-wound-name-crush-injury = размозжение
wolfmed-wound-name-concussion = сотрясение мозга
wolfmed-wound-name-dislocation = вывих сустава
wolfmed-wound-name-organ-contusion = ушиб органа

wolfmed-relocate-verb = Вправить сустав
wolfmed-relocate-start = { CAPITALIZE(THE($user)) } начинает вправлять сустав { THE($target) }.
wolfmed-relocate-start-self = { CAPITALIZE(THE($user)) } стискивает зубы и хватается за вывихнутый сустав.
wolfmed-relocate-success = Сустав встаёт на место с неприятным щелчком.

wolfmed-wound-name-charring = обугливание тканей
wolfmed-wound-name-frostbite = обморожение
wolfmed-wound-name-chemical-burn = химический ожог
wolfmed-wound-name-internal-burn = внутренние ожоги

wolfmed-cauterize-verb = Прижечь рану
wolfmed-cauterize-start = { CAPITALIZE(THE($user)) } прижимает { THE($tool) } к ране { THE($target) }.
wolfmed-cauterize-start-self = { CAPITALIZE(THE($user)) } прижимает { THE($tool) } к своей ране.
wolfmed-cauterize-success = Рана запечатывается с шипением и запахом палёного.
wolfmed-cauterize-nothing = Здесь нет кровоточащей раны для прижигания.

wolfmed-chemical-burn-washed = Едкий состав смыт.

reagent-effect-guidebook-wash-chemical-burns =
    { $chance ->
        [1] Смывает
       *[other] шанс смыть
    } едкие вещества с обожжённых тканей

wolfmed-wound-name-necrosis = некроз тканей
wolfmed-wound-stage-necrotic = отмершая ткань

wolfmed-wound-cleaned = Антисептик неприятно щиплет.
wolfmed-necrosis-warning = В конечности пропала чувствительность, она похолодела.
wolfmed-necrosis-dead = Ткани в этом месте отмерли.
wolfmed-tourniquet-loosen-verb = Ослабить жгут
wolfmed-tourniquet-loosened = Жгут снят, и кровотечение возобновилось.
wolfmed-tourniquet-loosened-safe = Жгут снят. Под ним больше ничего не кровоточит.
wolfmed-tourniquet-loosen-part-holding = { CAPITALIZE($part) } (удерживает кровотечение)
wolfmed-tourniquet-loosen-part-safe = { CAPITALIZE($part) } (кровотечение остановлено, можно снять)
wolfmed-tourniquet-loosen-holding-tip = Рана под этим жгутом снова откроется, как только вы его снимете. Сначала закройте её.
wolfmed-tourniquet-loosen-safe-tip = Под жгутом ничего не кровоточит. Снимите его, пока не начался некроз конечности.
wolfmed-tourniquet-slipped = Самодельный жгут на { $part } сбит!

health-analyzer-wound-infection-local = инфекция: местная
health-analyzer-wound-infection-spreading = инфекция: распространяется
health-analyzer-wound-infection-septic = инфекция: септическая
health-analyzer-wound-necrotic-short = НЕКРОЗ
health-analyzer-wound-necrosis-risk-short = нарушение кровотока
health-analyzer-wound-sepsis = [color=#d63c2c]СЕПСИС[/color] — заражение крови { $percent }%

alerts-wolfmed-sepsis-name = { $severity ->
        [1] Септический шок
       *[other] Сепсис
    }
alerts-wolfmed-sepsis-desc = { $severity ->
        [1] Септический шок. Инфекция отключает организм — без срочных антибиотиков она начнёт разрушать органы.
       *[other] Инфекция попала в кровь. Вам срочно нужны антибиотики.
    }

wolfmed-cause-septicshock = септический шок
wolfmed-cause-septicshock-title-out = Без сознания: септический шок
wolfmed-cause-septicshock-symptom = Бледность, липкий пот и сильный жар. Инфекция в крови.
wolfmed-cause-septicshock-help-out = Вы придёте в себя, когда антибиотики (спейсациллин) подавят сепсис. Без лечения он разрушит органы.
wolfmed-cause-septicshock-help-out-blocked = Вы придёте в себя после приёма антибиотиков и устранения остальных проблем.
wolfmed-cause-septicshock-out = Вас бросает в холодный пот, и всё вокруг темнеет.
wolfmed-cause-septicshock-wake = Вы приходите в себя в ознобе и холодном поту.
wolfmed-vitals-cause-septicshock = септический шок
alerts-wolfmed-out-septicshock-name = Без сознания: септический шок
alerts-wolfmed-out-septicshock-desc = Инфекция в крови. Вы очнётесь, когда антибиотики подавят её; без лечения она поразит органы.

reagent-name-spaceacillin = спейсациллин
reagent-desc-spaceacillin = Антибиотик широкого спектра действия. Очищает инфицированные раны и спасает при сепсисе, но в больших дозах токсичен.

reagent-effect-guidebook-clean-wounds =
    { $chance ->
        [1] Очищает
       *[other] шанс очистить
    } открытые раны, предотвращая инфекцию

reagent-effect-guidebook-treat-infection =
    { $chance ->
        [1] Устраняет
       *[other] шанс устранить
    } инфекцию из ран и кровотока

wolfmed-wound-name-dent = вмятина
wolfmed-wound-name-breach = пробоина корпуса
wolfmed-wound-name-short-circuit = короткое замыкание
wolfmed-wound-name-servo-damage = поломка сервопривода
wolfmed-wound-name-overheating = перегрев

wolfmed-wound-stage-warm = тёплый
wolfmed-wound-stage-hot = горячий
wolfmed-wound-stage-overheated = перегрет

wolfmed-overheating-doused = С корпуса с шипением поднимается пар.

health-analyzer-wound-overheating-short = перегрев

reagent-effect-guidebook-cool-overheating =
    { $chance ->
        [1] Охлаждает
       *[other] шанс охладить
    } перегретый корпус

wolfmed-splint-start = { CAPITALIZE(THE($user)) } накладывает шину на конечность { THE($target) }.
wolfmed-splint-start-self = { CAPITALIZE(THE($user)) } начинает накладывать шину на свою конечность.
wolfmed-splint-success = Конечность зафиксирована. Кость больше не смещается.
wolfmed-splint-no-part = Сначала выберите конечность для наложения шины на схеме тела.
wolfmed-splint-wrong-part = На эту часть тела нельзя наложить шину.
wolfmed-splint-no-fracture = Здесь нет перелома.
wolfmed-splint-too-slight = Трещина слишком незначительна, шина здесь не поможет.
wolfmed-splint-already-treated = Эта кость уже зафиксирована.

wolfmed-wound-category-cut = порезы
wolfmed-wound-category-puncture = проколы
wolfmed-wound-category-ballistic = огнестрельные
wolfmed-wound-category-blunt = ушибы
wolfmed-wound-category-burn = ожоги
wolfmed-wound-category-internal = внутренние
wolfmed-wound-category-infection = инфекции
wolfmed-wound-category-mechanical = повреждения корпуса
wolfmed-wound-category-other = прочее

health-analyzer-wound-category-chip = { $category }: { $count }
health-analyzer-wound-no-findings = Ран не обнаружено.
health-analyzer-wound-no-findings-filtered = У пациента нет травм категории «{ $category }».

wolfmed-wound-name-evisceration = эвисцерация
wolfmed-wound-name-chassis-breach = разрыв обшивки

wolfmed-evisceration-popup = Брюшная полость { THE($target) } разорвана, внутренности вываливаются наружу!
wolfmed-chassis-breach-popup = Обшивка торса { THE($target) } сорвана, внутренние узлы вываливаются наружу!

health-analyzer-wound-cardiac-arrest = [color=#d63c2c]ОСТАНОВКА СЕРДЦА[/color] — пульс отсутствует
health-analyzer-wound-cardiac-arrest-timed = [color=#d63c2c]ОСТАНОВКА СЕРДЦА[/color] — пульс отсутствует, смерть мозга через { $minutes }:{ $seconds }
health-analyzer-wound-brain-dead = [color=#d63c2c]МОЗГ РАЗРУШЕН[/color] — мозговая активность и пульс отсутствуют. Разряд вернёт пациента с тяжёлой травмой мозга; после этого потребуется операция на мозге.
health-analyzer-wound-brain-activity = активность мозга { $activity }%, оксигенация { $oxygen }%
health-analyzer-wound-brain-trauma = Послеоперационная травма мозга (осталось около { $minutes } мин.): затуманенное зрение и заикание. Ускорить восстановление нельзя.
health-analyzer-wound-brain-damage = повреждение мозга, сохранилось { $activity }% тканей, оксигенация { $oxygen }%. Проведите операцию на мозге, как только восстановится дыхание.
health-analyzer-wound-brain-damage-critical = КРИТИЧЕСКОЕ повреждение мозга, сохранилось { $activity }% тканей, оксигенация { $oxygen }%. Срочно требуется операция на мозге.
health-analyzer-wound-brain-activity-core = целостность ядра { $activity }%
health-analyzer-wound-brain-damage-core = повреждение ядра, целостность { $activity }%. Требуется ремонт ядра.
health-analyzer-wound-brain-damage-critical-core = КРИТИЧЕСКОЕ повреждение ядра, целостность { $activity }%. Срочно проведите ремонт ядра, затем нажмите кнопку перезапуска.
health-analyzer-wound-shutdown = [color=#d63c2c]ОТКЛЮЧЕНИЕ[/color] — нет питания или насоса

wolfmed-overheat-popup = Микросхемы {$name} перегреваются!

health-analyzer-wound-sepsis-organs = [color=#d63c2c]СЕПСИС[/color] — заражение крови { $percent }%, поражение органов

health-analyzer-wound-septic-shock = [color=#d63c2c]СЕПТИЧЕСКИЙ ШОК[/color] — заражение крови { $percent }%
health-analyzer-wound-septic-shock-organs = [color=#d63c2c]СЕПТИЧЕСКИЙ ШОК[/color] — заражение крови { $percent }%, поражение органов

health-analyzer-part-infection-local-short = ткани: местная
health-analyzer-part-infection-spreading-short = ткани: распространяется
health-analyzer-part-infection-septic-short = ткани: септическая
health-analyzer-part-infection-local = инфекция тканей: местная
health-analyzer-part-infection-spreading = инфекция тканей: распространяется
health-analyzer-part-infection-septic = инфекция тканей: септическая

reagent-effect-guidebook-mend-brain =
    { $chance ->
        [1] Восстанавливает
       *[other] с некоторым шансом восстанавливает
    } { $amount } здоровья повреждённому, но ещё работающему мозгу
reagent-effect-guidebook-mend-eyes =
    { $chance ->
        [1] Восстанавливает
       *[other] с некоторым шансом восстанавливает
    } { $amount } здоровья повреждённым, но ещё работающим глазам
