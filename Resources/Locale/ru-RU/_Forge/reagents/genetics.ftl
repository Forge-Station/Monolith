reagent-desc-gene-primer = Мутная затравка. На этикетке только название ветви.
reagent-desc-nucleotide = Прозрачная жидкость. На стекле две буквы.

reagent-name-gene-primer-physical = затравка «Физическая»
reagent-name-gene-primer-vision = затравка «Зрение»
reagent-name-gene-primer-metabolism = затравка «Метаболизм»
reagent-name-gene-primer-neural = затравка «Нервная»
reagent-name-gene-primer-adaptation = затравка «Адаптация»
reagent-name-gene-primer-morphology = затравка «Морфология»

reagent-name-nucleotide-aa = звено AA
reagent-name-nucleotide-cc = звено CC
reagent-name-nucleotide-gg = звено GG
reagent-name-nucleotide-tt = звено TT
reagent-name-nucleotide-ff = звено FF
reagent-name-nucleotide-et = звено ET
reagent-name-nucleotide-he = звено HE
reagent-name-nucleotide-cg = звено CG
reagent-name-nucleotide-at = звено AT
reagent-name-nucleotide-ta = звено TA
reagent-name-nucleotide-ga = звено GA
reagent-name-nucleotide-tc = звено TC
reagent-name-nucleotide-bd = звено BD

reagent-effect-guidebook-genome-primer = { $chance ->
    [1] Садится на ветвь «{$branch}» и отматывает запись
    *[other] сесть на ветвь «{$branch}» и отмотать запись
}
reagent-effect-guidebook-genome-write = { $chance ->
    [1] Вписывает {$codon} следом по выбранной ветви
    *[other] вписать {$codon} следом по выбранной ветви
}

reagent-name-gene-polymerase = репликаза
reagent-desc-gene-polymerase = Холодная, чуть тягучая. Большая доза жжёт клетки.

reagent-name-gene-restriction = гемореза
reagent-desc-gene-restriction = Светящаяся и горькая.

reagent-name-gene-ligase = сшиваза
reagent-desc-gene-ligase = Мутно-зелёная, аптечная на вкус.

reagent-name-gene-nuclease = вытрава
reagent-desc-gene-nuclease = Пузырится и горчит.

reagent-effect-guidebook-genome-mutate = { $chance ->
    [1] Надрезает запись и может проявить готовый ген
    *[other] надрезать запись и, возможно, проявить готовый ген
}
reagent-effect-guidebook-genome-polymerase = { $chance ->
    [1] Достраивает запись, если совпали первые { $primer } знака
    *[other] достроить запись, если совпали первые { $primer } знака
}
reagent-effect-guidebook-genome-restrict = { $chance ->
    [1] Режет один совпавший знак в крови
    *[other] резать один совпавший знак в крови
}
reagent-effect-guidebook-genome-ligase = { $chance ->
    [1] Проявляет одну уже вписанную запись
    *[other] проявить одну уже вписанную запись
}
reagent-effect-guidebook-genome-nuclease = { $chance ->
    [1] Снимает один активный ген, сначала порчу
    *[other] снять один активный ген, сначала порчу
}

reagent-name-restrict-enzyme-1 = витреаза
reagent-name-restrict-enzyme-2 = умбраза
reagent-name-restrict-enzyme-3 = охраза
reagent-name-restrict-enzyme-4 = аураза
reagent-desc-restrict-enzyme-1 = Горький фермент. Режет пробу и носитель по метке AA.
reagent-desc-restrict-enzyme-2 = Горький фермент. Режет пробу и носитель по метке CG.
reagent-desc-restrict-enzyme-3 = Горький фермент. Режет пробу и носитель по метке TT.
reagent-desc-restrict-enzyme-4 = Горький фермент. Режет пробу и носитель по метке GA.
