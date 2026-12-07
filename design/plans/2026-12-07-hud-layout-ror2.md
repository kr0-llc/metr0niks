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

## Build plan (architect, 2026-12-07; kr0 picked A with comments, 04:01Z; GDD-D272)

Views only: no `Sim/`, `Net/`, protocol, goldens or save change. All numbers are canvas px at the 1920x1080 reference (HlHud canvas: overlay, order 10, Expand). "Top" means distance from the top edge; "bottom" from the bottom edge. Prefer moving and re-parenting widgets to rewriting them. The cards (hazards, tips) belong to thread "Fix hazards, card UI and message noise": do not restyle them; only keep them clear of the new panels.

**Player moment.** A pilot drops in and the HUD deals in around the edges: Alert Level and one paper OBJECTIVES box top right, scrap top left, power tiles under the bars. Mid-fight they splice a relay, the row ticks, a small SPLICED stamp hits it and HACK THE UPLINK writes in under it, without the eye leaving the right column. The centre of the screen stays the world, calls and the Juggernaut.

**Fun criteria** (game-feel, build mode):
1. In each mission kind a player can name the next step from the box alone in under 1 s (one current row, shout type, no key names).
2. The centre band (x 670 to 1250, top 0 to 300) holds only calls, toasts, the Juggernaut bar and the reticle; no objective text there.
3. A step done reads as a beat (tick, mini stamp, lift, write-in) inside 0.6 s and never hides the next row.
4. Powers read at a glance: ready cyan, cooling dark with a number; the key cap is always visible.
5. No new panel covers a threat edge arrow, relay marker (U1), the radar, or a card.

**Specialists:** game-feel (build mode, captures from the verifier). narrative-consistency is optional for the reworded comms lines; the lore-writer may polish the BossFocus line after it lands (the wording below is in voice and ships as is).

### Layout numbers (both lists build to these)

| Piece | Anchor | Rect (x, top or bottom, w, h) | Notes |
| --- | --- | --- | --- |
| Alert Level panel | top right | right 40, top 30, w 400, h 150 | `CrackdownStrip.W` 320 → 400; internals derive from W. Re-parent from the scrap root to `combatRoot` |
| OBJECTIVES box | top right | right 40, top 190 (Alert bottom 180 + Gap 10), w 400, h grows to at most 300 (bottom ≤ 490) | Hidden when it has no rows |
| Box head | | h 40, ink `PInk.Ink0`, "OBJECTIVES" Bangers 26 cream `#fbf6ea`, pad 8/16 | |
| Box body | | paper `#fbf6ea`, 4 px ink border, hard shadow (6, -6) ink at 0.9 | Same plate helpers as the strip plate today |
| Current row | | h 44 line (Bangers best fit 24 to 32) + 26 readout + optional 22 sub line (PatrickHandSC 22) | Checkbox 30 px, 4 px ink border, at x 16 |
| Next row | | h 36, Bangers 26, alpha 0.5 | Only one next row |
| Done row | | h 30, Bangers 22, strike line 3 px ink, alpha 0.55 | Folds to "n DONE" when rows > 3 |
| State row | | as current, text and box `HlPalette.GovRed` | The Juggernaut / Warden |
| Extract row | | as current, text pink `#ff4f9a`, run-out bar pink | |
| Scrap plate | top left | x 40, top 30, 230 x 72 | Gunmetal `CrackdownStrip.Plate`, gear 46, number Bangers 46 |
| Comms card | top left | x 40, top 124, 640 x 104 (0.7 while a boss is up) | `CommsCard.At` (40,-384) → (40,-124) |
| Effect chips | bottom left | x 40, bottom 300 upward, 470 x 52 per chip | Out of the top left |
| Vitals bars | bottom left | unchanged: x 40, bottom 138, 490 x 150 | |
| Power tiles | bottom left | first tile x 40, tile bottom 56, 64 x 64, gap 12; key cap 34 high under each, overlapping the tile by 10 (cap bottom 32) | Replace the cast rows |
| Calls / toasts | top centre | centre at top 60 (no boss bar); top 212 while the boss bar is up | Lane rules unchanged (F7) |
| Juggernaut bar | top centre | always docked at top 24, w 820, h 152 | `BossBarPlace.DockTop` |
| Radar | bottom right | unchanged (GDD-D253) | Do not touch `MinimapRadar.cs` |

