# Review: HUD layout A (GDD-D272), branch `claude/project-thread-svdzb5`

Reviewer, 2026-12-07. One round. Scope: `git diff origin/main...HEAD` (48 files) against `design/plans/2026-12-07-hud-layout-ror2.md` (design and Build plan), GDD-D272, the A mock-ups (`art/hardlight/ui/hud-layout/a-*.jpg`, `page-source.html`), kr0's page comments (no partner card; small power tiles under the bars; Krew transmission top left under scrap) and the folded reports db45382b and 96e99329. The code is not compiled. I found no likely compile errors in the files I read (overloads, `Color`/`Color32`, the removed `HudUp` fields, the removed HlHud readers and the test helpers all resolve). Unity tests were not run.

## Verdict

The layout matches the pick. The right column (Alert Level 400 wide at top 30, the box at top 190, 40 px in), scrap top left, comms under it, power tiles under the bars, chips over the bars, the calls lane up top, the partner card gone (its arrow, tag, banner and a REVIVE row kept) and the Netsight corners moved all match the plan's numbers. Co-op determinism is untouched: there is no `Sim/`, `Net/`, protocol or golden change, and the box only reads `Raid`. The juicer's `UiNudge` rebases on any HUD rewrite and restores only its own writes, so it does not fight the box's layout. Reduced effects are honoured in the box (lock pulse, paused bar), the deal, the step beat, the fold and the comms slide.

Six must-fix items remain. The biggest is that the box does not know GDD-D265's quiet Uplink ending, which landed on main the same day (protocol 142). Each Uplink mission now ends with the box saying GET READY, and in co-op the EXTRACTING countdown has no place on the screen.

## Must-fix (one fix pass)

**M1. The Uplink rows ignore GDD-D265 (the quiet ending). The box shows GET READY through the whole ending, and the EXTRACTING countdown is lost.**
- Where: `Runtime/Ui/ObjectivesBox.cs:72-101` (`ObjectiveRows.Uplink`).
- `ExtractPhase.Secure` has no case, so it falls to `default:` (line 98). `RelaysShown` is false after the hack and `Raid.Wave` stays 0 in an Uplink raid, so the row reads GET READY with no readout.
- On main the strip said HOLD E TO EXTRACT or EXTRACTING n over the pink hold bar (`ObjectiveStrip.cs:193`, `:233`). That was the only place the co-op shared countdown ("EXTRACTING 5 on every HUD", GDD-D265 (4)) showed. The hold ring shows only while `ExtractArmed`.
- The Boss case (line 92) also adds a Current HOLD THE ZONE / GET IN THE ZONE row with the zone bar. Since D265, `Raid.Charging` is false in every Uplink raid (`Sim/RaidExtract.cs:42`, `QuietEnd`), so the row tells the pilot to stand in a zone that charges nothing, over a bar stuck at 0.
- Approach's Next row (line 84) says HOLD THE ZONE, which is also stale. The plan's row table predates D265.
- Fix, when `r.QuietEnd`:
  - Approach: Next = `ExtractHud.DropBossFor(r)`, or no Next row.
  - Boss: the done rows (folded) plus the State row only, with no zone row.
  - New `case ExtractPhase.Secure`: the done rows fold (the boss row Done, stamp e.g. DOWN or CLEARED), then one Extract row, text EXTRACT (or EXTRACTING n while `ExtractLingerAt >= 0`, from a static cached table of "EXTRACTING 1".."EXTRACTING 9": `ExtractHud.ExtractingText` builds a new string per call, which would relayout every frame), readout `ObjectiveStrip.Readout(r)` (the pink hold bar).
  - Keep the charge rows only for `!r.QuietEnd` (the A/B static).
