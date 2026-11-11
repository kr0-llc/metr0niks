# Review: workstream A (Fix pass), 2026-11-11

Diff `1ff7830c..HEAD` (4 commits), plan `design/plans/2026-11-08-hardlight-plan.md` "### A. Fix pass". Read cold; nothing compiled (no Unity or dotnet here). Rules checked against the GDD and `design/prototypes/hardlight.md`. `tests/reference-sim` is the old rules engine and covers none of the touched rules (pods heal, sniper timing); no mismatch against `T` to name.

Verdict: **changes requested** (1 compile error, 1 red golden, 3 plan gaps).

## Must-fix

1. **Compile error, `Hardlight/Tests/HardlightHudTests.cs:106-107`.** `HlPalette.IsGovernmentRed(...)` does not exist (`grep -rn IsGovernmentRed unity/Assets` finds only these two calls; `Feel/HlPalette.cs` has no such member). The whole `Hardlight.Tests` assembly fails to compile, so every EditMode test in it is red. Add a pure helper to `HlPalette` (e.g. r > 0.6, g < 0.5 r, b < 0.5 r after HDR division) or inline the test, and say which family it checks.
2. **Goldens not re-recorded.** The sniper phase changes a sniper's cooldown, and `Level1Solo` (`Raid(77,1)`, 1800 ticks, wave-2 sniper at about 13 s) hashes it, so `HardlightGoldenHashTests.cs:29` fails as committed. `Level1SoloWithElite` and `tools/playtest/preflight-budgets.json` (`hash3600`) very likely move too, and the `PodHeal` 0.5 to 0.4 change can move any golden where a pod is taken. Plan A says "re-record in its own commit". No commit does this and nothing says it is deferred. Do it on a machine with Unity (Editor value, per the comment at lines 14-15), or write on `BOARD.md` that it is blocked on the verifier and leave the commit red-by-design. Do not push as green.
3. **Sniper-lock edge mark skipped** (plan A file list: "a sniper-lock edge mark from the existing `SniperLock` event for B", `HlHud.cs`). Not in the diff; B's plan says the edge mark is A's. Add it (a pure view: on `HlEv.SniperLock` with A the sniper id, an edge arrow toward its eye for about 0.35 s) or list it as an open item for kr0.
4. **`DashDenied` for treads not logged for D.** Plan A: if the sim never emits it for treads, "A logs it for D". `Raid.cs:266/275` gate on `!NoDash`, so treads never emit it; the refusal in `HlHud.KeyRefused` is a view-side key read. The code comment says so, but no note is on `BOARD.md` for D. Add the line.

## Should-fix

5. **The "no two snipers on one tick" test is vacuous, `HardlightSniperTests.cs:35-50`.** It never asserts that a shot happened (`shots <= 1` holds with zero shots; the snipers need LOS and a perch, and nothing proves they fire in 600 ticks). It also would likely pass without the fix: `dropIn` already gives each `Cd = max(1, 0.6 + Rng.Float())`, so two snipers rarely share a tick anyway. Add `Assert.GreaterOrEqual(totalShots, 2)`, and a second test that sets both `Cd` to equal values before `dephase` ran (or checks the first-shot ticks differ by at least 0.2 s of sim time).
6. **The phase only separates the opening, `RaidSniper.cs:79-80` vs `:145`.** After the first shot each sniper re-arms with `SniperEvery * (0.9 + Rng.Float()*0.2)` (3.6 to 4.4 s), so the offset random-walks by up to 0.8 s a shot and two snipers drift back together. Plan wording "two never fire on one tick" is only met for about the first cycle. Suggest keeping the same id-based phase on re-arm (add `SniperPhase` once more, scaled down, or keep the sign) or a minimum gap against other living snipers' `Cd`, with no extra RNG draws. A tune/design call for kr0 if you leave it.
7. **Fun risk, same lines.** The phase adds 0 to 4 s to the first cooldown (the first shot can come about 5.6 s after landing instead of about 1.6 s). Fine for pacing on paper, but the playtester should re-run level 1 and check the wave-2 sniper still reads as a threat.
8. **Determinism check (passes, for the record).** `SniperPhase` is a pure function of `Enemy.Id`, uses no `Rng` draw, no clock, no Unity; the RNG stream is unchanged in order. Float `%` on small ints is IEEE-deterministic. `dropIn` returns `Enemy` (`Raid.cs:756`), so `dephase(dropIn(...))` compiles. Only the goldens move (item 2).
9. **`PodHeal` also changes the drone repair heal** (`RaidPods.cs:124`, `e.MaxHp * Rules.PodHeal`). The comment at `:117` says "heals it 40%", so it now agrees, but say so in the commit/BOARD (drone heal was 50%, now 40%). The `RaidPods.cs:16` comment already read 40%, so no edit was needed there.
10. **Spec claim now false.** `design/prototypes/hardlight.md` line 81 still says "the repair pod heals 50% where the GDD says 40% (`RulesProfile.PodHeal`, fix pass)". Remove that clause.
11. **Plan A items with no visible work in the diff** (may already be fixed on the base; say which):
    - `Ui/PodTagLayout.cs` and the "REPAIRPAIR" fix in `Feel/HlPodHud.cs` (`PodTagLayout.cs:7` suggests it is already done; the `HlPodHud` diff only moves y positions).
    - `TitleScreen` logo zero: already `<color=#ff4f9a>0</color>` at `TitleScreen.cs:28`, fine.
    - The three `.meta` files: they already exist from `4ff1e9f0` (before the base), so the plan item is moot.
    - "One label per pod": street tags hide while the map is open (`LoopHud.cs:115`, `HlPodFx.cs`), and the map has one label per pod (`NetsightScreen.cs:384`). Fine; the QA-UX-2 capture must confirm.