### IMPLEMENTER items

Files (implementer only): `Runtime/HlHud.cs`, `Runtime/Ui/{ObjectivesBox (new),ObjectiveStrip,AlertLevelPanel,CrackdownMeter,HudKeepOut,ToastLane,Comms,EffectsRow,PartnerCard,ControlHint,NetsightScreen,LoopHud,BossBarPlace,PlayerWords}.cs`, `Runtime/MissionHud.cs`, `StrikeHud.cs` (locate it: referenced unqualified from `Hardlight.Runtime.Mission`), `Resources/Text/krew-comms.json`, tests `Tests/{HardlightHudLayoutTests,HardlightObjectiveStripTests,HardlightUplinkQaSmallTests,HardlightObjectivesBoxTests (new)}.cs` plus any HudKeepOut, Comms or Netsight test class that pins a moved number.

1. **Pure rows (build first).** New `Runtime/Ui/ObjectivesBox.cs` with a pure static `ObjectiveRows.Build(Raid r, Mech local, List<ObjectiveRow> into)`; `ObjectiveRow { RowKind Kind (Current, Next, Done, State, Extract); string Text; StripReadout Readout; string Sub; string StampWord }`. Reuse `ObjectiveStrip` text and `Readout(r)`; no new rule reads beyond what the strip reads today. Rows by kind:
   - Uplink, relays up: Current SPLICE THE RELAYS (6 pips), Next HACK THE UPLINK. Unlocked: Done SPLICE THE RELAYS, Current HACK THE UPLINK, Next HOLD THE ZONE. Charge: Current HOLD THE ZONE (bar). Boss phase: Done rows fold to "n DONE", State DropBossFor(r) (KILL THE JUGGERNAUT / KILL THE WARDEN), Current HOLD THE ZONE or GET IN THE ZONE with the zone charge bar (moved out of the boss bar). Choosing: Extract row EXTRACT with the run-out bar.
   - Liberation: Current HOLD THE BLOCK / GET IN / STATE IN / CLEAR THE WAVE with segments (drop the "· n CAMERAS" suffix from the line); a second Current BREAK THE CAMERAS with camera pips while cameras stand; Liberated → Extract row EXTRACT.
   - First Light: Training → TutLine and its readout; Scout → scout line, Next DESTROY THE CAMERAS; Hunt → DESTROY THE CAMERAS (6 pips), Next SECURE THE AREA; Waves → Done DESTROY THE CAMERAS, Current SECURE THE AREA with **3 segments (F10, unchanged numbers)** or STATE IN / CLEAR THE WAVE / GET IN.
   - Convoy: Current = `MissionHudText.Title(r)` with the stop progress bar and `Chip` as the sub line; a TRUCK row with the armour bar (State colour under 30%); Next = the next stop name.
   - Sabotage / Strike: StrikeHud's pure title and progress, the same way.
   - StampWord: SPLICED, HACKED, HELD, BROKEN, CLEARED, SECURED, DELIVERED.
   Test (`HardlightObjectivesBoxTests`): for a fixture raid per kind and phase, rows match the table; every Text ≤ 28 chars; no row matches the key-name scan (E, ENTER, TAB, RMB, LMB, SHIFT, SPACE, "HOLD E", "▸") or `\bBOSS\b`; at most 3 visible rows plus one fold row; First Light Waves readout is Segments with Count 3; State row only in the Boss phase.
