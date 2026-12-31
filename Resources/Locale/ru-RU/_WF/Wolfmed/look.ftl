# Осмотр тела: наблюдаемые повреждения, краткие подписи и подробности.

wolfmed-look-title-self = [font size=11][color=DarkGray]Вы осматриваете себя.[/color][/font]

wolfmed-look-title-other = [font size=11][color=DarkGray]Вы осматриваете { OBJECT($target) }.[/color][/font]

wolfmed-look-part-self = [bold]{ CAPITALIZE($part) } (у вас)[/bold]: { $findings }.

wolfmed-look-part-other = [bold]{ CAPITALIZE(POSS-ADJ($target)) } { $part }[/bold]: { $findings }.

wolfmed-look-none-self = [color=DarkGray]Вы не замечаете у себя повреждений.[/color]

wolfmed-look-none-other = [color=DarkGray]Вы не замечаете повреждений при осмотре { OBJECT($target) }.[/color]

wolfmed-look-covered = [color=DarkGray]Остальное скрыто одеждой.[/color]

wolfmed-look-hidden = [color=DarkGray]Под { POSS-ADJ($target) } одеждой ничего не видно.[/color]

wolfmed-look-distant = [color=DarkGray]Вы слишком далеко, чтобы разглядеть больше.[/color]

wolfmed-look-sepsis-self = [color=crimson]Ваша кожа покраснела и покрылась потом.[/color]

wolfmed-look-sepsis-other = [color=crimson]{ CAPITALIZE(THE($target)) }: покраснение кожи и потливость.[/color]

wolfmed-look-septic-shock-self = [color=crimson]Ваша кожа посерела, покрылась пятнами и холодным потом.[/color]

wolfmed-look-septic-shock-other = [color=crimson]{ CAPITALIZE(THE($target)) }: серая пятнистая кожа, холодный пот.[/color]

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

wolfmed-look-bleed-flowing = [color=red]обильное кровотечение[/color]

wolfmed-look-bleed-spurting = [color=crimson]кровь бьёт струёй[/color]

wolfmed-look-bleed-oozing-mechanical = [color=orange]сочится жидкость[/color]

wolfmed-look-bleed-flowing-mechanical = [color=orange]утечка жидкости[/color]

wolfmed-look-bleed-spurting-mechanical = [color=orange]жидкость бьёт струёй[/color]

wolfmed-look-soaking = [color=red]кровь пропитывает одежду[/color]

wolfmed-look-soaking-mechanical = [color=orange]жидкость пропитывает одежду[/color]

wolfmed-look-treatment-bandaged = наложена повязка

wolfmed-look-treatment-clamped = рана зажата

wolfmed-look-treatment-sutured = рана зашита

wolfmed-look-treatment-cauterized = рана прижжена

wolfmed-look-splint-gauze = марлевая повязка

wolfmed-look-splint-splint = наложена шина

wolfmed-look-splint-splintimprovised = наложена самодельная шина

wolfmed-look-splint-splinttribal = наложена деревянная шина

wolfmed-look-tourniquet = выше раны наложен жгут

wolfmed-look-infection-local = [color=orange]покраснение и воспаление[/color]

wolfmed-look-infection-spreading = [color=red]от раны идут красные полосы, выделяется жидкость[/color]

wolfmed-look-scars = { $count ->
    [one] { $count } шрам
    [few] { $count } шрама
    [many] { $count } шрамов
   *[other] { $count } шрама
}

wolfmed-look-numb = вы не чувствуете эту часть тела

wolfmed-look-bruise-minor = слабый кровоподтёк

wolfmed-look-bruise-moderate = тёмный кровоподтёк

wolfmed-look-bruise-severe = тёмно-багровый кровоподтёк и отёк

wolfmed-look-bruise-critical = чёрный кровоподтёк с отёком

wolfmed-look-crush-moderate = раздавленные ткани и отёк

wolfmed-look-crush-severe = сильное раздавливание и деформация

wolfmed-look-cut-minor = неглубокий порез

