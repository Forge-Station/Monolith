reagent-desc-gene-primer = A cloudy seed. The label only names a branch.
reagent-desc-nucleotide = A clear liquid. Two letters on the glass.

reagent-name-gene-primer-physical = "Physical" seed
reagent-name-gene-primer-vision = "Vision" seed
reagent-name-gene-primer-metabolism = "Metabolism" seed
reagent-name-gene-primer-neural = "Neural" seed
reagent-name-gene-primer-adaptation = "Adaptation" seed
reagent-name-gene-primer-morphology = "Morphology" seed

reagent-name-nucleotide-aa = link AA
reagent-name-nucleotide-cc = link CC
reagent-name-nucleotide-gg = link GG
reagent-name-nucleotide-tt = link TT
reagent-name-nucleotide-ff = link FF
reagent-name-nucleotide-et = link ET
reagent-name-nucleotide-he = link HE
reagent-name-nucleotide-cg = link CG
reagent-name-nucleotide-at = link AT
reagent-name-nucleotide-ta = link TA
reagent-name-nucleotide-ga = link GA
reagent-name-nucleotide-tc = link TC
reagent-name-nucleotide-bd = link BD

reagent-effect-guidebook-genome-primer = { $chance ->
    [1] Settles on the {$branch} branch and rewinds the record
    *[other] settle on the {$branch} branch and rewind the record
}
reagent-effect-guidebook-genome-write = { $chance ->
    [1] Writes {$codon} next along the chosen branch
    *[other] write {$codon} next along the chosen branch
}

reagent-name-gene-polymerase = replicase
reagent-desc-gene-polymerase = Cold and slightly thick. A large dose burns cells.

reagent-name-gene-restriction = hemorese
reagent-desc-gene-restriction = Glowing and bitter.

reagent-name-gene-ligase = splicease
reagent-desc-gene-ligase = Cloudy green, and it tastes like a dispensary.

reagent-name-gene-nuclease = leach
reagent-desc-gene-nuclease = It bubbles and tastes bitter.

reagent-effect-guidebook-genome-mutate = { $chance ->
    [1] Nicks the record and may express a finished gene
    *[other] nick the record and maybe express a finished gene
}
reagent-effect-guidebook-genome-polymerase = { $chance ->
    [1] Extends a record whose first { $primer } marks already match
    *[other] extend a record whose first { $primer } marks already match
}
reagent-effect-guidebook-genome-restrict = { $chance ->
    [1] Cuts one matching mark in the blood
    *[other] cut one matching mark in the blood
}
reagent-effect-guidebook-genome-ligase = { $chance ->
    [1] Expresses one record already written in
    *[other] express one record already written in
}
reagent-effect-guidebook-genome-nuclease = { $chance ->
    [1] Strips one active gene, spoilage first
    *[other] strip one active gene, spoilage first
}

reagent-name-restrict-enzyme-1 = vitrease
reagent-name-restrict-enzyme-2 = umbrase
reagent-name-restrict-enzyme-3 = ochrase
reagent-name-restrict-enzyme-4 = aurase
reagent-desc-restrict-enzyme-1 = A bitter enzyme. Cuts samples and carriers at the AA mark.
reagent-desc-restrict-enzyme-2 = A bitter enzyme. Cuts samples and carriers at the CG mark.
reagent-desc-restrict-enzyme-3 = A bitter enzyme. Cuts samples and carriers at the TT mark.
reagent-desc-restrict-enzyme-4 = A bitter enzyme. Cuts samples and carriers at the GA mark.
