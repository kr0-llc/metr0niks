# Review: release re-check fixes (ui-pass 98679326..4c61cb5c)

Verdict: PASS WITH FIXES. No Sim/Core change (diff touches only Runtime, Dev, Tests, feedback). Not run: no Editor; code and build note read only.

## Items (newest first)

1. MEDIUM, fun risk: `Runtime/HlHud.cs:537-538`. The CanvasGroup sits on `bossRoot`, and `bossBeat` (the cyan beat cue, line 270) is a child, so the beat prompt also fades to 35% when the boss stands under the bar. That is the far-camera case, where the cue matters most. Do: put the fade on the track, label and pips only, or keep the beat label at full alpha (a sibling CanvasGroup, or `ignoreParentGroups` on a group over `bossBeat`). Also consider a floor of about 0.5 for the name text.
2. LOW, (a) stuck path: `Runtime/OpFlow.cs:181` vs `:182`. `AtRestStop` returns `Drop.RestStop` before the new views check. A resume code saved at an op 2 rest stop opens the rest stop. Continuing then hits the check on the next Drop in and lands on the map, so no stuck state, just one extra screen. Do: check views before the rest stop, or say so in the note. Add a test for it.
3. LOW, test gap: `HardlightOpFlowTests` covers resume into a viewless step, but not an op 2 resume at a rest stop or `PickOp` of an in-progress op 2 (the refusal string). Add both.
4. LOW, copy: `Runtime/Ui/CityMapScreen.cs:363`. The in-progress op 2 card wraps to three lines (build note). Shorten it. Also, LEAVE OP says "restarts at step 1" but `Core/Campaign/Campaign.cs:306` keeps banked scrap and paid steps. Wording is safe, but "paid steps stay" would reassure a stuck player.
5. INFO, (c): `HlUi.Live` is correct. `s == null` uses the Unity null check, the lambdas capture nothing, and the `ref` to static fields is fine. Fonts still use `??=`, which is fine because Resources assets persist.
6. INFO, (d): `HlHud.ClearOfHud` (about line 1100) guards `len < 1`, so no NaN. It steps in 8 px down to 40 px, then falls back to the edge position, so it stays on screen. The scratch list is reused, there is no per-frame allocation, and `BusyFor` runs once per frame, only if an off-screen arrow exists. Note it slides toward the centre, so a mark can move off its true bearing near the middle; acceptable.

## Weighed questions

- (a) Gate: a player cannot get stuck. LEAVE OP stays on the map for any in-progress op (`LeaveButton` is active when `p.InOp`), and `LeaveOp` keeps scrap, unlocks and paid steps, so it loses little. Start and resume are blocked in `PickOp`, `StartEnabled` and `SoloDrop`, so there are three layers. `DevViewsBypass` resets on `SubsystemRegistration` and in `ResetViewsBuilt`. Risk: the bypass is a static, and `Dev/DevConsole.cs:255` sets it on any `op N`; confirm DevConsole is stripped from release builds, or the gate is bypassable there.
- (b) Reversing the QA-1 rule: acceptable as the lesser harm (the bottom band covering the feet and barrage discs is worse). It only holds if item 1 is fixed. Capture 06 and 07 show the core readable.
- (e) Build-note item 9 (DESTROYED BY skipped) is correctly deferred: it needs a Sim change and an attacker id on `MechHit`.