wolfmed-look-cut-moderate = глубокий порез

wolfmed-look-cut-severe = зияющий порез

wolfmed-look-cut-critical = вскрытые ткани

wolfmed-look-puncture-minor = небольшой прокол

wolfmed-look-puncture-moderate = глубокий прокол

wolfmed-look-puncture-severe = широкая колотая рана

wolfmed-look-puncture-critical = сквозная рана

wolfmed-look-avulsion-minor = кожа разорвана укусом

wolfmed-look-avulsion-moderate = укусом вырваны ткани

wolfmed-look-avulsion-severe = укусом вырван кусок плоти

wolfmed-look-arterial = [color=crimson]повреждена артерия[/color]

wolfmed-look-incision = открытый хирургический разрез

wolfmed-look-surgical-scar = аккуратный хирургический шрам

wolfmed-look-graze = касательное пулевое ранение

wolfmed-look-gunshot-minor = пулевое отверстие

wolfmed-look-gunshot-moderate = огнестрельная рана

wolfmed-look-gunshot-severe = широкая огнестрельная рана

wolfmed-look-gunshot-critical = обширная рваная огнестрельная рана

wolfmed-look-lodged-round = пулевое отверстие без выхода

wolfmed-look-shrapnel-minor = из кожи торчит металлический осколок

wolfmed-look-shrapnel-moderate = из кожи торчат металлические осколки

wolfmed-look-shrapnel-severe = множество металлических осколков

wolfmed-look-burn-minor = покрасневшая кожа

wolfmed-look-burn-moderate = кожа покрыта волдырями

wolfmed-look-burn-severe = открытый мокнущий ожог

wolfmed-look-burn-critical = кожа обгорела до черноты

wolfmed-look-charring-moderate = обугленная кожа

wolfmed-look-charring-severe = мёртвые обугленные ткани

wolfmed-look-charring-critical = чёрная обугленная корка

wolfmed-look-frostbite-minor = бледная восковая кожа

wolfmed-look-frostbite-moderate = белая затвердевшая кожа

wolfmed-look-frostbite-severe = серая затвердевшая кожа

wolfmed-look-frostbite-critical = почерневшие конечности

wolfmed-look-chemical-minor = покрасневшая повреждённая кожа

wolfmed-look-chemical-moderate = разъеденная кожа

wolfmed-look-chemical-severe = ткани разъедены до плоти

wolfmed-look-electrical-minor = небольшой след обгорания

wolfmed-look-electrical-moderate = почерневший ожог в месте входа тока

wolfmed-look-electrical-severe = глубокий электрический ожог

wolfmed-look-electrical-critical = обгоревшая растрескавшаяся кожа

wolfmed-look-internal-burn-self = что-то жжёт глубоко внутри

wolfmed-look-fracture-displaced = [color=orange]неестественный изгиб[/color]

wolfmed-look-fracture-comminuted = [color=crimson]кость выступает сквозь кожу[/color]

wolfmed-look-fracture-ache = при движении возникает глубокая боль

wolfmed-look-fracture-ache-bad = резкая боль при движении

wolfmed-look-dislocation = [color=orange]сустав смещён[/color]

wolfmed-look-tendon-self = движения плохо слушаются вас

wolfmed-look-concussion-self = у вас кружится голова

wolfmed-look-concussion-severe = расфокусированный взгляд, замедленная реакция

wolfmed-look-dismemberment = [color=crimson]отрыв по суставу[/color]

wolfmed-look-stump = [color=crimson]культя[/color]

wolfmed-look-necrosis = [color=purple]тёмные омертвевшие ткани[/color]

wolfmed-look-chassis-minor = царапины на обшивке

wolfmed-look-chassis-moderate = деформированная обшивка

wolfmed-look-chassis-severe = разорванная обшивка

wolfmed-look-chassis-critical = продавленный корпус

wolfmed-look-dent-minor = неглубокая вмятина

wolfmed-look-dent-moderate = глубокая вмятина