- Also `ObjectiveStrip.cs:193` returns "HOLD E TO EXTRACT", a key name. It still feeds the Netsight map's title (`NetsightView.Title`: "NETSIGHT · HOLD E TO EXTRACT"). Return `ExtractHud.ExtractAt` or EXTRACT instead.
- Tests:
  - Secure armed gives an Extract row, EXTRACT, with a pink bar. The countdown gives EXTRACTING n, the same reference two frames running.
  - Boss with QuietEnd gives no zone row.
  - `HardlightObjectiveStripTests.UnderTheBossBar_TheBoxHoldsTheZoneBar` (`:276`) and `HardlightObjectivesBoxTests.AnUplink_InTheCharge…` must set `Raid.QuietUplinkEnd = false` (restore in finally) or move to the quiet rules.
  - `EveryRow_Is28…` already walks `ExtractPhase.Secure`, but asserts nothing about content. Add `Assert.AreNotEqual(ObjectiveStrip.GetReady, …)` for Secure.

**M2. The Juggernaut bar leaves its dock whenever a comms line is up, which puts the calls lane on top of it.**
- Where: `Runtime/HlHud.cs:808` (`CommsRect`), used by `BusyFor` through `LiveUp` (`:845`).
- `CommsRect` is the full 640 x 104 card (x 40 to 680, top 124 to 228). The docked bar is x 550 to 1370, top 24 to 176. They overlap at x 550 to 680, so `BossBarPlace.Home` (`BossBarPlace.cs:105`) finds the dock busy and drops the bar to `TopFromTop` 222. Spooky J's BossFocus line and every other line in a fight trigger this.
- The toast is then at 212 (184 to 240) over the bar's top (222), against the plan's "always docked at top 24".
- While a boss is up the card really is 0.7 scale (`comms.Size`, 448 x 73, x 40 to 488) and clears the bar. `HardlightKrewCommsTests` already proves that, but `BusyFor` does not use it.
- Fix: carry the card's scale in `HudUp` (e.g. `CommsScale = comms.Size`) and size `CommsRect` by it (top-left pivot).
- Test: `Hud_BossBar_DocksAtTheTop_ClearOfTheColumns` (`HardlightHudLayoutTests.cs:349`) passes today only because it allows the top within 230 px (222 passes) and calls `Choose`, not `Home`. Make it assert `Home(...) == TopY(canvas, true)` with `Comms = true` at boss scale.

**M3. The Convoy row allocates a string each frame and lays the box out again each frame.**
- Where: `ObjectivesBox.cs:178` uses `MissionHudText.Title(r)`, which returns `stops[CurStop].Name.ToUpperInvariant()`, a new string each call (`MissionHud.cs:42`).
- `ObjectivesBox.Tick` compares row texts by reference, so during every Convoy stop `changed` is true each frame. `Layout()` then runs each frame: a `StringBuilder`, `RowsKey`, `Text.text` sets and canvas rebuilds.
- Fix: for `CurStop >= 0`, use the cached `StopName(r, r.CurStop)`; call `Title` only for its constant cases. The `!ReferenceEquals(StopName(r, next), title)` check then works as meant.
- Test: two `Build` calls during a stop return the same reference for row 0.

**M4. A Done row with a readout draws its pips over the row under it (Strike pickup).**
- Where: `ObjectivesBox.cs:205` adds `RowKind.Done, StrikeHudText.Plant, pips`.
- `RowH(Done)` is 30, but `Layout` places the readout at y -48 (`:512`), so the six pips land on the Extract (pickup) row below.
- Fix: `Add` should drop the readout for Done, Next and Fold rows (or pass `None` at line 205).
- Test: across every fixture, including a Strike pickup raid, no Done, Next or Fold row has `Readout.Kind != None`.

**M5. The "N PODS LOST" line now prints on the radar.**
- Where: `Runtime/Feel/HlPodHud.cs:36` sets `LostY => HlHud.ComboY - 215`. `ComboY` now uses `ObjectivesBox.MaxBottom` (490), so LostY is -782.
- The 44 pt line spans about 760 to 804 px down, right-aligned 44 px from the right edge. That is inside the Krew Ears radar (`MinimapRadar.Margin` 46, `Size` 285: top 749 px down, x 1589 to 1874).
- `HardlightHudKeepOutTests.cs:83` only checks it is above the pod chip.
- Fix: place it under the live combo (`ComboYFor(box.BottomNow)` read each show) and cap it above `MinimapRadar.RectIn(...).yMax + gap`, or send it down the calls lane as a toast.
- Test: the line's rect does not overlap the radar rect at 1080p and 720p.

