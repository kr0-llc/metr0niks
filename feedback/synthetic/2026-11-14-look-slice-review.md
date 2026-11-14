# Review: slice L (day start, blend to night, rain off, light budget), round 1

Reviewer, cold read. Branch `look`, commits bea2901a and 8c8cf0cc against 4500a3a4. Read-only: no Unity run. `Sim/` and `Core/` untouched (no determinism risk there). Views read only `Raid.NightBlend` (a function of Tick) and `raid.Seed`/`LevelNo` (window seed); the lit-room hash is seeded and mirrored in C# and shader. What follows is what is wrong.

## Must fix
1. **A step toggle remains.** `HlInkLit.shader:364`: `fogKeep = _HlNeon.x > 0.001 ? 1/max(fogTransmit, 0.5) : 1`. The day window cells (`winGlow`, still near full weight at blend 0.40) jump up to 2x at far range the moment the window schedule leaves 0. Bloom threshold is 1.0, so far windows flash. Fix: `lerp(1, fogKeep, saturate(_HlNeon.x * 8))`, or apply the compensation to the new room term only. Add a test that fails on the old value, not only the text mirror. BOARD claims "every step toggle is continuous"; this one is not.
2. **Pool light budget can exceed 6.** `HlNeonSpill.UpdatePools`: a re-pick sets new wants while the old six fade out over 0.25 s, so up to 12 pool lights are enabled at once (plus 12 spill, 4 lamps = 28 at worst, against the claimed 12+6+4). The test `Budget_...` uses a fixed camera, so the re-pick never swaps and the `<=6` assert cannot fail. Fix: give pools the slot-stable `Fade` that spill and lamps use (6 slots), and add a test that moves the camera between re-picks and asserts `PoolLit <= 6` every step.
3. **Plan claim list broken, merge conflict by design.** L edited `Shaders/HlInkLit.shader` (K's claim), `HlNeonSpill`, `HlLut`, `HlNeonMath`, `LookProfile`, `HlDressing` (not in L's claim). The BOARD note lists them, but kr0 and K were not told before. See merge notes.

## Should fix
4. **(h) is not shown.** Plan: night look cost under 1 ms, day under 0.3 ms. The probe compares day 3.74 to night 3.83 ms (+0.09), which is night over day, not look over no look. No `look old` baseline run; the note admits the absolute numbers sit 0.3 ms over the review's, "no regression claimable or ruled out". Run `look old` vs `look new` at the day and night 07 camera, same machine load, and state both deltas.
5. **Sky clouds read the clock.** `HlInkOutline.shader` day sky: `_Time.y * 0.01` drifts the cumulus per machine start time. Cosmetic and views only, but the brief says nothing from `Time` in anything two machines show differently. Drive the drift from a global set from the Tick (or drop it; it is 0.01/s).
6. **Light cadence resets every tick.** `HlWeather.SetBlend` sets `nextPick = 0f` on every call, so during the 45 s blend `PickLights` runs every frame (O(lamps x 4), no garbage). Move the reset to the on/off edge, as `HlNeonSpill` does.
7. **Schedules differ from plan item 7** (lamps 0.35 to 0.80, neon/windows/signs 0.30 to 0.75, signs last). Built: lamps 0.15 to 0.45, signs 0.25 to 0.65, windows 0.40 to 0.95. It matches criterion (a) ("signs after the lamps") and the lights review, but item 7 and (a) disagree and the BOARD does not say which wins. Record it as a decision for kr0.
8. **Garage and title now show day** after a raid, and `look old` removes the 18 always-on pool lights entirely. Both follow the plan wording but change screens the plan did not name; list under Open questions for kr0.
9. **Cleared ahead of the claim, left unrun:** `InkLookTests` was fixed to 7 switches after the run. Reading it: `Names.Length == 7`, `Get(n) == (n != "rain")`, `Get("night")` is `NightSwitch != Off` (true for Auto), `case "rain"` exists. It should pass, but the verifier must run EditMode before merge. Scope: `SetSignLevel` is small, view-only and justified (shared neon/halo materials, set again on raid change in the same frame as `Dressing.Build`), so I accept it; barricades to grey, the day sun and clouds and `look quality` are extras beyond items 7, 8, 10 (each cited to ASSET-063 or the review), and not harmful.

