# Game feel: Uplink relays build (GDD-D167), the fun gate

**Verdict: concerns** (build mode). Request `2026-11-22-uplink-relays-build`, change `8c3db099`. Not `block`: nothing scores 0 on readable, responsive or fair. Not `pass`: the evidence is five god + freeze stills on one alert-1 seed, so every timing criterion is on paper.

Rubric (slice): readable 1, responsive 2, satisfying 1, on-theme 2, fair 1.

## What landed (from the plan report)

The plan's GF-1 to GF-11 are built: per-pilot hunter cap 6 on the walk with a shed, loop cap +250 m, wave-3 nudge with an insertion-side relay, SPLICE RELAYS n OF N (laid as a cover card over HlHud's strip), no Roof at alert 1, notched ring + "n% KEPT" + latch click, alert 3 any 2 of 3, splice card + beacon segment + UPLINK OPEN, 12 m from vault doors, RELAY MOVED + ghost.

Seen in the captures: `splice-prompt-kept.png` reads at once ("HOLD E · SPLICE RELAY · 48% KEPT", HUD ring and mast ring both half full, splicing at wave 1 works). `uplink-open.png` is a clean payoff: column back to cyan, GET TO THE UPLINK 110 M, trail laid. Grey-red vs cyan beacon reads at range.

## Medium

- **GF-1 Locked terminal still looks open.** HlHud keeps its cyan terminal glyph and grey HOLD E ring while locked (BOARD juicer open item 1); in `locked-beacon-objective.png` the terminal glyph is the same cyan antenna as the RELAY 122 M marker. Land the two-line HlHud change (`Strip` returns `RelayFeel.Objective`, `ArrowShown` false, no HOLD E ring while `RelaysLocked`); until then tint the glyph grey-red.
- **GF-2 The 45 to 90 s walk is unmeasured.** At 8 m/s the extra walk is ~12 s (adjacent) to ~31 s (cap 250 m), ~41 s relaxed, plus 6 s of splicing; the rest is guard fights (2 drones, 1 to 4 responses a site), which no log shows. Time solo alert-1 (last vs wave-4 lulls) and co-op alert-3 on near, mid and cap seeds; LoopCap 250 to 200 if a cap seed runs over 90 s. `TheLoop_StaysUnderItsCap` checks 20 seeds; the plan said 60.
- **GF-3 Netsight cannot price the order.** Guards post only at 60 m (`PostR`), so from the drop the map shows bare relays; the alert-3 any-2-of-3 pick (roof jet, pocket fight, under-deck) is blind to the walker. View-only fix: a guard chip per relay from the drop (2 DRONES, + WALKER from alert 3).

## Low

- **GF-4 Netsight clutter.** A drone icon covers the Pocket chip ("RELAY · [drone]CKET"); VAULT 159 M overlaps its chevrons. Chips above the enemy layer.
- **GF-5 Beacon segment not legible.** In `locked-beacon-far.png` the one lit segment is a pale block at the column base behind the reticle. Collars above 12 m, wider than the column, ink outline.
- **GF-6 Three beats tested, not seen.** First Light nudge + 8 s pulse, E at the locked terminal, RELAY MOVED. Capture them; Krew lines still owed.

## Fun criteria

| Criterion | Grade | Basis |
| --- | --- | --- |
| Left last adds 45 to 90 s; ~0 in wave-4 lulls | plausible, unmeasured (GF-2) | on paper |
| Order a real choice | alert 3 yes in rules; blind on the map (GF-3); alert 1-2 sequence only | on paper |
| Kept progress reads at a glance | yes | capture |
| Locked terminal never strands a new pilot | mostly; mixed glyph and HOLD E ring (GF-1) | capture |
| First Light: both relays under 2 min | not graded (GF-6) | none |
| Co-op split faster, never a trap | cap 6 + shed tested in EditMode; not played | on paper |
| A moved relay says so | built and tested; not seen (GF-6) | on paper |

## To pass

Fix GF-1, then one played solo alert-1 walk and one co-op alert-3 split with timestamps (wave-4 clear to activation, hunters per pilot) and captures of GF-6's three beats. With those inside the criteria and GF-1 fixed, this goes to pass.

## Not checked

Played feel at either alert; co-op hunters per pilot; Roof perch jet feel; guard post cue at 60 m; splice payoff in motion; relay guard Bandwidth pay vs GDD-D169 (architect, exploit-hunter); the pre-existing `Hud_ReticleUnchanged` failure. RAG queries still wanted: `lore:ask "relay mast Uplink node"`, `art:find "Uplink beacon tower"`.
