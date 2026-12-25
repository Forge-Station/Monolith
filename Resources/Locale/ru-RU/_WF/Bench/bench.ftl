# Forge-Change: Russian names for the Wolfgate guidebook entries.
guide-entry-wf-common-writ = Общий свод

# Forge-Change: Russian translation of _WF/Bench/bench.ftl.
wf-bench-program-name = Скамья
wf-bench-terminal-title = Терминал Скамьи
wf-bench-stamp = Скамья Целестина
wf-bench-tab-ticket = Квитанция
wf-bench-tab-ledger = Реестр
wf-bench-tab-laws = Законы
wf-bench-field-offender = Нарушитель
wf-bench-field-ship = Судно
wf-bench-field-ship-placeholder = Необязательно
wf-bench-field-notes = Примечания
wf-bench-field-notes-placeholder = Необязательно
wf-bench-no-one-near = Рядом никого нет
wf-bench-heading-ordinances = Изданные правила
wf-bench-heading-custom = Другие обвинения
wf-bench-none = Нет.
wf-bench-custom-title = Обвинение
wf-bench-custom-fine = Штраф
wf-bench-custom-add = Добавить
wf-bench-remove = Убрать
wf-bench-law-range = { $level }, { $min }-{ $max }
wf-bench-charge-line = { $title } ({ $level }): { $fine }
wf-bench-summary-empty = Отметьте обвинения.
wf-bench-summary = { $count ->
    [one] { $count } обвинение
    [few] { $count } обвинения
   *[other] { $count } обвинений
}: { $total } тал, { $level }
wf-bench-summary-capped = {" "}(предел)
wf-bench-issue = Выписать квитанцию
wf-bench-issued = Квитанция №{ $number } выписана.
wf-bench-ledger-empty = В этом раунде квитанций нет.
wf-bench-ledger-pick = Выберите квитанцию.
wf-bench-ledger-row = №{ $number } { $name }: { $total } тал, { $status }{ $owed ->
    [0] {""}
   *[other] , долг { $owed }
}
wf-bench-ledger-head = [bold]Квитанция №{ $number }[/bold], { $name }, судья: { $judge }
wf-bench-ledger-ship = Судно: { $ship }
wf-bench-ledger-money = Штраф { $total }, взыскано { $paid }, долг { $owed }. { $status }.
wf-bench-ledger-deadline = Розыск через { $minutes } мин, если долг не погасят.
wf-bench-ledger-notes = Примечания: { $notes }
wf-bench-pardon = Помиловать
wf-bench-pardon-confirm = Подтвердить помилование
wf-bench-pardon-done = Помилование по квитанции №{ $number } оформлено.
wf-bench-status-paid = Оплачено
wf-bench-status-owing = Есть долг
wf-bench-status-overdue = Просрочено
wf-bench-status-outlawed = Вне закона
wf-bench-status-pardoned = Помилование
wf-bench-laws-preamble = [bold]Общий свод Скамьи[/bold]
wf-bench-laws-preamble-text = [italic]Писано рукой Скамьи Целестина. Обязателен для каждой души в пределах якорей и за ними. Незнание Свода не служит оправданием.[/italic]
wf-bench-law-entry = [bold]{ $name }[/bold] ({ $penalty }): { $text }
wf-bench-ordinance-entry = [bold]{ $name }[/bold] ({ $penalty }): { $text } [color=gray]Кем издано: { $by }.[/color]
wf-bench-penalty-fine = { $level }, { $fine }
wf-bench-post-heading = Издать правило
wf-bench-post-title = Название
wf-bench-post-text = Что запрещено
wf-bench-post = Издать
wf-bench-error-not-judge = Это может сделать только Скамья.
wf-bench-error-range = Нарушитель должен стоять прямо перед вами.
wf-bench-error-self = Нельзя выписать квитанцию самому себе.
wf-bench-error-no-account = У нарушителя нет счёта, с которого можно взять штраф.
wf-bench-error-no-charges = Отметьте хотя бы одно обвинение.
wf-bench-ticket-head = [head=2]Скамья Целестина[/head]
wf-bench-ticket-number = [bold]Квитанция №{ $number }[/bold]
wf-bench-ticket-offender = Нарушитель: { $name }
wf-bench-ticket-ship = Судно: { $ship }
wf-bench-ticket-judge = Судья: { $name }, время: { $time }
wf-bench-ticket-charge = - { $title } ({ $level }): { $fine } тал
wf-bench-ticket-total = [bold]Штраф: { $total } тал. Наказание: { $level }.[/bold]
wf-bench-ticket-capped = Сумма по обвинениям: { $uncapped } тал. Применён предел, установленный Скамьёй.
wf-bench-ticket-paid = Списано с вашего счёта: { $paid } тал. Долг: { $owed } тал.
wf-bench-ticket-debt = Долг удерживают из вашего заработка. Если он не погашен через { $minutes } мин или превышает предел Скамьи, вас объявят в розыск.
wf-bench-ticket-outlawry = Вы объявлены вне закона. Любой гражданин может доставить вас к Скамье.
wf-bench-ticket-notes = Примечания: { $notes }
wf-bench-notify = Квитанция Скамьи №{ $number }: с вашего счёта списано { $paid } тал, долг { $owed }.
wf-bench-notify-outlawry = Квитанция Скамьи №{ $number }: вы объявлены вне закона.
wf-bench-garnished = Из вашего заработка в счёт долга перед Скамьёй удержано { $amount } тал. Остаток долга: { $owed }.
wf-bench-now-wanted = Скамья объявила вас в розыск.
wf-bench-pardoned = Помилование по квитанции Скамьи №{ $number }. Вам возвращено { $amount } тал.
wf-bench-history-ticket = Квитанция Скамьи №{ $number }: { $charges }. Штраф { $total }, взыскано { $paid }.
wf-bench-history-pardon = Помилование по квитанции Скамьи №{ $number }.
wf-bench-wanted-debt = Долг перед Скамьёй: { $owed } тал.
wf-bench-wanted-outlaw = Объявление вне закона по квитанции Скамьи №{ $number }.
wf-bench-warrant-author = Скамья Целестина
wf-bench-warrant-description = { $name } вне закона по решению Скамьи: { $charges }.
wf-bench-warrant-paid = Получена награда Скамьи. Цель: { $name }. Вам выплачено { $amount } тал.
