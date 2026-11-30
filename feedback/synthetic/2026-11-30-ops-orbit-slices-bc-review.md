# Review: Ops Orbit city map, slices B and C (2026-11-30)

Reviewer, one round (kr0 2026-11-23). Diff `origin/main...HEAD` (aba9fcbc0..b27177a4d) on `claude/zen-hopper-8e3463`, against the plan on `BOARD.md` ("Ops Orbit city map (2026-11-30): plan", B and C), GDD-D228, D229, D230 (4), D231, D222 (3), D210, D234 (accepted on another branch, not yet in this tree), the GDD sections Core loop, The Uplink raid, Liberation, Op rules, Routes, Unknown stops, Mission types, and the sim (`Sim/RaidStrike.cs`, `MissionTune`). Unity tests not re-run; utest output read from the hand-off (StepHolo 14/14, CityMapFeel 21/21, `--changed` 35 classes 1100/1100; simtest for `DaoBriefingTests` is not quoted in the hand-off, see S5).

Verdict: no must-fix. B and C are clean views/Core-only changes: no `Sim/`, `Net/`, save or wire change (Sim/Core hash unchanged for C), `DaoBriefing` is engine-free and never touches sim state, no clock read in Core (the view passes `Time.unscaledTime`). Dao's 49 lines were checked fact by fact against the GDD and the sim and are right (relay names, Juggernaut 8 s and chest core, Warden riders and legs, 3 cameras one hit each, called sides, the fill pausing on a unit inside, 12 m truck rule, clampers and clamp shoot-off, truck runners, impound and overtime, Sabotage disarm and double response from `RaidGarrison`/`RaidStrike`, Chapel / Bazaar / Defector repair rules, quit at a stop keeps the op, lose a mission loses the op). No Uplink line or Uplink holo word says "wave". The greeting still plays once (`TryGreetDao` untouched; tests cover a busy click and a click before the greeting).

## Must

None.

## Should (back to the implementer / juicer in the fix pass)

- **S1. Window rule differs from GDD-D231 (3).** `DaoBriefing.Click` (`Core/Campaign/DaoBriefing.cs:68`) uses a sliding 20 s window (a click older than 20 s drops out); D231 (3) and the plan say "20 s without a click starts the count over". They differ for steady clicking: clicks at 0, 8, 16, 24 s give a joke on the 4th under the rule, a useful line under the code. Pick one: either code a counter that resets only after 20 s quiet (and add a tier-1 test with 0/8/16/24), or have the architect reword D231 (3) to "4 clicks inside any 20 s" (the sliding window is arguably kinder to a player who reads each line). Implementer or architect; kr0 if the rule text changes.
- **S2. The Uplink card opens on trivia, not the job.** `KeysFor` puts `uplink.N` before `uplink`, so the first click on op 1's Uplink step says the relay locations and the second the Juggernaut timing; the job line ("Splice three relays, hack the terminal, kill the boss, charge the zone") comes 3rd, and the 4th click is a joke. D231 (1) asks for "its job and one thing to watch for". Order the generic `uplink` job line first (for example `uplink` line 1, then `uplink.N`, then the rest), and update `TheUplinkCard_GivesTheDistrictsLinesFirst...`.
- **S3. Spec claim made false.** `design/prototypes/hardlight.md` line 173 (Dao on the city map) still says "a click on the feed replays the line". Replace it with the briefing rule (GDD-D231, `HlGame.DaoBrief`, `dao-map.json`). Implementer.
- **S4. Lines are not the lore-writer's yet.** The plan's B line and D231 (5) call for the lore-writer's `content/text/_proposed/2026-11-30-dao-city-map.yaml` with critic generate-5-keep-3, and narrative-consistency in build mode; neither ran (the implementer drafted `dao-city-map.md`). The facts are right (above), so this is a voice pass, not a rules fix: run the lore-writer and narrative-consistency before the slice is Done, and keep `dao-map.json` and the `.md` copy in step.
- **S5. Tier-1 run not shown.** The hand-off quotes utest only; `DaoBriefingTests` is a new Core class and the crew rule is `npm run simtest` on every Core change. Verifier: run `npm run simtest -- --class DaoBriefingTests` and quote it.
- **S6. Web perf: the holo has no canvas of its own.** `StepHolo` moves and recolours up to about 37 Images every frame inside `CityMapScreen`'s canvas, so the whole map UI (cards, labels, header) rebatches each frame. No per-frame allocation found (beat words and clock words are cached, the Liberation local function captures nothing). Add a nested `Canvas` (plus `GraphicRaycaster` off, it is not clickable) on the holo root in `StepHolo.Build`, one line, juicer's file.