**M6. A down partner makes a fourth row, which breaks the 3-row cap.**
- Where: `ObjectivesBox.cs:65-66`. `Fold` runs before `ReviveRow`, so its "drop Next rows past MaxRows" pass never sees the REVIVE row.
- Example: Convoy (stop title, TRUCK, next stop) plus REVIVE gives 4 live rows, and the box ends at 488 of 490.
- Fix: call `ReviveRow` before `Fold`. The fold, or a dropped Next row, then keeps at most 3 live rows plus the fold row.
- Test: a Convoy fixture and an Uplink Approach fixture with `Mechs[1].Dead` have at most 3 non-Fold rows, and REVIVE is row 0 or row 1 after the fold.

## Should-fix (fold into the fix pass if cheap; else next slice)

- **S1. Strike lost its site warnings.**
  - `StrikeHud.cs:264` hides the pips that said SITE n · ALARM, a site's fuse seconds and DISARM!. Nothing in the box replaces them. The box only shows PLANT THE CHARGES with placed pips and GET CLEAR without seconds.
  - A disarm in progress is a lose-the-site moment. Add a State row, e.g. "STOP THE DISARM" (28 characters at most), while any planted site has `Disarm > 0`.
  - The hidden title and pip strings are still built each frame (`StrikeHud.cs:302-312`, e.g. "GET TO THE PICKUP · n m"). Skip that work now that they never draw.
