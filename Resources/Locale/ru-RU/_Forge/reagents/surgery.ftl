reagent-name-forge-regenerin = регенерин
reagent-desc-forge-regenerin = Медленно затягивает мелкие раны сразу по всему телу. Тяжёлые раны, застрявшие пули и обугленные ткани оставляет врачу.

reagent-name-forge-coagulin = коагулин
reagent-desc-forge-coagulin = Приостанавливает внутреннее кровотечение: 10 единиц на 5 минут, самое большее на 10. Не лечит: без операции кровь пойдёт снова. При передозировке образует тромбы в лёгких.

reagent-name-forge-organostat = органостат
reagent-desc-forge-organostat = Понемногу восстанавливает повреждённые органы, но только до половины. Мозг, отказавшие органы и импланты ему не по силам.

reagent-name-forge-cerebrin = церебрин
reagent-desc-forge-cerebrin = Ускоряет восстановление после сотрясения мозга. Отдых на медицинской койке усиливает действие.

reagent-name-forge-surgical-stabilizer = хирургический стабилизатор
reagent-desc-forge-surgical-stabilizer = Операция идёт быстрее, а пациенту не так больно. Действует только на операционном столе и в автодоке.

reagent-effect-guidebook-forge-mend-minor-wounds =
    { $chance ->
        [1] Затягивает
       *[other] шанс затянуть
    } каждую рану легче { NATURALFIXED($max, 0) } тяжести на { NATURALFIXED($amount, 2) } за такт метаболизма
reagent-effect-guidebook-forge-hold-internal-bleeding =
    { $chance ->
        [1] Приостанавливает
       *[other] шанс приостановить
    } внутреннее кровотечение на { $seconds } сек. за единицу, но не дольше { $minutes } мин.
reagent-effect-guidebook-forge-ease-concussion =
    { $chance ->
        [1] Ускоряет
       *[other] шанс ускорить
    } восстановление после сотрясения: ×{ NATURALFIXED($factor, 1) }
reagent-effect-guidebook-forge-restore-organs =
    { $chance ->
        [1] Восстанавливает
       *[other] шанс восстановить
    } повреждённым органам { NATURALFIXED($amount, 2) } здоровья за такт метаболизма, но не выше { $limit }%
reagent-effect-guidebook-forge-stabilize-surgery =
    { $chance ->
        [1] Ускоряет
       *[other] шанс ускорить
    } операции на столе на { $speed }% и снижает боль на { $pain }%

ent-ForgeRegenerinChemistryBottle = бутылочка регенерина
    .desc = { ent-BaseChemistryBottleFilled.desc }
ent-ForgeCoagulinChemistryBottle = бутылочка коагулина
    .desc = { ent-BaseChemistryBottleFilled.desc }
ent-ForgeOrganostatChemistryBottle = бутылочка органостата
    .desc = { ent-BaseChemistryBottleFilled.desc }
ent-ForgeCerebrinChemistryBottle = бутылочка церебрина
    .desc = { ent-BaseChemistryBottleFilled.desc }
ent-ForgeSurgicalStabilizerChemistryBottle = бутылочка хирургического стабилизатора
    .desc = { ent-BaseChemistryBottleFilled.desc }
ent-ForgeRegenerinPill = таблетка регенерина
    .desc = Затягивает царапины и мелкие раны по всему телу. Против тяжёлой раны бесполезна, там нужен шов или хирург.
ent-ForgeRegenerinPillCanister = баночка таблеток регенерина
    .desc = { ent-PillCanister.desc }
ent-ForgeCoagulinPen = коагулин-пен
    .desc = Сдерживает внутреннее кровотечение около 5 минут, чтобы успеть до операционного стола. Не лечит: потом кровь пойдёт снова.
