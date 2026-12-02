wolfmed-look-title-self = [font size=11][color=DarkGray]Вы осматриваете себя.[/color][/font]
wolfmed-look-title-other = [font size=11][color=DarkGray]Вы осматриваете { OBJECT($target) }.[/color][/font]
wolfmed-look-part-self = [bold]Ваша часть тела ({ $part })[/bold]: { $findings }.
wolfmed-look-part-other = [bold]{ CAPITALIZE($part) } ({ OBJECT($target) })[/bold]: { $findings }.
wolfmed-look-none-self = [color=DarkGray]Вы не видите на себе повреждений.[/color]
wolfmed-look-none-other = [color=DarkGray]Вы не видите повреждений на { OBJECT($target) }.[/color]
wolfmed-look-covered = [color=DarkGray]Остальное скрыто под одеждой.[/color]
wolfmed-look-hidden = [color=DarkGray]Под одеждой ничего не видно.[/color]
wolfmed-look-distant = [color=DarkGray]Слишком далеко, чтобы разглядеть подробности.[/color]
wolfmed-look-sepsis-self = [color=crimson]Вас бросает в жар и пот.[/color]
wolfmed-look-sepsis-other = [color=crimson]{ CAPITALIZE(SUBJECT($target)) } в жару и покрыт потницей.[/color]
wolfmed-look-septic-shock-self = [color=crimson]Кожа побледнела и покрылась липким потом, пошли пятна.[/color]
wolfmed-look-septic-shock-other = [color=crimson]{ CAPITALIZE(SUBJECT($target)) } с серой липкой кожей, покрытой пятнами.[/color]

wolfmed-look-part-name-head = голова
wolfmed-look-part-name-torso = торс
wolfmed-look-part-name-groin = пах
wolfmed-look-part-name-left-arm = левая рука
wolfmed-look-part-name-left-hand = левая кисть
wolfmed-look-part-name-right-arm = правая рука
wolfmed-look-part-name-right-hand = правая кисть
wolfmed-look-part-name-left-leg = левая нога
wolfmed-look-part-name-left-foot = левая стопа
wolfmed-look-part-name-right-leg = правая нога
wolfmed-look-part-name-right-foot = правая стопа

wolfmed-look-bleed-oozing = [color=red]сочится кровь[/color]
wolfmed-look-bleed-flowing = [color=red]сильное кровотечение[/color]
wolfmed-look-bleed-spurting = [color=crimson]кровь бьёт струёй[/color]
wolfmed-look-bleed-oozing-mechanical = [color=orange]сочится жидкость[/color]
wolfmed-look-bleed-flowing-mechanical = [color=orange]утечка жидкости[/color]
wolfmed-look-bleed-spurting-mechanical = [color=orange]жидкость бьёт струёй[/color]
wolfmed-look-soaking = [color=red]кровь пропитывает одежду[/color]
wolfmed-look-soaking-mechanical = [color=orange]жидкость пропитывает одежду[/color]

wolfmed-look-treatment-bandaged = наложена повязка
wolfmed-look-treatment-clamped = пережато зажимом
wolfmed-look-treatment-sutured = зашито
wolfmed-look-treatment-cauterized = прижжено
wolfmed-look-splint-gauze = обмотано бинтом
wolfmed-look-splint-splint = зафиксировано шиной
wolfmed-look-splint-splintimprovised = зафиксировано самодельной шиной
wolfmed-look-splint-splinttribal = зафиксировано деревянной шиной
wolfmed-look-tourniquet = выше наложен жгут
wolfmed-look-infection-local = [color=orange]покраснение и воспаление[/color]
wolfmed-look-infection-spreading = [color=red]от раны расходятся красные полосы, гноится[/color]
wolfmed-look-scars = { $count } { $count ->
    [one] шрам
    [few] шрама
   *[other] шрамов
}
wolfmed-look-numb = вы её не чувствуете

