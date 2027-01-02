# Forge-Change: Russian names for the Wolfgate guidebook entries.
guide-entry-wg-common-writ = Общий свод

# Forge-Change: Russian translation of _WG/Bench/bench.ftl.
wg-bench-program-name = Скамья
wg-bench-terminal-title = Терминал Скамьи
wg-bench-stamp = Скамья Целестина
wg-bench-tab-ticket = Квитанция
wg-bench-tab-ledger = Реестр
wg-bench-tab-laws = Законы
wg-bench-field-offender = Нарушитель
wg-bench-field-ship = Судно
wg-bench-field-ship-placeholder = Необязательно
wg-bench-field-notes = Примечания
wg-bench-field-notes-placeholder = Необязательно
wg-bench-no-one-near = Рядом никого нет
wg-bench-heading-ordinances = Изданные правила
wg-bench-heading-custom = Другие обвинения
wg-bench-none = Нет.
wg-bench-custom-title = Обвинение
wg-bench-custom-fine = Штраф
wg-bench-custom-add = Добавить
wg-bench-remove = Убрать
wg-bench-law-range = { $level }, { $min }-{ $max }
wg-bench-charge-line = { $title } ({ $level }): { $fine }
wg-bench-summary-empty = Отметьте обвинения.
wg-bench-summary = { $count ->
    [one] { $count } обвинение
    [few] { $count } обвинения
   *[other] { $count } обвинений
}: { $total } тал, { $level }
wg-bench-summary-capped = {" "}(предел)
wg-bench-issue = Выписать квитанцию
wg-bench-issued = Квитанция №{ $number } выписана.
wg-bench-ledger-empty = В этом раунде квитанций нет.
wg-bench-ledger-pick = Выберите квитанцию.
wg-bench-ledger-row = №{ $number } { $name }: { $total } тал, { $status }{ $owed ->
    [0] {""}
   *[other] , долг { $owed }
}
wg-bench-ledger-head = [bold]Квитанция №{ $number }[/bold], { $name }, судья: { $judge }
wg-bench-ledger-ship = Судно: { $ship }
wg-bench-ledger-money = Штраф { $total }, взыскано { $paid }, долг { $owed }. { $status }.
wg-bench-ledger-deadline = Розыск через { $minutes } мин, если долг не погасят.
wg-bench-ledger-notes = Примечания: { $notes }
wg-bench-pardon = Помиловать
wg-bench-pardon-confirm = Подтвердить помилование
wg-bench-pardon-done = Помилование по квитанции №{ $number } оформлено.
wg-bench-status-paid = Оплачено
wg-bench-status-owing = Есть долг
wg-bench-status-overdue = Просрочено
wg-bench-status-outlawed = Вне закона
wg-bench-status-pardoned = Помилование
wg-bench-laws-preamble = [bold]Общий свод Скамьи[/bold]
wg-bench-laws-preamble-text = [italic]Писано рукой Скамьи Целестина. Обязателен для каждой души в пределах якорей и за ними. Незнание Свода не служит оправданием.[/italic]
wg-bench-law-entry = [bold]{ $name }[/bold] ({ $penalty }): { $text }
wg-bench-ordinance-entry = [bold]{ $name }[/bold] ({ $penalty }): { $text } [color=gray]Кем издано: { $by }.[/color]
wg-bench-penalty-fine = { $level }, { $fine }
wg-bench-post-heading = Издать правило
wg-bench-post-title = Название
wg-bench-post-text = Что запрещено
wg-bench-post = Издать
wg-bench-error-not-judge = Это может сделать только Скамья.
wg-bench-error-range = Нарушитель должен стоять прямо перед вами.
wg-bench-error-self = Нельзя выписать квитанцию самому себе.
wg-bench-error-no-account = У нарушителя нет счёта, с которого можно взять штраф.
wg-bench-error-no-charges = Отметьте хотя бы одно обвинение.
wg-bench-ticket-head = [head=2]Скамья Целестина[/head]
wg-bench-ticket-number = [bold]Квитанция №{ $number }[/bold]
wg-bench-ticket-offender = Нарушитель: { $name }
wg-bench-ticket-ship = Судно: { $ship }
wg-bench-ticket-judge = Судья: { $name }, время: { $time }
wg-bench-ticket-charge = - { $title } ({ $level }): { $fine } тал
wg-bench-ticket-total = [bold]Штраф: { $total } тал. Наказание: { $level }.[/bold]
wg-bench-ticket-capped = Сумма по обвинениям: { $uncapped } тал. Применён предел, установленный Скамьёй.
wg-bench-ticket-paid = Списано с вашего счёта: { $paid } тал. Долг: { $owed } тал.
wg-bench-ticket-debt = Долг удерживают из вашего заработка. Если он не погашен через { $minutes } мин или превышает предел Скамьи, вас объявят в розыск.
wg-bench-ticket-outlawry = Вы объявлены вне закона. Любой гражданин может доставить вас к Скамье.
wg-bench-ticket-notes = Примечания: { $notes }
wg-bench-notify = Квитанция Скамьи №{ $number }: с вашего счёта списано { $paid } тал, долг { $owed }.
wg-bench-notify-outlawry = Квитанция Скамьи №{ $number }: вы объявлены вне закона.
wg-bench-garnished = Из вашего заработка в счёт долга перед Скамьёй удержано { $amount } тал. Остаток долга: { $owed }.
wg-bench-now-wanted = Скамья объявила вас в розыск.
wg-bench-pardoned = Помилование по квитанции Скамьи №{ $number }. Вам возвращено { $amount } тал.
wg-bench-history-ticket = Квитанция Скамьи №{ $number }: { $charges }. Штраф { $total }, взыскано { $paid }.
wg-bench-history-pardon = Помилование по квитанции Скамьи №{ $number }.
wg-bench-wanted-debt = Долг перед Скамьёй: { $owed } тал.
wg-bench-wanted-outlaw = Объявление вне закона по квитанции Скамьи №{ $number }.
wg-bench-warrant-author = Скамья Целестина
wg-bench-warrant-description = { $name } вне закона по решению Скамьи: { $charges }.
wg-bench-warrant-paid = Получена награда Скамьи. Цель: { $name }. Вам выплачено { $amount } тал.