12. **Layout stack may still overlap, `HlHud.cs` toast at y -196 (anchor top-centre, text 46 pt) vs the boss bar at y -222 (74 tall, `HlHud.cs:159`).** A toast's text height is about 55 px, so it spans about -170 to -225 and clips the top of the boss bar (and the strip sits at -100..-164). Move the toast to about -190 only if the bar moves, or put the toast below the bar. The verifier's capture with a boss and a toast at once should decide; I could not compute real glyph heights.
13. **`KeyRefused` is called inside `HlHud.Tick` every frame** (`HlHud.cs:~365`), reading `Keyboard.current` in a view. That is allowed (views), but: (a) it fires while a dev console/text field has focus; (b) there is no pause guard (Tick may run while `Paused`); (c) `refuseFlash = 1f` also drives the chip shake, so a refused Shift shakes the hand card. Check (b) and (c) at the capture.
14. **`PauseScreen.cs:58`** re-parents `Progress.Value` to the Card at a fixed offset; the card height and the `Reward` label at -164 are not checked against the card's bottom edge or the `Level`/`Keys` panels (at -180 and -330, x +330). Needs the pause capture; EditMode does not cover it.

## Passes

- `Core/Campaign/ControlsLine.cs` is engine-free (`System.Text` only), matches the asmdef, and the footer never names a part the mech lacks. Names in the tests (`PILE-BUNKER`, `TWIN-POD SIEGE MORTAR`, `PLASMA CUTTER`, `SIEGE TREADS`) match `Parts.cs`. `Parts.Get(null)` returns null, so empty slots are safe.
- `ControlsLineTests` cover starter, treads, shotgun, a never-names-an-unfitted-part sweep, and autopilot. One rule each. As far as I can read, they pass.
- `HardlightPodTests`: `Pod` fields (`Id, Type, X, Y, Z, Landed`), `PodTake` radius and `Step` order check out; the heal is `min(Max - Armor, Max * 0.4)` = 40 on 10 armour. The first test reads `RulesProfile.Default.PodHeal` only.
- `HardlightHudTests` node names (`Combat/P1`, `Scrap`, `PingChip`, `NetHint`, `Boss`, `Arrows`) match `HlHud` construction; `ToastText` exists; `Raid.Spawn(byte)` is `internal` and the tests get `InternalsVisibleTo("Hardlight.Tests")` (`Sim/AssemblyInfo.cs`); literals 3 and 6 convert to byte. `Boss` can be absent (`Assert.Ignore`), so that test may be skipped, not failed.
- `OrbMaterial` uses `InkVolumeFactory.Lit` which sets `_BaseColor` and `_EmissionColor` as the material test reads. The red/pink numbers hold: emission (1.3, 0.21, 0.31) has b < 0.3 r; core `8e1830` sums to 0.84.
- No `Sim/` change other than `RaidSniper.cs`; no Unity type enters `Sim/` or `Core/`.

## Open for kr0 / the verifier

- Re-record goldens (item 2), then run `npm test` and EditMode.
- Captures plan A needs: footer on treads, the map with the HUD hidden, a red orb, the top-centre stack (WAVE, contract strip, toast, boss bar, pod line) with a boss up, the pause card. Playtester note closing QA-1, UX-1, UX-2, UX-3.
- BOARD.md was not updated by this slice; it should list items 2, 3 and 4.
