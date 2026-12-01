# Review: QA fixes 2 (branch qa-fixes-2, commit b420c75a7), 2026-12-01

Scope note: `git diff 98b7f41b6..HEAD` also holds four earlier commits (ca6e2450c, ffad1c296, 30a7905b5, 881158309: stop-panel CTAs, Save & Quit, Esc to title, title CONTINUE label, GDD-D235). They are not this slice; I reviewed only b420c75a7. The slice touches no Sim/Net/Core and changes no rule.

## Must-fix

1. **HardlightExtractViewTests.cs:627: the loosened flare assertion hides a regression.** `AreEqual(FlareWidth)` became `LessOrEqual(ColumnWidthShown, FlareWidth)`. The pilot is on the point (`ToPoint(r,0)`), so the width is FlareWidth*0.18. The new check passes for any width from 0 up, so a flare that stays narrow or never widens would stay green. Fix: assert the exact value, `Assert.AreEqual(DistrictView.FlareWidth * DistrictView.ColumnThin(0f), dv.ColumnWidthShown, 1e-4f)`. Or call `Away(r,0)` before the flare ticks and keep the original exact assertion, since a flare seen from far out is what the player reads.
2. **SafehouseScreen.cs (Info label, 700x32 at 22 pt) and StopFeel.cs:112: the info line is about 60% longer.** It was "Checkpoint saved here.   Bank N scrap" (about 38 chars). It is now "Progress saved. A lost mission restarts the op.   Bank 120 scrap" (about 66 chars). At 22 pt that is roughly 700+ px, so it can wrap inside a 32 px high box and run into the armour bar under it. No test measures it. Fix: widen the box to about 1000, or shorten the text, or drop the three-space gap. Then check it on a capture at 120 and 1200 scrap. If the box cannot wrap, add `horizontalOverflow = Overflow` or a preferred-width test.

## Minor (fold into next slice)

- PodWatch.cs:143-153 `KeepOutBox` builds the canvas as `(w/k, 1080)` with `k = h/1080`. HlUi uses CanvasScaler Expand over 1920x1080 (HlUi.cs:74). At 16:9 and 21:9 these agree (k = h/1080 either way), so there the panels match the real layout. Narrower than 16:9 (16:10, 4:3) the real scale is w/1920, so the panels come out larger than drawn. At 16:10 that is about 11% larger, and the marker is pushed further down than needed, but never onto a plate. This copies the existing `SetArrow` convention, so it is not new. The fix is one shared helper for the canvas scale, `min(w/1920, h/1080)`.
- The test only covers 1920x1080. Add one case each at 1728x1080 (16:10 model) and 2520x1080 (21:9). At 21:9 the top-right plate follows `canvas.x`, so it is a real check.
- `KeepOutBox` pushes against all four panels, not just the Alert/scrap plate. A marker at the top-left or top-centre edge now jumps under the cast list (about 300 px down) or the objective strip band. The arrow keeps its true angle but sits well off the screen edge. It is probably fine, but needs a play look. Check that the pushed marker does not land on the pod chip (Push does 3 passes).
- Per-frame allocation: none. `KeepOutBox` uses a static list and structs. `HudKeepOut.Rects` is rebuilt for every marker, every frame (about 4 `Rect`s each). It is cheap, but could be computed once per frame.
- ReportScreen stamp (CrackPos -600,250, 420x150): left edge -810, so it fits any canvas of 1920 or wider (Expand never goes below 1920). The test uses a 20 px tilt allowance and requires the right edge below -310 (receipt half width 310). The gap to the receipt is about 80 px at rest. The test can fail: moving CrackPos back to (560,250) fails both the receipt check and the poster check. Good. It does not cover the reset-stamp text length (CrackResetTierLine in a 420 wide box).
- ColumnThin (DistrictView.Extract.cs:90-97): smoothstep, no allocation, view only, determinism-safe (local mech position read, no sim writes). `LocalMech(r)` is called twice per tick. Reuse `local`. Fun risk: at 0.18 width the "extract ready" flare is thinner for exactly the pilot standing on the point. The 260 m height still reads, but game-feel should confirm on a capture. Nobody captured items 1 and 6 (the BOARD says so).
- `TheColumn_ThinsAround...` test: the first-half assertions are real and can fail. `Assert.Less(near, BeaconWidth * 0.5f)` holds only when ColumnWidth is near BeaconWidth, so it is fine.
- HlPodHud.LostY test: `LostY = ComboY - 215`. Check it passes against Combo's foot at -162-15. It does (ComboY-215+22 < ComboY-177). No test for 16:10 or 21:9, but the label is right-anchored, so it is aspect-safe.
- OpLostLine: reads correctly, tests cover both an all-items and a minimal case. Only the minimal case omits "and" before one item (fine).
- DevConsole.cs:807 still returns "crackdown N (tier T)" as the console reply. Item 7 changed the toast and the help, but not the reply. Minor wording inconsistency. `DevCompleteTests` pins the command name only, so changing the reply is safe.
- StopFeel text: "A lost mission restarts the op" is correct under GDD-D235 (op 1 too). The Convoy's checkpoint wipe-forgiveness (RaidConvoy `Resumes`) is a within-mission resume, not a lost mission, so there is no contradiction. The GDD wording is not touched. The prototype spec/TDD (hardlight.md) is not updated for these view changes. Nothing is false afterwards, but the stop panel's info line might be quoted there. Check once.

## Rules / determinism

No Sim/Net/Core changes, no protocol bump, no new reads of the clock. The one new sim read (ColumnThin) is a read of `Mech.X/Z`. Rules unchanged.

Not run (instructed): Unity. Wide utest run was unfinished at hand-off, so items 1 and 2 above are unverified by test results.