wolfmed-look-dent-severe = сильно смятая обшивка

wolfmed-look-breach-minor = отверстие, из которого сочится жидкость

wolfmed-look-breach-moderate = пробоина с утечкой жидкости

wolfmed-look-breach-severe = [color=orange]зияющая пробоина, обильная утечка жидкости[/color]

wolfmed-look-short-minor = следы обгорания вдоль шва

wolfmed-look-short-moderate = [color=yellow]из шва сыплются искры[/color]

wolfmed-look-short-severe = [color=yellow]электрические дуги по обшивке[/color]

wolfmed-look-servo-severe = безвольно висит и не двигается

wolfmed-look-servo-slack = движения медленные и неточные

wolfmed-look-overheat-hot = исходит жар

wolfmed-look-overheat-overheated = [color=orange]воздух дрожит от жара[/color]

wolfmed-look-overheat-self = неприятно горячо

wolfmed-look-frame-displaced = [color=orange]деформированный каркас[/color]

wolfmed-look-frame-comminuted = [color=crimson]раздробленный каркас, развороченная обшивка[/color]

wolfmed-look-slime-blunt-minor = небольшая вмятина на мембране

wolfmed-look-slime-blunt-moderate = глубокая вмятина на мембране

wolfmed-look-slime-blunt-severe = мембрана провалилась внутрь

wolfmed-look-slime-blunt-critical = мембрана продавлена

wolfmed-look-slime-slash-minor = неглубокий разрез мембраны

wolfmed-look-slime-slash-moderate = глубокий разрез мембраны

wolfmed-look-slime-slash-severe = зияющий разрез с утечкой слизи

wolfmed-look-slime-slash-critical = мембрана разрезана насквозь

wolfmed-look-slime-piercing-minor = небольшое отверстие в мембране

wolfmed-look-slime-piercing-moderate = глубокий прокол мембраны

wolfmed-look-slime-piercing-severe = широкое отверстие с утечкой слизи

wolfmed-look-slime-piercing-critical = сквозной прокол

wolfmed-look-slime-burn-minor = помутневшая мембрана

wolfmed-look-slime-burn-moderate = волдыри на мембране

wolfmed-look-slime-burn-severe = свернувшаяся мембрана

wolfmed-look-slime-burn-critical = мембрана выгорела

wolfmed-look-plant-blunt-minor = ушибленный стебель

wolfmed-look-plant-blunt-moderate = раздавленный стебель

wolfmed-look-plant-blunt-severe = сильно раздавленный стебель

wolfmed-look-plant-blunt-critical = стебель размозжён

wolfmed-look-plant-slash-minor = неглубокий порез коры

wolfmed-look-plant-slash-moderate = глубокий порез коры

wolfmed-look-plant-slash-severe = трещина вдоль стебля

wolfmed-look-plant-slash-critical = стебель рассечён

wolfmed-look-plant-piercing-minor = небольшое отверстие

wolfmed-look-plant-piercing-moderate = глубокое отверстие

wolfmed-look-plant-piercing-severe = широкое отверстие в стебле

wolfmed-look-plant-piercing-critical = стебель пробит насквозь

wolfmed-look-plant-burn-minor = опалённые листья

wolfmed-look-plant-burn-moderate = почерневшие листья

wolfmed-look-plant-burn-severe = обугленный стебель

wolfmed-look-plant-burn-critical = выгорело дотла

wolfmed-look-bleed-oozing-short = сочится кровь

wolfmed-look-bleed-flowing-short = обильное кровотечение

wolfmed-look-bleed-spurting-short = кровь бьёт струёй

wolfmed-look-bleed-oozing-mechanical-short = сочится жидкость

wolfmed-look-bleed-flowing-mechanical-short = утечка жидкости

wolfmed-look-bleed-spurting-mechanical-short = жидкость бьёт струёй

wolfmed-look-soaking-short = одежда пропитана кровью

wolfmed-look-soaking-mechanical-short = одежда пропитана жидкостью

wolfmed-look-treatment-bandaged-short = повязка