wolfmed-look-bruise-minor = лёгкий синяк
wolfmed-look-bruise-moderate = тёмный синяк
wolfmed-look-bruise-severe = глубокий багровый синяк и отёк
wolfmed-look-bruise-critical = чёрный отёкший кровоподтёк
wolfmed-look-crush-moderate = раздроблено и распухло
wolfmed-look-crush-severe = сильно размозжено и деформировано
wolfmed-look-cut-minor = неглубокий порез
wolfmed-look-cut-moderate = глубокий порез
wolfmed-look-cut-severe = зияющий порез
wolfmed-look-cut-critical = плоть рассечена до глубины
wolfmed-look-puncture-minor = небольшой прокол
wolfmed-look-puncture-moderate = глубокий прокол
wolfmed-look-puncture-severe = широкая колотая рана
wolfmed-look-puncture-critical = сквозное ранение
wolfmed-look-avulsion-minor = укус с разрывом кожи
wolfmed-look-avulsion-moderate = укус с вырванной плотью
wolfmed-look-avulsion-severe = вырван кусок плоти
wolfmed-look-arterial = [color=crimson]рассечена артерия[/color]
wolfmed-look-incision = открытый хирургический разрез
wolfmed-look-surgical-scar = аккуратный хирургический шов
wolfmed-look-graze = касательное пулевое ранение
wolfmed-look-gunshot-minor = пулевое отверстие
wolfmed-look-gunshot-moderate = пулевое ранение
wolfmed-look-gunshot-severe = широкое огнестрельное ранение
wolfmed-look-gunshot-critical = разорванное огнестрельное ранение
wolfmed-look-lodged-round = слепое пулевое ранение (пуля внутри)
wolfmed-look-shrapnel-minor = из кожи торчит металлический осколок
wolfmed-look-shrapnel-moderate = из кожи торчат металлические осколки
wolfmed-look-shrapnel-severe = всё усыпано металлическими осколками
wolfmed-look-burn-minor = покрасневшая кожа
wolfmed-look-burn-moderate = кожа в волдырях
wolfmed-look-burn-severe = мокнущий ожог
wolfmed-look-burn-critical = кожа обгорела дочерна
wolfmed-look-charring-moderate = обугленная чёрная кожа
wolfmed-look-charring-severe = мёртвые обугленные ткани
wolfmed-look-charring-critical = обгорело до чёрной корки
wolfmed-look-frostbite-minor = бледная восковая кожа
wolfmed-look-frostbite-moderate = побелевшая твёрдая кожа
wolfmed-look-frostbite-severe = серая затвердевшая кожа
wolfmed-look-frostbite-critical = почерневшие кончики пальцев
wolfmed-look-chemical-minor = покрасневшая воспалённая кожа
wolfmed-look-chemical-moderate = разъеденная кожа
wolfmed-look-chemical-severe = плоть разъедена до глубины
wolfmed-look-electrical-minor = небольшая подпалина
wolfmed-look-electrical-moderate = чёрная метка входа разряда
wolfmed-look-electrical-severe = глубокий электроожог
wolfmed-look-electrical-critical = обожжённая растрескавшаяся кожа
wolfmed-look-internal-burn-self = внутри всё горит
wolfmed-look-fracture-displaced = [color=orange]изогнуто под неестественным углом[/color]
wolfmed-look-fracture-comminuted = [color=crimson]кость торчит сквозь кожу[/color]
wolfmed-look-fracture-ache = ноет при движении
wolfmed-look-fracture-ache-bad = острая боль при движении
wolfmed-look-dislocation = [color=orange]сустав вывихнут[/color]
wolfmed-look-tendon-self = плохо слушается
wolfmed-look-concussion-self = голова кружится
wolfmed-look-concussion-severe = расфокусированный взгляд, замедленная реакция
wolfmed-look-dismemberment = [color=crimson]оторвано по суставу[/color]
wolfmed-look-stump = [color=crimson]заканчивается культёй[/color]
wolfmed-look-necrosis = [color=purple]тёмные отмершие ткани[/color]
wolfmed-look-chassis-minor = поцарапанная обшивка
wolfmed-look-chassis-moderate = покорёженная обшивка
wolfmed-look-chassis-severe = разорванная обшивка
wolfmed-look-chassis-critical = корпус продавлен внутрь
wolfmed-look-dent-minor = неглубокая вмятина
wolfmed-look-dent-moderate = глубокая вмятина
wolfmed-look-dent-severe = обшивка сильно помята
wolfmed-look-breach-minor = пробоина, сочится жидкость
wolfmed-look-breach-moderate = разрыв корпуса, течёт жидкость
wolfmed-look-breach-severe = [color=orange]зияющая пробоина, жидкость хлещет наружу[/color]
wolfmed-look-short-minor = следы гари у шва
wolfmed-look-short-moderate = [color=yellow]из шва сыплются искры[/color]
wolfmed-look-short-severe = [color=orange]дуговой разряд в шве[/color]
wolfmed-look-servo-severe = [color=orange]болтается безвольно[/color]
wolfmed-look-servo-slack = откликается с задержкой
wolfmed-look-overheat-hot = пышет жаром
wolfmed-look-overheat-overheated = [color=orange]воздух дрожит от перегрева[/color]
wolfmed-look-overheat-self = [color=orange]корпус сильно греется[/color]
wolfmed-look-frame-displaced = [color=orange]каркас погнут[/color]
wolfmed-look-frame-comminuted = [color=crimson]каркас раздроблен[/color]

