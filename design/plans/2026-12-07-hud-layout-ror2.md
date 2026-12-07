# Mission HUD layout: three RoR2-style options (2026-12-07)

kr0 (2026-12-07 03:40Z, with a Risk of Rain 2 screenshot): move the objectives into one place under the Alert Level meter, as RoR2 lists its Objectives under the difficulty bar; move the scrap counter; cover the minimap and the transitions; use SailOut's looks; three designs; finalize the layout for the next release.

Design only. No game code until kr0 picks. Live page: https://claude.ai/artifact/VHkd2peKEaTmYoqYgATa1d (tabs A, B, C; moments: Uplink splicing, Juggernaut lands, Liberation; a played "relay spliced" transition; zoom buttons for a phone). Mock-ups: `art/hardlight/ui/hud-layout/` (`page-source.html` is the page). Desk question: `q-hud-layout`.

## Today on main

Top left: partner card, effect chips, comms. Top centre: the objective strip (one line and one readout on a paper plate, GDD-D211) with the centre toast lane under it; Convoy, Strike and Sabotage draw their own wide strip (`MissionHud`). Top right: the Alert Level panel (GDD-D234) with the scrap plate under it. Bottom left: bars, powers strip under them (GDD-D253). Bottom centre: the pod chip. Bottom right: the Krew Ears radar, 285 px (GDD-D253). Keep-out rects for world markers: `HudKeepOut`.

## The options

| Piece | A · Dispatch column (recommended) | B · Case file | C · Netsight rail |
| --- | --- | --- | --- |
| Alert Level | Unchanged, top right | Restyled as a State form on paper, red tier stamp | Top right, 400 wide, head of a rail |
| Objectives | One paper box under the panel, same width, every mission kind | Yellow note pinned under the form, letter font | Box at the rail's foot, under the radar |
| Scrap | Top left plate (gear, number) | Top left receipt tab | Top left plate |
| Minimap | Stays bottom right | Stays bottom right | Moves into the rail, 250 px |
| Partner card | Dropped (kr0 2026-12-07, "we don't need this") | Dropped | Dropped |
| Powers | Four tiles under the bars, bottom left (C's tiles, kr0 comment 2026-12-07) | Under the bars | Bottom right tiles, like RoR2's skills |
| Krew transmission | Top left under scrap, slides in, line types on (kr0 comment 2026-12-07) | Taped paper slip under the receipt | As A |
| Calls, toasts | Lane moves up to the strip's old band | Paper slips top centre | As A |
| Juggernaut bar | Top centre; the box folds done rows into "n DONE" | Torn red banner top centre | As A |

The box: an OBJECTIVES head on ink, the current rows in shout type with their readout (relay pips, wave segments, camera pips, zone bar), the next row dim, done rows struck and greyed; at most three rows. A State row (the Juggernaut) is red. Lines stay the game's own words, at most 28 characters, no key names.

## Transitions

- Drop in: after DROP IN the panels deal in from their edges (Alert Level 0.25 s, the box unrolls and writes rows 0.08 s each, scrap pops, bars rise, the radar starts). First Light keeps its own reveal (GDD-D250).
- A step done: tick, a mini stamp (SPLICED, HACKED, HELD) on the row, the row greys and lifts, the next writes in. The big stamp still lands at the reticle.
- Alert Level up: the tier bar scrolls, the panel flashes, a red edge runs down the box and the radar's ripple plays.
- Juggernaut lands: the bar drops in top centre; the box folds done rows.
- Krew transmission: the comms card slides in from the left (0.28 s), the portrait glitches once, the line types on, holds, slides out; one at a time, never over the centre.
- Netsight map: Alert Level and the box stay, the rest fades.
- Extract ready: the last row turns pink, EXTRACT, with the run-out ring; the key pill shows the key.
- Mission end: the deal-in plays back out (0.2 s), then the receipt.

## Recommendation

A. It is the smallest move that does the ask: one column top right for "how bad and what next", scrap top left, the minimap and bars where kr0 accepted them in GDD-D253. It frees the top centre for the world, calls and the Juggernaut bar, and one box replaces Convoy's wide strip. B is the most SailOut but tilted paper reads slower in a fight and needs the most art. C copies RoR2 most closely but moves the radar kr0 just accepted and makes a 620 px rail on the edge where the edge arrows live.

## Notes for the build (after the pick)

- Spooky J's BossFocus line in `Resources/Text/krew-comms.json` says "boss" ("Focus on the boss only!"); player text bans BOSS, so it needs a reword (lore-writer).

- Overlap with fixes on main (2026-12-07 QA small fixes): First Light's three-segment SECURE THE AREA bar moves into the box as is; the key pill still waits for toasts and cards; the strip's dim over a threat (F9) goes when the strip leaves the centre; `HudKeepOut` rects move with the panels (relay markers, U1).
- The hazards and card UI thread is cutting noisy cards; no option adds a card, so the two land in either order.
- Lines that name keys today: `ObjectiveStrip.ExtractEnter` (EXTRACT ▸ ENTER), `ObjectiveStrip.Liberated`, `MissionHud` HOLD E AT THE CONSOLE / CAB. In the box: EXTRACT, WORK THE CONSOLE; keys on the key pill.
- Files a build would claim: `HlHud.cs`, `Runtime/Ui/ObjectiveStrip.cs`, `AlertLevelPanel.cs`, `HudKeepOut.cs`, `ToastLane.cs`, `MissionHud.cs`, `StrikeHud.cs` (owned by the QA thread today; ask first). Views only, no protocol change. A GDD Interface edit (layout) needs kr0's typed OK.