wolfmed-look-treatment-clamped-short = зажим

wolfmed-look-treatment-sutured-short = наложены швы

wolfmed-look-treatment-cauterized-short = { wolfmed-look-treatment-cauterized }

wolfmed-look-splint-gauze-short = { wolfmed-look-splint-gauze }

wolfmed-look-splint-splint-short = { wolfmed-look-splint-splint }

wolfmed-look-splint-splintimprovised-short = самодельная шина

wolfmed-look-splint-splinttribal-short = деревянная шина

wolfmed-look-tourniquet-short = жгут

wolfmed-look-infection-local-short = покраснение и воспаление

wolfmed-look-infection-spreading-short = красные полосы

wolfmed-look-scars-short = { wolfmed-look-scars }

wolfmed-look-numb-short = онемение

wolfmed-look-bruise-minor-short = слабые кровоподтёки

wolfmed-look-bruise-moderate-short = тёмные кровоподтёки

wolfmed-look-bruise-severe-short = глубокие кровоподтёки

wolfmed-look-bruise-critical-short = чёрные кровоподтёки

wolfmed-look-crush-moderate-short = сдавление и отёк

wolfmed-look-crush-severe-short = сильное сдавление

wolfmed-look-cut-minor-short = { wolfmed-look-cut-minor }

wolfmed-look-cut-moderate-short = { wolfmed-look-cut-moderate }

wolfmed-look-cut-severe-short = { wolfmed-look-cut-severe }

wolfmed-look-cut-critical-short = обнажённая плоть

wolfmed-look-puncture-minor-short = { wolfmed-look-puncture-minor }

wolfmed-look-puncture-moderate-short = { wolfmed-look-puncture-moderate }

wolfmed-look-puncture-severe-short = широкий прокол

wolfmed-look-puncture-critical-short = { wolfmed-look-puncture-critical }

wolfmed-look-avulsion-minor-short = укус, разрыв кожи

wolfmed-look-avulsion-moderate-short = укус, разрыв плоти

wolfmed-look-avulsion-severe-short = вырван кусок плоти

wolfmed-look-arterial-short = повреждена артерия

wolfmed-look-incision-short = открытый разрез

wolfmed-look-surgical-scar-short = хирургический шрам

wolfmed-look-graze-short = пулевое касание

wolfmed-look-gunshot-minor-short = { wolfmed-look-gunshot-minor }

wolfmed-look-gunshot-moderate-short = пулевое ранение

wolfmed-look-gunshot-severe-short = обширное огнестрельное ранение

wolfmed-look-gunshot-critical-short = разорванное огнестрельное ранение

wolfmed-look-lodged-round-short = пуля без выходного отверстия

wolfmed-look-shrapnel-minor-short = металлический осколок

wolfmed-look-shrapnel-moderate-short = металлические осколки

wolfmed-look-shrapnel-severe-short = { wolfmed-look-shrapnel-severe }

wolfmed-look-burn-minor-short = покраснение кожи

wolfmed-look-burn-moderate-short = волдыри на коже

wolfmed-look-burn-severe-short = мокнущий ожог

wolfmed-look-burn-critical-short = кожа сгорела дочерна

wolfmed-look-charring-moderate-short = { wolfmed-look-charring-moderate }

wolfmed-look-charring-severe-short = обугленная ткань

wolfmed-look-charring-critical-short = чёрная корка

wolfmed-look-frostbite-minor-short = восковая кожа

wolfmed-look-frostbite-moderate-short = белое обморожение

wolfmed-look-frostbite-severe-short = серое обморожение

wolfmed-look-frostbite-critical-short = { wolfmed-look-frostbite-critical }

wolfmed-look-chemical-minor-short = раздражённая кожа

wolfmed-look-chemical-moderate-short = { wolfmed-look-chemical-moderate }

wolfmed-look-chemical-severe-short = разъедено до плоти

wolfmed-look-electrical-minor-short = след ожога

wolfmed-look-electrical-moderate-short = входной ожог