wolfmed-look-slime-blunt-minor = вмятина на мембране
wolfmed-look-slime-blunt-moderate = глубокая вмятина на мембране
wolfmed-look-slime-blunt-severe = мембрана смята
wolfmed-look-slime-blunt-critical = мембрана продавлена внутрь
wolfmed-look-slime-slash-minor = неглубокий надрез мембраны
wolfmed-look-slime-slash-moderate = глубокий разрез мембраны
wolfmed-look-slime-slash-severe = зияющий разрыв мембраны
wolfmed-look-slime-slash-critical = мембрана рассечена насквозь
wolfmed-look-slime-piercing-minor = небольшой прокол мембраны
wolfmed-look-slime-piercing-moderate = глубокий прокол мембраны
wolfmed-look-slime-piercing-severe = широкое отверстие в мембране
wolfmed-look-slime-piercing-critical = пробито насквозь
wolfmed-look-slime-burn-minor = помутневшая мембрана
wolfmed-look-slime-burn-moderate = пузырящаяся мембрана
wolfmed-look-slime-burn-severe = свернувшаяся мембрана
wolfmed-look-slime-burn-critical = мембрана выжжена
wolfmed-look-plant-blunt-minor = помятый стебель
wolfmed-look-plant-blunt-moderate = раздавленный стебель
wolfmed-look-plant-blunt-severe = сильно размозжённый стебель
wolfmed-look-plant-blunt-critical = стебель превращён в кашу
wolfmed-look-plant-slash-minor = неглубокий надрез стебля
wolfmed-look-plant-slash-moderate = глубокий надрез стебля
wolfmed-look-plant-slash-severe = расщеплённый стебель
wolfmed-look-plant-slash-critical = стебель разрублен надвое
wolfmed-look-plant-piercing-minor = небольшой прокол стебля
wolfmed-look-plant-piercing-moderate = глубокий прокол стебля
wolfmed-look-plant-piercing-severe = широкая дыра в стебле
wolfmed-look-plant-piercing-critical = пробито насквозь
wolfmed-look-plant-burn-minor = подпалённые листья
wolfmed-look-plant-burn-moderate = почерневшие листья
wolfmed-look-plant-burn-severe = обугленный стебель
wolfmed-look-plant-burn-critical = сожжено дотла
wolfmed-look-bleed-oozing-short = сочится кровь
wolfmed-look-bleed-flowing-short = кровотечение
wolfmed-look-bleed-spurting-short = артериальное кровотечение
wolfmed-look-bleed-oozing-mechanical-short = сочится жидкость
wolfmed-look-bleed-flowing-mechanical-short = утечка жидкости
wolfmed-look-bleed-spurting-mechanical-short = струя жидкости
wolfmed-look-soaking-short = одежда в крови
wolfmed-look-soaking-mechanical-short = одежда в жидкости
wolfmed-look-treatment-bandaged-short = перевязано
wolfmed-look-treatment-clamped-short = наложен зажим
wolfmed-look-treatment-sutured-short = зашито
wolfmed-look-treatment-cauterized-short = прижжено
wolfmed-look-splint-gauze-short = бинтовая повязка
wolfmed-look-splint-splint-short = в шине
wolfmed-look-splint-splintimprovised-short = самодельная шина
wolfmed-look-splint-splinttribal-short = деревянная шина
wolfmed-look-tourniquet-short = жгут
wolfmed-look-infection-local-short = воспаление
wolfmed-look-infection-spreading-short = красные полосы
wolfmed-look-scars-short = { $count } { $count ->
    [one] шрам
    [few] шрама
   *[other] шрамов
}
wolfmed-look-numb-short = онемение