## Nits
- `HlNeonPost.LutActiveFrom` 0.02 gives a 2% step when the LUT first activates; 0.005 hides it.
- `HlLook.MinStep` 1/4096 makes the shown blend lag the true one by under 2.4e-4; invisible, but it is history, not a pure function. Say so in the comment.
- `HlWeather`/`HlNeonSpill` use `Time.unscaledTime` for picks: camera-local and views only, fine; a frozen capture keeps fading lights.
- The volume saturation is saved once (`satSaved`) at the first apply (Init's -4), not InkGrade's 0; restored on destroy it is harmless (runtime profile) but misleading.

## Checked and fine
Bloom has two fixed endpoints, no snapshot. LUT added once; only `contribution` and `active` move. `Release` on destroy removes the LUT, restores the day bloom, zeroes `_HlNeon` and `_HlDaySky`. After `look night off` the state is exactly Blend(0). A new raid re-applies in full (`raid != lastRaid`), a menu or no raid shows day. InkGrade hand-off: InkGrade only runs at start, on a look change, and on the V2 toggle; each is followed by `ApplyProfile`, and Day equals InkGrade's values, so no clobber. Lamp root is always active. Blend, the Fade and the light swap allocate nothing. Spill is at most 12 (slot-stable), lamps at most 4, day 0 under blend 0.15. Quality low: 0 spill, 4 pool, no LUT, bloom or rain. Pool lights built disabled: the only consumer is `HlNeonSpill`; no crate or tell reads them. Rain default off; `look` is `NetPolicy.Any` and only flips views. No new shader keyword or variant. Facade reaches 0.9 gain, no step at t=0.

## Fun criteria (captures `art/hardlight/playtest/2026-11-14-daynight/`)
- **(a) Day to night, signs after lamps:** provisional pass on the look. Both strips go from blue sky with cream cumulus (day) to indigo with pink skyline (0.5) to full night, with the lamp pool appearing at 0.5 and signs/rooms by 0.75. No pop in the stills. But the stills are held blends, not a moving strip at 0, 10, 20, 30, 45 s, so "smooth, no pop" is unproven (finding 1 would show as a flash of far windows at 0.40). Facades stay nearly the same value across the strip; the change reads in the sky and windows, not the street.
- **(h) Cost:** not graded (finding 4).
- Not asked but visible: no capture has an enemy, so a red sniper ring, ram lane or Bulwark fan on the bright day street is unverified. The 07 strip shows the HUD at t0 only (BOARD says HUD off); the cream cards and ink text read fine on the bright sky, but the bottom hint line is tiny and was not checked at dusk or night. Day reads as an overcast periwinkle, not a bright street; kr0 to judge.

## Merge notes
Order is S-a, S, K, L, V. `HlInkLit.shader`: L changed `HlWindow`, the `winGlow` block and `fogKeep`; K adds its third colour block and hazard bands, so rebase K onto L or the reverse; both touch the fragment end near line 364 (`c +=` with `_SkinTag`/`_SkinLight`), where fixing finding 1 also lands. `DevConsole.cs`: L rewrote the `look` Add line and `Look()`; V and K likely add commands next to it, so resolve by keeping L's text and a `StateFleet` clause. `RaidExtract.cs` (`NightBlend`) is already on this base; extract and view branches must not rename it. `HlLook.cs` and `HlWeather.cs` are claimed by L only; V's juice must not call `ApplyAt`.

## Verdict
**Changes requested** (round 1 of 3): fix 1 and 2, get the baseline for (h), and run EditMode before merge. The rest is advisory. No kr0 question beyond items 7 and 8.

# Round 2 (diff 8c8cf0cc..look, commits b1b318f3 and ebf248a2)

Read only (no Unity); no Sim or Core change in the diff.

## Round 1 items
1. Must fix, fog compensation step: **closed.** `HlInkLit.shader` now has `lerp(1, keep, saturate(_HlNeon.x * 8))`, twin `HlNeonMath.FogKeepAt`; the test is a source scan plus a 0.02 step bound. The scan is brittle (it pins the text), but it does fail on the old line.
2. Must fix, pool budget: **closed.** `UpdatePools` uses a 6-slot `Fade`; all 18 pool lights are cleared each frame and only the slot holders are enabled, so at most 6 are on. The new test sweeps the camera 600 frames with a re-pick every 0.5 s, counts set changes so it bites, and asserts pool <= 6, spill <= 12, sum <= 18. (Lamps add up to 4 more: 22 lights in the worst frame, as the budget says 12+6+4.)
3. Must fix, claim creep: **closed** by the coordinator's acceptance, recorded in the BOARD note. The merge notes below still apply.
4. (h) cost: **closed.** Three-look table, same load band, interleaved: old 3.477 ms, new day 3.416, night 3.502 (P99 5.31 to 5.40). The new look costs no more than the old; night +0.025 over old is inside the 0.04 run spread; day is under the 0.3 ms budget and night under 1 ms. The "old1 segfaulted and was rerun" line is honest and fine.
5. Clouds on the clock: **closed.** `_HlSkyT` is `Raid.Tick / 60`, set each frame, and 0 with no raid. Clouds step per tick and freeze when the sim pauses; fine.
6. Lamp re-pick cadence: **closed** (switch-on edge only).
7. Schedule order: **closed as text** (plan item 7 now states the built schedule). Still kr0's decision, listed as open.
8. Garage and title day, and `look old` dropping the 18 always-on pool lights: **still open for kr0**, correctly left open. 1740 total, 1725 passed, 0 failed, `InkLookTests` 19 of 19, `HardlightDayNightLookTests` 18 of 18, reported run after the fixes: I accept it as the verifier's input, not as a verifier result.
Nits: LUT threshold 0.005 and the `MinStep` comment done.

## New problems
- Nit: `_HlSkyT` is not zeroed in `HlLook.OnDestroy` (`_HlNeon` and `_HlDaySky` are). Harmless (the next raid rewrites it on its first LateUpdate), but the title would keep the last tick's drift. One line.
- Nit: the pool code walks all pool lights every frame to disable them (18 `enabled = false` writes, no garbage; Unity ignores a same-value write cheaply). Fine.
- No new determinism, allocation, shader-variant or scope issue found. `Retarget`'s bitmask holds for 6 slots; `poolTaken` is 64 wide against an 18-light dressing.

## Fun criteria, on `r2-07-strip.png`
- **(a): pass on the look.** Five real-driver frames at 0, 10, 20, 30, 45 s: day, day (blend 0.07), dusk (indigo over orange-pink), night with lit rooms and lamp strips, full night. No pop or flash between frames; the signs and rooms arrive after the lamps. Not shown: continuous motion between the frames (still five stills, no video), so smoothness is shown by the tests (per-tick step bound) rather than by eye. Accepted.
- **(h): pass** (cost table above).
- Enemy readability on the bright day street: **partly shown.** A State-red walker is visible and still reads red at night, but it stands directly behind the mech, so only its helmet shows; the drone is hidden behind it. No sniper ring, ram lane or Bulwark fan is in any capture. This is the game-feel and playtester pass the plan already schedules, not a blocker for the look slice. HUD is off in every frame, so HUD legibility on a bright sky was seen only in round 1's t0 frame.

## Merge notes (unchanged)
`HlInkLit.shader` (K's grade block near the `fogKeep` and `c +=` lines), `DevConsole.cs` (keep L's `look` line, add K's and V's clauses beside it), `NightBlend` stays where it is, V's juice never calls `ApplyAt`. Verifier: re-run EditMode on the merged tree.

## Final verdict
**Approved.** Both must-fixes and the cost evidence are in, with tests that fail on the old code. Remaining, none blocking: the one-line `_HlSkyT` reset (nit), and for kr0 under Open questions on BOARD.md: the lamps-first schedule order (item 7) and day in the garage and title with no always-on pool lights under `look old` (item 8). Enemy tells in day need the playtester's captures with the walker clear of the mech.