wolfmed-look-electrical-severe-short = глубокий электроожог

wolfmed-look-electrical-critical-short = обожжённая растрескавшаяся кожа

wolfmed-look-internal-burn-self-short = жжение внутри

wolfmed-look-fracture-displaced-short = неестественный изгиб

wolfmed-look-fracture-comminuted-short = кость торчит из кожи

wolfmed-look-fracture-ache-short = ноющая боль при движении

wolfmed-look-fracture-ache-bad-short = { wolfmed-look-fracture-ache-bad }

wolfmed-look-dislocation-short = вывих

wolfmed-look-tendon-self-short = плохо слушается

wolfmed-look-concussion-self-short = головокружение

wolfmed-look-concussion-severe-short = расфокусированный взгляд

wolfmed-look-dismemberment-short = оторвано

wolfmed-look-stump-short = культя

wolfmed-look-necrosis-short = мёртвая ткань

wolfmed-look-chassis-minor-short = { wolfmed-look-chassis-minor }

wolfmed-look-chassis-moderate-short = деформация обшивки

wolfmed-look-chassis-severe-short = { wolfmed-look-chassis-severe }

wolfmed-look-chassis-critical-short = { wolfmed-look-chassis-critical }

wolfmed-look-dent-minor-short = { wolfmed-look-dent-minor }

wolfmed-look-dent-moderate-short = { wolfmed-look-dent-moderate }

wolfmed-look-dent-severe-short = смятая обшивка

wolfmed-look-breach-minor-short = отверстие, сочится жидкость

wolfmed-look-breach-moderate-short = пробоина, течёт жидкость

wolfmed-look-breach-severe-short = зияющая пробоина

wolfmed-look-short-minor-short = обгоревший шов

wolfmed-look-short-moderate-short = искрящий шов

wolfmed-look-short-severe-short = электрические дуги

wolfmed-look-servo-severe-short = безвольно висит

wolfmed-look-servo-slack-short = замедленная реакция

wolfmed-look-overheat-hot-short = { wolfmed-look-overheat-hot }

wolfmed-look-overheat-overheated-short = марево от жара

wolfmed-look-overheat-self-short = сильный нагрев

wolfmed-look-frame-displaced-short = погнутый каркас

wolfmed-look-frame-comminuted-short = раздробленный каркас

wolfmed-look-slime-blunt-minor-short = вмятина на мембране

wolfmed-look-slime-blunt-moderate-short = глубокая вмятина

wolfmed-look-slime-blunt-severe-short = { wolfmed-look-slime-blunt-severe }

wolfmed-look-slime-blunt-critical-short = продавленная мембрана

wolfmed-look-slime-slash-minor-short = неглубокий разрыв

wolfmed-look-slime-slash-moderate-short = глубокий разрыв

wolfmed-look-slime-slash-severe-short = зияющий разрыв

wolfmed-look-slime-slash-critical-short = вскрытая мембрана

wolfmed-look-slime-piercing-minor-short = небольшое отверстие

wolfmed-look-slime-piercing-moderate-short = глубокое отверстие

wolfmed-look-slime-piercing-severe-short = широкое отверстие

wolfmed-look-slime-piercing-critical-short = сквозное отверстие

wolfmed-look-slime-burn-minor-short = { wolfmed-look-slime-burn-minor }

wolfmed-look-slime-burn-moderate-short = { wolfmed-look-slime-burn-moderate }

wolfmed-look-slime-burn-severe-short = { wolfmed-look-slime-burn-severe }

wolfmed-look-slime-burn-critical-short = сгоревшая мембрана

wolfmed-look-plant-blunt-minor-short = { wolfmed-look-plant-blunt-minor }

wolfmed-look-plant-blunt-moderate-short = смятый стебель

wolfmed-look-plant-blunt-severe-short = сильно смятый стебель

wolfmed-look-plant-blunt-critical-short = размятый стебель

wolfmed-look-plant-slash-minor-short = неглубокий порез

wolfmed-look-plant-slash-moderate-short = глубокий порез