wolfmed-look-bruise-minor-short = лёгкий синяк
wolfmed-look-bruise-moderate-short = тёмный синяк
wolfmed-look-bruise-severe-short = глубокий синяк
wolfmed-look-bruise-critical-short = чёрный кровоподтёк
wolfmed-look-crush-moderate-short = раздроблено
wolfmed-look-crush-severe-short = сильно размозжено
wolfmed-look-cut-minor-short = мелкий порез
wolfmed-look-cut-moderate-short = глубокий порез
wolfmed-look-cut-severe-short = зияющий порез
wolfmed-look-cut-critical-short = рассечена плоть
wolfmed-look-puncture-minor-short = мелкий прокол
wolfmed-look-puncture-moderate-short = глубокий прокол
wolfmed-look-puncture-severe-short = широкий прокол
wolfmed-look-puncture-critical-short = сквозная рана
wolfmed-look-avulsion-minor-short = укус, рваная кожа
wolfmed-look-avulsion-moderate-short = укус, рваная плоть
wolfmed-look-avulsion-severe-short = вырван кусок
wolfmed-look-arterial-short = рассечена артерия
wolfmed-look-incision-short = разрез
wolfmed-look-surgical-scar-short = шов
wolfmed-look-graze-short = пулевая царапина
wolfmed-look-gunshot-minor-short = пулевое отверстие
wolfmed-look-gunshot-moderate-short = пулевое ранение
wolfmed-look-gunshot-severe-short = широкое пулевое
wolfmed-look-gunshot-critical-short = рваное пулевое
wolfmed-look-lodged-round-short = пуля внутри
wolfmed-look-shrapnel-minor-short = осколок
wolfmed-look-shrapnel-moderate-short = осколки
wolfmed-look-shrapnel-severe-short = усыпано осколками
wolfmed-look-burn-minor-short = покрасневшая кожа
wolfmed-look-burn-moderate-short = кожа в волдырях
wolfmed-look-burn-severe-short = мокнущий ожог
wolfmed-look-burn-critical-short = обгорело дочерна
wolfmed-look-charring-moderate-short = обугленная кожа
wolfmed-look-charring-severe-short = обугленные ткани
wolfmed-look-charring-critical-short = чёрная корка
wolfmed-look-frostbite-minor-short = восковая кожа
wolfmed-look-frostbite-moderate-short = побелевшая кожа
wolfmed-look-frostbite-severe-short = серая кожа
wolfmed-look-frostbite-critical-short = почерневшие пальцы
wolfmed-look-chemical-minor-short = воспалённая кожа
wolfmed-look-chemical-moderate-short = разъеденная кожа
wolfmed-look-chemical-severe-short = разъедено до мяса
wolfmed-look-electrical-minor-short = подпалина
wolfmed-look-electrical-moderate-short = метка разряда
wolfmed-look-electrical-severe-short = глубокий электроожог
wolfmed-look-electrical-critical-short = растрескавшийся ожог
wolfmed-look-internal-burn-self-short = жжение внутри
wolfmed-look-fracture-displaced-short = перелом со смещением
wolfmed-look-fracture-comminuted-short = открытый перелом
wolfmed-look-fracture-ache-short = ноет при движении
wolfmed-look-fracture-ache-bad-short = резкая боль
wolfmed-look-dislocation-short = вывих
wolfmed-look-tendon-self-short = плохо слушается
wolfmed-look-concussion-self-short = кружится голова
wolfmed-look-concussion-severe-short = расфокусированный взгляд
wolfmed-look-dismemberment-short = оторвано
wolfmed-look-stump-short = культя
wolfmed-look-necrosis-short = некроз тканей
wolfmed-look-chassis-minor-short = поцарапана обшивка
wolfmed-look-chassis-moderate-short = покорёжена обшивка
wolfmed-look-chassis-severe-short = разорвана обшивка
wolfmed-look-chassis-critical-short = корпус продавлен
wolfmed-look-dent-minor-short = мелкая вмятина
wolfmed-look-dent-moderate-short = глубокая вмятина
wolfmed-look-dent-severe-short = помятая обшивка
wolfmed-look-breach-minor-short = пробоина, сочится жидкость
wolfmed-look-breach-moderate-short = разрыв, течёт жидкость
wolfmed-look-breach-severe-short = зияющая пробоина
wolfmed-look-short-minor-short = подпаленный шов
wolfmed-look-short-moderate-short = искрящий шов
wolfmed-look-short-severe-short = дуговой разряд
wolfmed-look-servo-severe-short = болтается
wolfmed-look-servo-slack-short = задержка отклика
wolfmed-look-overheat-hot-short = пышет жаром
wolfmed-look-overheat-overheated-short = сильный перегрев
wolfmed-look-overheat-self-short = греется
wolfmed-look-frame-displaced-short = погнут каркас
wolfmed-look-frame-comminuted-short = раздроблен каркас
wolfmed-look-slime-blunt-minor-short = вмятина мембраны
wolfmed-look-slime-blunt-moderate-short = глубокая вмятина
wolfmed-look-slime-blunt-severe-short = мембрана смята
wolfmed-look-slime-blunt-critical-short = мембрана продавлена
wolfmed-look-slime-slash-minor-short = мелкий надрез
wolfmed-look-slime-slash-moderate-short = глубокий разрез
wolfmed-look-slime-slash-severe-short = зияющий разрыв
wolfmed-look-slime-slash-critical-short = рассечена мембрана
wolfmed-look-slime-piercing-minor-short = мелкий прокол
wolfmed-look-slime-piercing-moderate-short = глубокий прокол
wolfmed-look-slime-piercing-severe-short = широкая дыра
wolfmed-look-slime-piercing-critical-short = пробито насквозь
wolfmed-look-slime-burn-minor-short = помутневшая мембрана
wolfmed-look-slime-burn-moderate-short = пузырящаяся мембрана
wolfmed-look-slime-burn-severe-short = свернувшаяся мембрана
wolfmed-look-slime-burn-critical-short = мембрана выжжена
wolfmed-look-plant-blunt-minor-short = помятый стебель
wolfmed-look-plant-blunt-moderate-short = раздавленный стебель
wolfmed-look-plant-blunt-severe-short = размозжённый стебель
wolfmed-look-plant-blunt-critical-short = стебель в кашу
wolfmed-look-plant-slash-minor-short = мелкий надрез
wolfmed-look-plant-slash-moderate-short = глубокий надрез
wolfmed-look-plant-slash-severe-short = расщеплённый стебель
wolfmed-look-plant-slash-critical-short = стебель разрублен
wolfmed-look-plant-piercing-minor-short = мелкий прокол
wolfmed-look-plant-piercing-moderate-short = глубокий прокол
wolfmed-look-plant-piercing-severe-short = широкая дыра
wolfmed-look-plant-piercing-critical-short = пробито насквозь
wolfmed-look-plant-burn-minor-short = подпалённые листья
wolfmed-look-plant-burn-moderate-short = почерневшие листья
wolfmed-look-plant-burn-severe-short = обугленный стебель
wolfmed-look-plant-burn-critical-short = сожжено дотла
wolfmed-look-evisceration = [color=crimson]брюшная полость вскрыта, видны внутренние органы[/color]
wolfmed-look-evisceration-short = вскрыта брюшная полость
wolfmed-look-chassis-breach = [color=orange]обшивка торса сорвана, видны внутренние узлы[/color]
wolfmed-look-chassis-breach-short = вскрыт торс
wolfmed-look-appears-dead-self = Вы не подаёте признаков жизни.
wolfmed-look-appears-dead-other = { CAPITALIZE(THE($target)) } не подаёт признаков жизни.
wolfmed-look-no-pulse-self = Вы не можете нащупать свой пульс.
wolfmed-look-no-pulse-other = Пульс у { THE($target) } не прощупывается.
wolfmed-look-not-breathing-self = Вы не дышите.
wolfmed-look-not-breathing-other = { CAPITALIZE(THE($target)) } не дышит.
wolfmed-look-gasping-self = Вы судорожно хватаете ртом воздух.
wolfmed-look-gasping-other = { CAPITALIZE(THE($target)) } судорожно хватает ртом воздух.
wolfmed-look-breathing-slow-self = Ваше дыхание редкое и поверхностное.
wolfmed-look-breathing-slow-other = Дыхание у { THE($target) } редкое и поверхностное.
wolfmed-look-pale-self = Вы бледны.
wolfmed-look-pale-other = { CAPITALIZE(THE($target)) } выглядит бледным.
wolfmed-look-pulse-weak-self = Кожа бледная и липкая, пульс слабый и частый.
wolfmed-look-pulse-weak-other = Кожа у { THE($target) } бледная и липкая, пульс слабый и частый.
wolfmed-look-pulse-faint-self = Вы едва можете нащупать собственный пульс.
wolfmed-look-pulse-faint-other = Пульс у { THE($target) } едва прощупывается.
wolfmed-look-shutdown-self = Все внутренние системы остановлены.
wolfmed-look-shutdown-other = Все внутренние системы у { THE($target) } остановлены.
wolfmed-look-avpu-alert = { CAPITALIZE(THE($target)) } в сознании и отвечает вам.
wolfmed-look-avpu-voice = { CAPITALIZE(THE($target)) } в полудрёме и реагирует только на голос.
wolfmed-look-avpu-pain = { CAPITALIZE(THE($target)) } без сознания и реагирует только на боль.
wolfmed-look-avpu-unresponsive = { CAPITALIZE(THE($target)) } не реагирует ни на что.
wolfmed-look-blue-lips = Губы у { THE($target) } посинели.
wolfmed-look-pupils-pinpoint = Зрачки у { THE($target) } сужены в точку.
wolfmed-look-pupils-unequal = Зрачки у { THE($target) } разного размера, взгляд спутанный.
wolfmed-look-lifeless-other = { CAPITALIZE(THE($target)) } выглядит безжизненным.
health-examinable-part-bleeding-mechanical = утечка жидкости