2. **The box view.** In the same file, `ObjectivesBox` (plain class built by HlHud like `AlertLevelPanel`): `Build(RectTransform parent, Font shout, Font letter)`, `Tick(Raid r, Mech local, float dt)`, rect per the layout table. Move the readout widgets (segments with Elite and lock marks, relay pips, camera pips, bar) out of `HlHud.BuildReadout`/`TickReadout` into a per-row readout here (reuse the code, `ObjectiveStrip.SegX/PipX/CamX` with the box's inner width 368). Juicer hooks, public and read-only to views: `Root`, `RowBody(i)` (RectTransform), `RowGroup(i)` (CanvasGroup), `MiniStamp(i)` (hidden Text, cyan `#38e1ff`, 4 px border image, -7°), `EdgeRed` (Image, 6 px wide, full box height on the left edge, alpha 0), `RowsKey` (string of the row texts), `DoneSerial` (int, +1 each time a row turns Done), `FoldCount`, `BottomNow` (current box bottom in canvas px), `Kind(i)`. Test: built at 1920x1080 the box rect is x 1480 to 1880, top 190; width equals the Alert panel's; head text "OBJECTIVES"; State row colour equals GovRed; Extract row colour `#ff4f9a`; box inactive with zero rows; `DoneSerial` rises once when a fixture relay count goes 2 → 3.
3. **Retire the centre strip and old Uplink card.** In `HlHud.cs`, stop building and ticking `wave`, `StripPlate`, the readout and the "Extract" card; set `_HlStripBox` to zero once (or remove its write). Remove the F9 strip dim (`StripFaded`) since the strip is gone; keep the F9 shooter arrows. Keep `ObjectiveStrip` as the text source; `ExtractEnter` becomes "EXTRACT", `Liberated` becomes "LIBERATED · EXTRACT" (or just EXTRACT in the box). Update `HardlightUplinkQaSmallTests` F9 to assert no strip dim (or delete it with a one-line note); F10 moves to the box test. Test: no active node named StripPlate or Extract under the HUD; F7, U1 tests still pass.
4. **Alert Level column.** `CrackdownStrip.W` 320 → 400 in `CrackdownMeter.cs`; check `AlertLevelPanel` internals (LeftW 150, TimerW 152, name window) still fit and widen the name window rather than the number. Re-parent `AlertLevelPanel.Build` to `combatRoot`, anchored top right (-40, -30). On the Netsight map, the Alert panel and the box stay shown; everything else in the HUD hides as today. Test: panel rect x 1480 to 1880, top 30 to 180; with map open the panel and box are active and the scrap plate is not.
5. **Scrap top left.** Move the "Scrap" plate to anchor (0,1), position (40, -30), 230 x 72; gear 46, number Bangers 46. New constants `ScrapX 40, ScrapTop 30, ScrapW 230, ScrapH 72`; drop the `ScrapTop = CrackdownStrip.Top + Head` link. Move the combo under the box: anchored top right, y = -(box BottomNow + 12). Test: rename `Hud_ScrapTopRight` → `Hud_ScrapTopLeft` (rect x 40 to 270, top 30 to 102); `Hud_ComboSitsUnderTheCrackdownAndScrap` → combo sits under the box bottom.
6. **Comms under scrap.** `CommsCard.At` (40, -384) → (40, -124); `TopFor` returns it. Do not change its art, sizes or canvas order (28). Expose `LineSerial` (int, +1 per new line) and `Visible` for the juicer; remove the built-in `Slide` offset only if juicer item 22 replaces it (keep it until then so the build is never motionless; the juicer zeroes it by setting a public `ExternalSlide` flag). `BusyFor` uses the scaled comms width. Test: comms rect top 124, under the scrap plate's bottom 102 with ≥ 20 px gap; clear of the boss bar home and of the box.
7. **Effects bottom left.** `EffectChips` move to bottom-left anchor, x 40, slot 0 bottom 300, slot 1 bottom 362 (52 h + 10 gap); `RectOf(slot)` follows. Test: Effect1 and Effect2 above the vitals' top (288) and below 450; inside the new bottom-left keep-out.
8. **Partner card dropped.** `PartnerCard` never shows its card (keep the edge arrow, NETSIGHT tag and the down banner at y -330). The revive line moves to a box row: when the partner is down, ObjectiveRows adds a State row "REVIVE {NAME}" (≤ 28 chars) at the top. Test: replace `InCoop_ThePartnerCard_HeadsTheTopLeftColumn` with `InCoop_NoPartnerCard` (card inactive) and a rows test for the revive row.
9. **Power tiles.** Replace `BuildCastRow`/`LayoutCast` with tiles: 1 Blackout, 2 Decoy, (3 if fitted), R Trace, RMB Heavy, Q if fitted; 64 x 64, gap 12, from x 40, tile bottom 56; key cap 34 high under each (reuse `ControlHint` caps; RMB cap draws the mouse glyph), overlapping the tile by 10. States: ready = cyan `#38e1ff` tile, name Bangers 17 ink; short of Bandwidth = dark `#2c2a3e` tile with the cost white Bangers 28; cooling (Trace, Q, Heavy charge) = dark tile with seconds left white 28 and a bottom fill. Keep `CastRect()` (now x 40, bottom 32, w = n tiles, h 88), `CastRow`/`CastList` accessors and the training gate `Gate(3, ...)`. TAB cap and VISION ON chip stay at the Bandwidth number. Expose `Tile(i)` RectTransform for the juicer. Test: tiles 64 px, one row, bottom 56, under the vitals' bottom 138, clear of the pod chip; cooldown tile shows a number and no name; existing `CastWords` test updated.
10. **Calls and toasts up.** `ToastY(convoyClock)`: 60 with no boss bar; 212 with the boss bar; under the Convoy race clock when it shows (clock at top 40, toast at 40 + 70 + 10 + ToastH/2). Calls (`LaneKind.Call`) render Bangers 44 orange `#ffad33` with a 3 px ink outline; toasts keep the letter font. Boss bar always docks at `DockTop` 24 (no home spot under the old strip). F7 unchanged. `LoopHud.StripY` follows `ToastY`. Test: toast centre top 60 with no boss, 212 with the boss bar; F7 test green.
11. **Convoy and Strike plates out of the centre.** `MissionHud`: drop the top-centre gunmetal plate (title, chip, progress, armour bars, 10-stamp route strip); the box shows them (item 1). Keep the TRUCK UNDER FIRE bark, the race clock (move to top 40, centre) and the truck arrow. `BoxRect` stops using `PartnerCard.At`. Key-name fix in `MissionHudText.Chip`: "HOLD E AT THE CONSOLE" → "WORK THE CONSOLE", "HOLD E AT THE CAB" → "WORK THE CAB"; "NO PILOT NEAR · GET IN THE RING" (31) → "GET IN THE RING". `StrikeHud`: same move (locate the file; if it draws a top-centre plate, remove it and feed the box). Test: Chip strings ≤ 28 and pass the key scan; no MissionHud plate active in the top-centre band.
12. **Keep-out.** `HudKeepOut.Rects`: top left = scrap + comms (W 40 + 640 + Gap = 690, H 124 + 104 + Gap = 238); top right = Alert + box column (W 400 + 40 + Gap, H = box `BottomNow` + Gap, cap 490 + Gap); the strip band becomes the calls band (half width 290, depth 100, or 240 with the boss bar); bottom left = vitals + tiles + effects (W 530, H = top of the highest effect chip + Gap); radar unchanged. U1 relay markers keep using `Rects`. Update `HudUp`/`BusyFor` to the same rects (drop Partner, Strip, Extract; add Box). Test: the existing U1 tests pass against the new rects; a relay marker at (1700, 250) is pushed out of the column.
13. **Netsight map clear of the column.** `NetsightScreen`: the compass disc (now x 1444 to 1556, top 28 to 140) and the legend cap (right 40, top 390, 210 x 56) overlap the column; move the compass to bottom right (centre x 1880 - 56, bottom 40 + 56, where the radar hides on the map) and the legend cap to the bottom left above the controls card (x 40, bottom 180). Check the `NetsightVaults`/`NetsightRelays` counters on flapRight stay left of x 1460. Test: no Netsight node rect intersects the column rect (x 1460 to 1920, top 0 to 500) at 1920x1080 and at 1280x720.
14. **Words.** In `krew-comms.json`: BossFocus (spooky-j) → "Focus the Juggernaut! Crack its weak point and the rest drop with it." (note: "kr0 2026-12-07: reworded, no BOSS in player text, GDD-D272"); stale map-key lines since GDD-D267 (map M, vision Tab): NetsightReady v1 "Press TAB for Netsight" → "Netsight's up. Look before you walk.", v3 drop "TAB." ; VaultNearby "TAB shows it" → "Netsight shows it"; LibCamsNudge v3 → "Netsight shows them"; VaultRemind v2 → "Netsight, find a vault". `CommsLines` fallbacks: InReach "Hold E. Patch us in." → "Patch us in."; PickupLit drop "hold E"; TicksInbound drop "right mouse". `HlHud.ShowEnd` "Five waves held" and the title card's "survive five waves" → the mission's own end words (`PlayerWords`) or remove if unused. `PlayerWords.DestroyedLost` "the climb starts over" → check against the GDD death rule and reword to it. Threat edge arrows in `HlHud.Arrows()` use `HlPalette.GovRed` (marked ones orange as today), not crew pink. Add `ObjectivesBox.cs`, `MissionHud.cs`, `StrikeHud.cs`, `Comms.cs`, `krew-comms.json` to the `Scanned` and `BossScanned` lists. Test: the word scan passes with the new files; a BossFocus test asserts no `\bBOSS\b` (case-insensitive "boss" too) and no key name.
15. **Key pill for extract.** `ControlHint.Cap` gains `Use` (KeyMap `Act.Use`) and the extract key; the pill shows "EXTRACT" with the cap at the Extract row's moment (pill rule unchanged: only when `Lane.Free`, F7). Test: in Choosing the pill shows the extract cap and the box row text is exactly "EXTRACT".

### Audit findings (folded into the items above)

| File | Problem | Fix (item) |
| --- | --- | --- |
| `Ui/ObjectiveStrip.cs` | `ExtractEnter` "EXTRACT ▸ ENTER", `Liberated` "… EXTRACT ▸ ENTER" name a key | 3, 15 |
| `MissionHud.cs` | "HOLD E AT THE CONSOLE/CAB" names a key; "NO PILOT NEAR · GET IN THE RING" is 31 chars; gunmetal plate in the centre, not paper | 11 |
| `krew-comms.json` | BossFocus says "boss"; four lines name TAB as the map key (stale since GDD-D267) | 14 |
| `Ui/Comms.cs` | Fallbacks name keys ("Hold E", "hold E", "right mouse") | 14 |
| `HlHud.cs` | Threat edge arrows in crew pink; `ShowEnd` "Five waves held" and title "survive five waves" are stale | 14 |
| `Ui/PlayerWords.cs` | `DestroyedLost` "the climb starts over" may be stale | 14 |
| `Ui/NetsightScreen.cs` | Compass disc and legend cap sit where the column now stays on the map | 13 |
| `Ui/HudKeepOut.cs`, `HlHud.BusyFor` | Rects follow the old panels (partner, strip, extract card) | 12 |
| `Ui/ReportScreen.cs`, `Ui/PauseScreen.cs` | Paper and ink already; no change | none |
| Garage, settings, splash, `HlPodHud`, `HlFeelHud` | Not read by the architect (no search tools); implementer runs the key-name and BOSS scan over them and fixes plain word hits only, else notes them for the next slice | 14 |

### JUICER items

Files (juicer only, all new except the mount line): `Runtime/Feel/HudDealFeel.cs`, `Runtime/Feel/ObjectivesBoxFeel.cs`, `Runtime/Feel/CommsSlideFeel.cs`, `Runtime/Feel/HudFeel.cs` (mount the three; extend `HudMotion` with their pure numbers), test `Tests/HardlightHudDealFeelTests.cs`. Reads the implementer's public hooks only; never writes text, colours or layout numbers; never `Sim/`.

16. **Drop-in deal-in** (`HudDealFeel`): after DROP IN (not in First Light, which keeps GDD-D250's reveal): Alert panel slides in from +440 px x over 0.25 s ease-out; box head unrolls (scale y 0 → 1, 0.15 s) then rows write in 0.08 s apart (alpha and x +24 → 0); scrap plate pops (scale 0.6 → 1.08 → 1, 0.2 s); vitals rise from -60 px y (0.2 s); tiles deal in left to right 0.05 s apart. Mission end: the same, reversed, 0.2 s total, before the receipt shows. Reduced effects: alpha fades only, same timings. Test: `HudMotion.Deal(t)` numbers at 0, mid, end; deal-out total ≤ 0.2 s; reduced mode has zero offset.
17. **Step done** (`ObjectivesBoxFeel`, on `DoneSerial` change): tick draws in the checkbox (0.1 s), `MiniStamp(i)` shows the row's StampWord at scale 2.2 → 1 in 0.18 s with a 2 px shake, row alpha → 0.55 and y -6 px over 0.35 s, the next row lifts -4 px and writes in. The big stamp at the reticle stays as built. Test: `HudMotion.StampScale(0)` = 2.2, `(0.18)` = 1; lift ends at -6 by 0.35 s; whole beat ≤ 0.6 s.
18. **Alert Level up**: on the panel's level change (`AlertLevelBeat` precedent), run `EdgeRed` from the box top to its bottom in 0.3 s (fill or y-scale), hold 0.2 s, fade 0.3 s. The radar's own ripple already plays. Test: edge alpha curve numbers.
19. **Juggernaut lands**: on `FoldCount` rising, done rows squash (scale y 1 → 0, 0.2 s) into the "n DONE" row, which pops (1.15 → 1); the State row slams in (x +40 → 0, 0.15 s) red. Test: fold timings.
20. **Extract ready**: the Extract row pulses (scale 1 → 1.04, 0.8 s period) until taken; reduced effects: no pulse.
21. **Netsight map**: on map open/close the hidden pieces fade 0.15 s (the implementer's SetShown stays the truth; the juicer only fades CanvasGroups it is given).
22. **Comms slide** (`CommsSlideFeel`, on `LineSerial`): sets `CommsCard.ExternalSlide`, slides from x -680 to 40 in 0.28 s ease-out, portrait glitch once (0.12 s, 2 frames offset ±4 px), line types on at 40 chars/s, holds as today, slides out 0.2 s. One at a time (existing queue). Reduced effects: fade. Test: slide x at 0 and 0.28 s; type-on count after 0.5 s.

### Order and done

Implementer 1 → 2 → 3 → 4 → 5 → 6 → 12 → 9 → 10 → 11 → 7 → 8 → 13 → 14 → 15, `npm run utest -- --changed` after 2, 9 and 15; then juicer 16 to 22; one reviewer round; verifier `npm test`, `utest --changed`, `utest --final` once, captures at 1920x1080 and 1280x720 of: Uplink splicing, Juggernaut up, Liberation, First Light waves, Convoy, Netsight map open; game-feel build mode on those captures. Done when tests pass and game-feel is not `block`.