wolfmed-look-plant-slash-severe-short = расколотый стебель

wolfmed-look-plant-slash-critical-short = вскрытый стебель

wolfmed-look-plant-piercing-minor-short = { wolfmed-look-plant-piercing-minor }

wolfmed-look-plant-piercing-moderate-short = { wolfmed-look-plant-piercing-moderate }

wolfmed-look-plant-piercing-severe-short = широкое отверстие

wolfmed-look-plant-piercing-critical-short = сквозное отверстие

wolfmed-look-plant-burn-minor-short = { wolfmed-look-plant-burn-minor }

wolfmed-look-plant-burn-moderate-short = { wolfmed-look-plant-burn-moderate }

wolfmed-look-plant-burn-severe-short = { wolfmed-look-plant-burn-severe }

wolfmed-look-plant-burn-critical-short = сгорело дотла

wolfmed-look-evisceration = [color=crimson]живот вскрыт, внутренние органы обнажены[/color]

wolfmed-look-evisceration-short = вскрытый живот

wolfmed-look-chassis-breach = [color=orange]обшивка торса сорвана, внутренние узлы обнажены[/color]

wolfmed-look-chassis-breach-short = разорванный торс

wolfmed-look-appears-dead-self = Вы не выглядите живым.

wolfmed-look-appears-dead-other = { CAPITALIZE(THE($target)) }: внешне похоже на смерть.

wolfmed-look-no-pulse-self = Вы не можете найти у себя пульс.

wolfmed-look-no-pulse-other = { CAPITALIZE(THE($target)) }: пульс отсутствует.

wolfmed-look-not-breathing-self = Вы не дышите.

wolfmed-look-not-breathing-other = { CAPITALIZE(THE($target)) }: дыхание отсутствует.

wolfmed-look-gasping-self = Вы судорожно хватаете воздух.

wolfmed-look-gasping-other = { CAPITALIZE(THE($target)) }: судорожное дыхание.

wolfmed-look-breathing-slow-self = Ваше дыхание медленное и поверхностное.

wolfmed-look-breathing-slow-other = { CAPITALIZE(THE($target)) }: медленное поверхностное дыхание.

wolfmed-look-pale-self = Вы выглядите бледно.

wolfmed-look-pale-other = { CAPITALIZE(THE($target)) }: бледность.

wolfmed-look-pulse-weak-self = Вы бледны и покрыты холодным потом, пульс слабый и частый.

wolfmed-look-pulse-weak-other = { CAPITALIZE(THE($target)) }: бледность, холодный пот, слабый частый пульс.

wolfmed-look-pulse-faint-self = Вы едва можете нащупать свой пульс.

wolfmed-look-pulse-faint-other = { CAPITALIZE(THE($target)) }: пульс едва прощупывается.

wolfmed-look-shutdown-self = Ни один внутренний механизм не работает.

wolfmed-look-shutdown-other = { CAPITALIZE(THE($target)) }: внутренние механизмы не работают.

wolfmed-look-avpu-alert = { CAPITALIZE(THE($target)) }: в сознании, отвечает вам.

wolfmed-look-avpu-voice = { CAPITALIZE(THE($target)) }: сонливость, реакция только на голос.

wolfmed-look-avpu-pain = { CAPITALIZE(THE($target)) }: без сознания, реакция только на боль.

wolfmed-look-avpu-unresponsive = { CAPITALIZE(THE($target)) }: реакции отсутствуют.

wolfmed-look-blue-lips = { CAPITALIZE(THE($target)) }: синюшные губы.

wolfmed-look-pupils-pinpoint = { CAPITALIZE(THE($target)) }: резко суженные зрачки.

wolfmed-look-pupils-unequal = { CAPITALIZE(THE($target)) }: зрачки разного размера, спутанность сознания.

wolfmed-look-lifeless-other = { CAPITALIZE(THE($target)) }: внешне нет признаков жизни.

health-examinable-part-bleeding-mechanical = утечка жидкости
