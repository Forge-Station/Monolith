wf-mapping-tools-pipes-nothing = Nothing to change: the pipes there already connect that way and are that colour.
wf-mapping-tools-pipes-all-skipped = {$skipped ->
    [one] That cell already has a pipe.
   *[other] Those {$skipped} cells already have pipes.
} Turn on Replace to rebuild them.
wf-mapping-tools-pipes-all-blocked = {$blocked ->
    [one] A device or a stack of pipes is in the way there.
   *[other] Devices or stacks of pipes are in the way on those {$blocked} cells.
} They're never rebuilt.
wf-mapping-tools-pipes-all-skipped-blocked = Nothing laid: {$skipped} {$skipped ->
    [one] cell already has a pipe
   *[other] cells already have pipes
} (turn on Replace to rebuild them) and {$blocked} {$blocked ->
    [one] cell holds a device
   *[other] cells hold devices
}.
wf-mapping-tools-pipes-laid-skipped = Laid {$laid} {$laid ->
    [one] pipe
   *[other] pipes
}; {$skipped} {$skipped ->
    [one] cell already had a pipe
   *[other] cells already had pipes
} (turn on Replace to rebuild them).
wf-mapping-tools-pipes-laid-blocked = Laid {$laid} {$laid ->
    [one] pipe
   *[other] pipes
}; {$blocked} {$blocked ->
    [one] cell holds a device and was
   *[other] cells hold devices and were
} left alone.
wf-mapping-tools-pipes-laid-skipped-blocked = Laid {$laid} {$laid ->
    [one] pipe
   *[other] pipes
}; {$skipped} {$skipped ->
    [one] cell already had a pipe
   *[other] cells already had pipes
} (turn on Replace to rebuild them) and {$blocked} {$blocked ->
    [one] cell holds a device
   *[other] cells hold devices
}.
