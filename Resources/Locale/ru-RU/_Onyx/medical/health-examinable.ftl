health-examinable-pain-light = [color=yellow]болит[/color]
health-examinable-pain-strong = [color=orange]сильно болит[/color]
health-examinable-pain-terrible = [color=red]ужасно болит[/color]
health-examinable-pain-agony = [color=crimson]в агонии[/color]
health-examinable-part-title-self = [font size=11][color=DarkGray]Вы осматриваете себя на предмет травм.[/color][/font]
health-examinable-part-title-other = [font size=11][color=DarkGray]Вы осматриваете { $entity } на предмет травм.[/color][/font]
health-examinable-part-summary = [bold]{ CAPITALIZE($part) }[/bold]: { $severity }
health-examinable-part-summary-pain = [bold]{ CAPITALIZE($part) }[/bold]: { $severity }, { $pain }
health-examinable-part-chat-line = [font size=10]{ $summary }[/font]
health-examinable-part-chat-line-details = [font size=10]{ $summary }
    { "    " }[color=Gray]{ $details }[/color][/font]
health-examinable-part-injuries = [color=#B8B8B8]Травмы:[/color] { $types }
health-examinable-part-damage-blunt = ушибы
health-examinable-part-damage-slash = порезы
health-examinable-part-damage-piercing = колотые раны
health-examinable-part-damage-heat = ожоги
health-examinable-part-damage-cold = обморожения
health-examinable-part-damage-shock = электроожоги
health-examinable-part-damage-caustic = химические ожоги
health-examinable-part-severity-none = [color=green]в норме[/color]
health-examinable-part-severity-minor = [color=yellow]лёгкие повреждения[/color]
health-examinable-part-severity-moderate = [color=orange]повреждено[/color]
health-examinable-part-severity-severe = [color=red]тяжёлые повреждения[/color]
health-examinable-part-severity-critical = [color=crimson]изувечено[/color]
health-examinable-part-wound-stabilized = { $count } стабилизированных { $count ->
    [one] рана
    [few] раны
   *[other] ран
}
health-examinable-part-wound-closed = { $count } закрытых { $count ->
    [one] рана
    [few] раны
   *[other] ран
}
health-examinable-part-incision-open = { $count } открытых { $count ->
    [one] разрез
    [few] разреза
   *[other] разрезов
}
health-examinable-part-bleeding = активное кровотечение
wound-examine-fracture-hairline = лёгкая припухлость
wound-examine-fracture-simple = сильный отёк
wound-examine-fracture-displaced = неестественная деформация
wound-examine-fracture-comminuted = раздробленная кость
wound-examine-frame-hairline = мелкие трещины каркаса
wound-examine-frame-simple = глубокие трещины каркаса
wound-examine-frame-displaced = деформация каркаса
wound-examine-frame-comminuted = разрушение каркаса
health-examinable-part-scars = { $count } { $count ->
    [one] шрам
    [few] шрама
   *[other] шрамов
}