- **S2. The hidden Convoy plate still builds strings each frame.** `MissionHud.Tick` still builds `Title` and `Chip(r, m)` for the hidden plate (metres concatenated each frame). Skip them while `root` is inactive. Also note that the box uses `Chip(r)`, so the local errand ("CLEAR THE LIFT WAVE · n LEFT") is no longer on screen. Decide whether the lift-wave count belongs in the sub line, cached per count.
- **S3. Effect chips stay up on the Netsight map, and the moved legend card grows over them.** The legend now grows up from (40, 246) (`NetsightScreen.cs` legend). The chips are at x 40 to 510, 300 to 414 px up, and are not in the map's `SetShown` list (`HlHud.cs:1358`). Hide the chips on the map, which matches "the rest fades", or start the legend above 424.
- **S4. BossFocus names the Juggernaut in Warden fights.** It fires for any `EnemyKind.Boss` in an Uplink raid (`Comms.cs:351`), so a Warden fight hears "Focus the Juggernaut!". GDD-D272 fixes these words, so do not reword them silently. Add a Warden variant beat (`BossFocusWarden`, "Focus the Warden! …") or ask kr0 (Open question below).
- **S5. Docs the change made false.**
  - `design/prototypes/hardlight.md`:
    - `:184`: the cast strip with BLACKOUT 40 rows.
    - `:186`: the Alert panel 320 px wide, scrap 10 px under it.
    - `:187`: "Scrap sits top right".
    - `:188`: the "bars and cast strip".
    - `:194`: the boss bar moving to the lowest free band, clear of the "Uplink strip … partner card".
  - `design/prototypes/hardlight-tdd.md:271`: scrap top right; `HudUp`/`BusyFor` cover "Extract … Partner"; the top-left column is `PartnerCard.At`; `EffectChips.Top` -196; `CommsCard.At` -384.
  - Rewrite these to layout A (the new paragraph at `:185` is right). The GDD Interface text (`design/gdd.md:610-617`, glossary `:821` "Objective strip", the Boss line's Spooky J words) waits on gdd-keeper's fold of D272. Run it at verify.
- **S6. Missing tests.** Plan item 1 asks for a fixture per kind:
  - Add Convoy (stop, rolling, delivered, low-armour TRUCK as State) and Strike (plant, pickup) to `States()` and the row tests.
  - `TheCallsLane_…ACallPrintsOrange` asserts only inside `if (ToastUp && ToastIsCall)`, so it can pass vacuously. Force a call through the lane and assert unconditionally.
  - Add a test that `HlEv.CrateDropped` no longer starts the crate tip (96e99329).
- **S7. Dead partner-card keep-out.** `PodWatch.cs:24-25` and `:209` still keep pod arrows out of the partner card's old rect. Remove the rule (it is harmless, but it describes a panel that no longer exists).

## Minor (next slice's plan)

- **Box deal-out is a no-op.** The box hides the frame the raid leaves Playing (`Build` returns no rows), so `ObjectivesBoxFeel.StartDealOut` rolls up an inactive root. Keep the last rows for `HudMotion.DealOutTotal`, or drop the box's deal-out.
- **Combo jumps.** The combo jumps to the box's foot on every row change (`HlHud.cs`, `comboRoot` y = `ComboYFor(BottomNow)`). Ease it (about 0.15 s) so a step-done beat does not shove it.
- **Breather strip.** `LoopHud.StripY` uses `HlHud.ToastY(false)` and ignores the docked-bar lane (212). It matters only in the old counted waves.
- **Map title.** On the map, `NetsightView.Title` repeats the box's line under the header while the box itself stays up. Consider the header alone.
- **Tile key caps.** The caps (1 2 3 R Q RMB) are literals, not `KeyMap` (this was already so before). TAB on the pause screen is literal too (`PauseScreen.cs:246`).
- **Stale comment.** `EffectChips.Capacity`'s comment ("fit above the comms card; raise it only with CommsCard.At") is stale.
- **SPLICE THE BOX timing.** The training Box row shows SPLICE THE BOX during PERFECT's read; it ignores `ObjectiveStrip.BoxWaits` (GF-3). Low risk now that it sits top right.
- **MOVE TO POINT row.** The training MOVE step now shows a MOVE TO POINT row. kr0 2026-12-03 said "no MOVE quest card". A box row is not a card and db45382b wants the beats readable, but confirm with kr0 in the captures.
- **Comms slide-out.** `CommsSlideFeel` has no 0.2 s slide-out (plan item 22). The card's own wipe does the exit; note it, or add the slide.
- **Edge on the first frame.** `ObjectivesBoxFeel.Watch` seeds `levelSeen` on its first frame. If the panel's `LevelShown` syncs to a carried op level a frame later, one red edge plays at the drop. Seed it after the deal-in, or ignore rises within the first second.

## Checks that passed

- **Every mission kind gets rows**, apart from the Uplink ending (M1):
  - Uplink approach, splice and hack.
  - Liberation: hold over segments, a separate BREAK THE CAMERAS pip row, EXTRACT over the pink run-out.
  - First Light: training JUMP and DASH as rows (db45382b), scout, hunt with 6 pips, waves with 3 segments (F10 kept).
  - Convoy: stop and bar with the chip sub line, TRUCK armour going red under 30%, next stop.
  - Sabotage/Strike: plant with pips, pickup.
  - Co-op: REVIVE.
- **Row words:** every row's words are constants, 28 characters at most, with no key names and no BOSS. The MissionHud chips were shortened ("GET IN THE RING", "WORK THE CONSOLE/CAB").
- **No overlaps from the column:** the box (bottom 490 at most) clears the radar (749), the calls band and the docked bar (x 550 to 1370). The keep-out rects (`HudKeepOut.Rects`, live box foot, deeper calls band with the bar) match the panels, and `HudTopLeftH` 238 matches `CommsCard.At` plus its height.
- **Toasts and calls:** at 60 down, at 212 under the bar, and under the race clock. Calls print orange in Bangers. F7 is kept: the pill waits for a free lane.
- **Words fixed:** `krew-comms.json` (TAB, Hold E, right mouse) and the BossFocus line (no "boss", test added); threat arrows in GovRed; the end panel's "Five waves held" replaced by `EndWords`.
- **Removed tests are justified:** strip plate, strip co-op step, F9 strip dim, partner card column. Each has a replacement on the new rects, or the thing it tested is gone.
- **Per-frame work in steady state:** no allocations except M3 and the hidden Strike and Convoy plates (S1, S2).

## Open questions for kr0 (BOARD.md, after the fix pass)

1. The BossFocus line also plays in Warden fights. Add "Focus the Warden! …" as its Warden twin, or use one neutral line for both?
2. Should First Light's MOVE beat show a MOVE TO POINT row in the box (your 2026-12-03 call was no MOVE card)?
3. Should Sabotage keep a box row for a site being disarmed (S1)?