## Minor (fold into slice D's plan)

- **M1.** `StepHolo.Show` returns early on the same kind, so op 2's second ? and op 3's second Sabotage do not restart the loop or tune in; the BOARD note "plays it from 0 when its card shows" is only true across kinds. Restart on any viewed-step change (pass the step index).
- **M2.** Liberation loop ties one ring segment to each wave; the rule fills five 30 s segments by presence, independent of waves (LIBERATED needs fill, wave 5 ended and the cameras). Consider filling the ring on mech presence and letting it pause while a red unit is inside; the pink disc also shows before the mech is in the zone.
- **M3.** Uplink loop: the 2nd stream group (2.75 s) lands while response 1 (1.8 to 2.8 s) is still up; GDD-D229 says the stream yields to responses. Move `StreamAt[1]` and `[2]` after each response falls.
- **M4.** Sabotage loop's "plant" block that blows last is a fourth target the rule does not have (open note 2 on BOARD). Either drop it or label it when the lore names the Foundry's plant.
- **M5.** `NoDaoMapLine_SaysAlertOrCrackdown` bans "alert"; once GDD-D234 lands, "Alert Level" is the player word, so the test should ban "crackdown" and a bare alert number, not "Alert Level". Same for the Uplink line "The longer you take, the heavier it gets", which could name the Alert Level then.
- **M6.** `UnknownLoop` says THE DEFECTOR; the GDD names the stop "Meet the Defector". Match the stop screen's own title.
- **M7.** Player text hard-codes "Hold E" (two lines); keys are remappable. Low risk while the GDD says E; a token from the binding later.
- **M8.** `daoBrief` is built once per `HlGame` from the first campaign's `ClimbSeed`; a new campaign in the same session keeps the old joke cursor. Reset it where the campaign is replaced.
- **M9.** No tier-1 test for the opening (every district locked, only the garage) through `DaoBriefing.KeysFor`, or for a taken district's orbit lines. Add one each.
- **M10.** Not this diff, for gdd-keeper: the GDD's Uplink raid section still says "Wave 1's roster lands at the drop" and "wave 5" (D228 not fully folded), the Core loop says "bring in wave 5", and Op rules still says "In op 1 a lost Uplink raid starts the op again at the Uplink raid", which kr0 overruled on 2026-11-30 (any lost mission loses the op). Dao's line "Lose any mission, you lose the op. Back to step one" is right; the GDD sentence is stale.

## Determinism and co-op

- No determinism risk: no change under `Sim/`, `Net/` or saves; `DaoBriefing` holds a click log and a cursor in the view only, never hashed or sent; the holo loops read no sim or campaign state.
- Co-op: the feed stays hidden in co-op (`canReplay`), `DaoMapState` respects `InCoop`; briefings are local to the clicker, as planned for slice D.

## Fun

- The joke is reachable: the transmission's blocker eats clicks while a line is up, so each feed click is one line, and four within 20 s takes about 4 to 5 s a line. Fine. S2 matters more for fun: the first click should teach the mission.
- The captures (`art/hardlight/playtest/2026-11-30-ops-orbit-c/sheet-*.jpg`) read well: Uplink's relays go amber to pink with RESPONSE INBOUND and no wave word, Liberation counts WAVE n/5 and breaks the cameras, Convoy's clock and +2:00 read, Sabotage plants 3 then GET CLEAR. Units are 16 px pictograms and small at 1x; the game-feel glance test (3 s a loop) is still owed, along with the verifier's in-play shot of each card.
