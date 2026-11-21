# Op 2 fixes: review round 1 (reviewer, 2026-11-21)

Branch `claude/project-thread-0jf6c6`, `git diff origin/main...HEAD` (19 files, 5 commits to 6d3fd8b0). Plan: BOARD.md "Op 2 and smarter mobs fixes (2026-11-21)", its exploit-hunter fold, implementer note and juicer note. Rules: GDD-D156 (Accepted: a Convoy team wipe loses, no resumes) and GDD-D157 (Proposed: camping 9 m, kept plant). Checked against `design/gdd.md` Camping (l.419), walker sprint (l.431) and No revive (l.509).

**Verdict: FAIL** (two must-fix, both small). The Sim code is clean and deterministic. The plant rewrite is correct (per-site, hashed, no stacking, EX-5 cap, EX-6 clears), and the Convoy loss and the solo barricade are what the plan asks for. The failures are a golden pin the plan said would not move, and a D157 decision row that tells kr0 something the build no longer does.

## Evidence (headless .NET 8 harness, no Unity)

- Build: 0 errors.
- Scoped run `HardlightConvoy|HardlightStrike|HardlightSquad|HardlightWalker|HardlightMissionTune`: **157 pass, 0 fail** (matches the implementer).
- `HardlightGoldenHash|HardlightCoopReplay|HardlightRaidSpec`: 6 fail. Five are in the known cross-runtime baseline. **`DeckJuggernautPairKeepsItsStateHash` is new.** It passes on `origin/main` in the same harness (I built a copy of main in the scratchpad). It also passes on this branch with `CampBox` put back to 14. So `CampBox` 9 alone moves it.

## Must-fix

**M1. The golden pin `DeckJuggernaut` moves. The plan says no golden pin moves.**
- Where: `unity/Assets/Hardlight/Tests/HardlightGoldenHashTests.cs:101`.
- What: the pin is `15139856708183160491UL`. With `CampBox` 9 the .NET 8 harness gives `9613618218845476547`. The pair in `BossStage` stands still long enough to camp, and at 9 m the camping state changes, so the drones, walker and Juggernaut waits change with it. This pin agreed across runtimes before the change (it is not in the baseline 7), so Unity EditMode will now fail it.
- Fix: the verifier re-records `DeckJuggernaut` on Unity (kr0-linux) and checks it matches the harness value above. Then the implementer updates line 101 in the same push, and the BOARD note records that this pin moved with D157 (1). Rerun the whole GoldenHash class on Unity: other camping-sensitive pins may move there that the harness cannot see, because they already fail cross-runtime.

**M2. The D157 row says "a dash-hop does not reset" still holds. At 9 m it does not.**
- Where: `decisions/gdd-decisions.md:8` (GDD-D157 (1): "The rest of D145 (4) is unchanged (... a dash-hop does not reset ...)"). Also `unity/Assets/Hardlight/Tests/HardlightSquadTests.cs:354`, which now asserts the opposite behaviour: `Assert.IsFalse(m.Camping, "so the hops leave it")`.
- What: a dash carries the mech about 10.4 m, more than the 9 m circle. So a pilot who dashes back and forth every 2.5 s (10 heat a dash, about 4 heat a second, which can be sustained) is never flagged. D145's EX-1 guard is gone. kr0 will accept or reject D157 from that row, and the row hides this trade-off.
- Footprint alone cannot tell a 10 m dash shuttle from a 12 m strafe circle: a sample-centroid test would flag the 12 m circle that GF-6 wants left alone. So this is kr0's choice, not a code fix.
- Fix (architect): rewrite D157 (1) to say plainly "at 9 m a full dash leaves the circle: a pilot who dash-shuttles is not camping; a line strafe up to about 18 m still flags at its middle". Add the remaining option to the Options column: D157's path-length test (under 20 m walked in the window). Put it to kr0 as one question in `review/questions.json` before acceptance. Verifier: add a dash-shuttle camper (dash every 2.5 s, back and forth, for 60 s) to the `QaOpProbe` camp-share run at 8, 9 and 10 m. Record its flagged share in `tuning-runs/2026-11-21-op2-fixes.md` next to the ace and the camper.

## Should-fix

**S1. The Convoy still shows "CHECKPOINT" when a wipe can no longer return there.**
- Where: `Runtime/MissionHud.cs:236` (the toast on `HlEv.Checkpoint` V 0, emitted at `Sim/RaidConvoy.cs:284`). The test `Tests/HardlightConvoyViewTests.cs:248` pins the toast.
- What: under D156 a checkpoint is never used before the delivery, but the toast still promises the player a safety net. That misleads exactly the player D156 is meant to teach.
- Fix: add a Sim read, `public int ResumesLeft => Math.Max(0, Math.Min(Tune.MaxResumes, MaxResumes) - Resumes);`. MissionHud then skips the "CHECKPOINT" toast when `r.ResumesLeft == 0` (keep "RESUMED" for the after-delivery stand-up), and the view test is updated to match. MissionHud is not claimed: the juicer or the next claim does it.

**S2. The GDD text contradicts Accepted D156.**
- Where: `design/gdd.md:509` ("only a full team wipe goes back to the last checkpoint with everyone standing").
- Fix: gdd-keeper folds D156: in a Convoy, a team wipe before the delivery loses the mission like every other mission; the after-delivery wipe is an open question.
- Related: `decisions/gdd-decisions.md:7` (GDD-D158, Proposed, Crackdown thread) still says "a Convoy's in-mission resumes (D156) still play out". The architect of that thread should drop that clause.

**S3. The plan's Player moment, Fun criteria and Verifier accept line for item (1) describe the dropped resume.**
- Where: `BOARD.md:176` ("A Convoy wipe at the fork puts me back at stop 3 as I was"), `BOARD.md:177` ("a resume never starts weaker than its checkpoint"), `BOARD.md:173` ("a Convoy resume run that clears the act-2 leg at least once in 10").
- What: game-feel would grade against criteria that no longer exist. With no resumes, and with D158 Proposed making a lost mission lose the whole op run, act 2 solo gets harder, not fairer. GF-2 said act 2 "crushes a solo pilot".
- Fix (architect): restate them. For example: "a solo pilot with no resume clears the act-2 leg in at least N of 10 seeds", and "the solo barricade at 420 falls in about 9.5 s of starter fire". That second number is 420 / (4 x 11) = 9.5 s, not the plan's "about 8 s"; game-feel chose 420, not 350, so update the criterion and keep the number.

**S4. The after-delivery wipe (EX-3) is "open for kr0" but nowhere kr0 will see it.**
- Where: `Sim/RaidConvoy.cs:310-318`. It still stands the crew up without limit, against D156's "one rule for every mission". It is not in `review/questions.json` or the BOARD's Open questions.
- Fix (orchestrator): add one desk question: lose like before the delivery, or keep the stand-up. Sync the desk.

**S5. The TDD claim this change made false: "every number is a MissionTune field".**
- Where: `design/prototypes/hardlight-tdd.md:72` (*Tune:* "every number is a `MissionTune` field ...; the Setup wire and `StateHash` carry only the fields that differ from `MissionTune.Default`").
- What: `Raid.MaxResumes`, `SoloBarricadeScale`, `PlantDecay` and `CampSprintGap` are public mutable statics. They are not on the Setup wire and not hashed as values, so a peer with a changed value desyncs (the hash catches it only after the fact). Today only tests write them, and the tests restore them (`TearDown` in ConvoyFixTests, `try/finally` in ConvoyTests).
- Fix:
  - Add one sentence to the TDD: these four are `Raid` statics, defaults only, never set outside tests, not on the wire, and move into `MissionTune` when kr0 accepts D157.
  - Add a layering or grep check in `tests/` that nothing under `Runtime/`, `Net/` or `Lab/` assigns them.

**S6. The walker's camping gap changes a GDD rule with no decision row.**
- Where: `Sim/RaidWalker.cs:94`, against `design/gdd.md:431` ("a camping mech at any distance in sight beyond its charge range").
- What: the walker now sprints at a camper only from 3 m past its charge range. The plan calls this a bug fix, but the GDD sentence becomes false.
- Fix (architect): fold it into D157 as (3) ("a camping mech more than a few metres beyond its charge range: closer, its charge tell is the one tell"), so the gdd-keeper changes l.431 at acceptance.

**S7. Lost test pin.**
- Where: `Tests/HardlightSquadTests.cs:462`. The new trailing comment swallowed `Assert.AreEqual(5f, HlTune.CampAfter);`, so `CampAfter` is no longer pinned.
- Fix: end the comment before that assert, or move the assert to its own line.

**S8. The juicer's view rules have no tests, and one PlayMode test message is now false.**
- `StrikeHudText.KeptNear` and `KeptAlphaAt` (`Runtime/MissionViews/StrikeHud.cs:44-65`) are untested. The juicer listed the cases: null when nothing kept, a dead mech, a non-Open site, the nearest wins; alpha steady when climbing or reduced, and between 0.28 and 0.56 while draining.
- `Tests/PlayMode/PlantHoldPlayTests.cs:66` still says "letting go starts the hold over". It passes only because `PlantShare` is 0 while nobody holds.
- Fix (next claim on `Tests/HardlightStrikeViewTests.cs` and the PlayMode file): add the KeptNear and KeptAlphaAt tests. In the PlayMode test, assert that `r.PlantProgress(1)` is above 0 after letting go, and that the second hold plants in about PlantHold minus the kept progress, not PlantHold.

## Nits

- `decisions/gdd-decisions.md:8`: the D157 Status column names `MissionTune.PlantDecay`, but the field is `Raid.PlantDecay` (`Sim/RaidStrike.cs:47`). Also, D157 (2) does not mention the EX-5 cap: kept progress is at most PlantHold - 1, so a shove at 3.9 s keeps 3 s.
- `design/prototypes/hardlight.md:50` still says "`ConvoyView`'s bar still divides by `Tune.BarricadeHp` (a view follow-up ...)". The juicer fixed that (`ConvoyView.cs:505`), so drop the clause.
- `Tests/HardlightStrikeTests.cs`, `EX6_APlant_ADisarm_AndAGoneSupport_ClearTheProgress`: the disarm half cannot fail. A planted site's `Plant` is already 0, because `updatePlanting` zeroes every non-Open site each tick. So `s.Plant = 0` on disarm (`RaidStrike.cs:250`) is redundant and untested. Either drop the redundant assignment or say in the test that it is a guard.
- `Runtime/MissionViews/StrikeHud.cs` is 380 lines, past the ~300 habit. The juicer already lists a `StrikeRing` split as a later tidy.
- Implementer finding (b), the line-strafe flicker up to about 18 m: this is not new. At 14 m the same flicker ran up to 28 m lines, so 9 m narrows it. It only needs the D157 wording in M2.

## Checked and fine

- **Determinism.** `StrikeSite.Plant` is hashed. `plantNew` and `plantLeg` are transient per tick and fully rewritten before each read. Iteration is in list and index order. No clock, Unity or allocation in the tick, except `plantLeg` growing once.
- **Plant rules.**
  - Two holders add `dt` once; the first holder by index plants, with its own leg.
  - Let-go V -1 still fires, and a plant clears the holders.
  - The PlantStart beat fires once per 15 ticks of held progress.
  - Strike `Id` equals its index in `Strikes` (`RaidStrike.cs:84`), so the indexing is safe.
- **Convoy.**
  - `Math.Min(Tune.MaxResumes, MaxResumes)` makes the first pre-delivery wipe the loss through `Raid.lossCheck` (`Raid.cs:750`).
  - The after-delivery branch is unchanged.
  - `barricadeHp()` is one function for the start and a resume. `Mechs` never shrinks, so EX-4 holds.
- **Views.** The juicer touched no `Sim/` file (the empty diff hash is confirmed by the file list). `StrikeHud` uses existing APIs (`Dist`, `StrikeLook.PulseHz` 1.6, `Feel.FeelSettings.Reduced`, `PlantProgress`, `BarricadeMax`), and none of them mismatches the Sim. Unity compile and EditMode are still owed.
- **Protocol 29** is noted as a sim change with no message change.

## Hand-off

- **Implementer, round 2:** M1 (after the verifier records the value), S7.
- **Architect:** M2, S3, S6, and the D157 nits.
- **gdd-keeper:** S2.
- **Orchestrator:** S4, and the desk sync for M2.
- **Next view claim:** S1, S8.
- **Verifier:** the M1 recording, the M2 dash-shuttle probe, the full GoldenHash class on Unity, then the Unity compile and EditMode for `StrikeHud` and `ConvoyView`.

## Round 2 (reviewer, 2026-11-21)

Fix commit 92218b14 (12 files). **Verdict: PASS with should-fix.** Both must-fix items are resolved. Six of the eight should-fix items are done. One is handed to the gdd-keeper, and one is half done. The fixes add no new determinism or rule risk.

### Evidence (headless .NET 8 harness, rebuilt from HEAD 92218b14)

- Build: 0 errors.
- `HardlightGoldenHash|HardlightConvoy|HardlightStrike|HardlightSquad|HardlightWalkerMenace`: 132 pass, 3 fail. The 3 are the known baseline (Level1SoloRun, Level1SoloWithAnElite, Level3PairWithLoadouts). **`DeckJuggernautPairKeepsItsStateHash` passes** at the new pin.
- Node: `tests/hardlight/layering-check.mjs`, `tests/tools/desk-check.mjs` (87 checks, with the two new questions), `boards-check` and `tools/review/build.mjs check` all pass.
- Not run here: the view tests (`HardlightConvoyViewTests`, `HardlightStrikeViewTests`) and `PlayMode/PlantHoldPlayTests` are Unity-only. Unity compile, EditMode and PlayMode are still owed to the verifier.

### Must-fix

- **M1. Resolved, pending Unity.** `HardlightGoldenHashTests.cs:101` is now `9613618218845476547UL`. The cause and the old value are in the comment. The comment also says the verifier must confirm the value on Unity EditMode (Mono) before the push, and that still holds: the value comes from the harness only. Rerun the whole GoldenHash class on Unity, as round 1 asked.
- **M2. Resolved.** D157 (1) now states plainly what 9 m does: a dash shuttle is never flagged, and a line strafe under about 18 m can flicker. The Options column lists 11 to 12 m and the path-length test, with what each costs. The verifier line on the BOARD adds the dash-shuttle probe at 8 to 12 m. Desk question `q-camp-box-dash` puts the choice to kr0 in plain words, with three options. The Squad test that asserts "the hops leave it" now matches the row.

### Should-fix

- **S1. Done.** The Sim read `Raid.ResumesLeft` is as asked. It is a view read: not hashed, not written. `MissionHud` skips the CHECKPOINT toast at 0 and keeps RESUMED. There are two view tests: one at `MaxResumes` 1, restored in `finally`, that asserts `ResumesLeft == 1` first, and one at the default 0. The `break` inside the `if` leaves the switch, which is correct in C#.
- **S2. Handed off, not done.** `design/gdd.md:509` still says "only a full team wipe goes back to the last checkpoint". The BOARD has a "For gdd-keeper" line that also scopes lines 41, 147 and 596 to D158. That is the right owner, but the GDD contradicts Accepted D156 until the gdd-keeper runs. Run it before this slice is called Done.
- **S3. Done.** The Player moment, the Fun criteria and the verifier accept line are restated for no resumes: 3 of 10 seeds for a solo ace, and the barricade falls in about 9.5 s.
- **S4. Done.** Desk question `q-convoy-after-delivery-wipe` is added, and D158 points to it. The questions are on the dev branch only: sync the desk after the push to main, and not before.
- **S5. Half done.** The TDD sentence is in (`hardlight-tdd.md:72`, the Convoy paragraph). The `tests/` check that nothing outside tests assigns the four statics was **not added**. A grep today finds no such assignment under `unity/Assets` outside `/Tests/`, so there is no risk yet. It is a guard for later: add one regex to `tests/hardlight/layering-check.mjs` that fails on `(MaxResumes|SoloBarricadeScale|PlantDecay|CampSprintGap)\s*=` outside `Sim/` declarations and `Tests/`. This can wait for the next claim on that file.
- **S6. Done.** The walker sprint gap is D157 (3), with its GDD sentence named for the gdd-keeper at acceptance.
- **S7. Done.** `CampAfter` is pinned again on its own statement.
- **S8. Done.** There are six tests:
  - `KeptNear`: none kept, a spectator, a dead mech, Planted and Blown sites, the nearest wins, and the `KeptR` limit.
  - `KeptAlphaAt`: steady when not draining or with reduced effects, and breathing between 0.28 and 0.56 with a real swing.
  - The geometry is in metres (`LegX` is the cell + 0.5), and `KeptR` is 18. So the 3/9 m and 8/4 m cases and the "past KeptR" case hold.
  - The PlayMode test now asserts that kept is above 1 s after letting go, and that the second hold plants in `PlantHold - kept + 0.3` s. That fails if the progress resets, so it tells the two cases apart.

### Nits (round 1, still open; none block)

- `decisions/gdd-decisions.md` D157 Status now names `Raid.PlantDecay` and `Raid.CampSprintGap`, and (2) states the EX-5 cap. Fixed.
- `design/prototypes/hardlight.md:50` still says "`ConvoyView`'s bar still divides by `Tune.BarricadeHp` (a view follow-up ...)". Drop the clause.
- `RaidStrike.cs:250` disarm `s.Plant = 0` is still redundant, and the EX-6 test cannot fail on it. Leave it as a guard, but say so in the test.
- New: the BOARD plan bullet "(1) Convoy wipe resume, D156" still describes the resume modes and says "MaxResumes 3 unchanged", but the build has `Raid.MaxResumes = 0`. The header above it says D156 means no resumes, so this is only stale. Mark (1) as superseded by D156, or trim it at the BOARD trim.

### New issues from the fixes

None. Every fix in `Sim/` is one read-only property. The test changes restore every static they touch. The desk JSON passes `desk-check`.

### Hand-off

- **Verifier:** Unity compile, EditMode (the whole GoldenHash class, to confirm `DeckJuggernaut` 9613618218845476547) and PlayMode (`PlantHoldPlayTests`); the dash-shuttle probe; then push, then the desk sync.
- **gdd-keeper:** S2 (`gdd.md:509`) before the slice is Done.
- **Next claim on `tests/hardlight/layering-check.mjs`:** the S5 guard.
- **Spec owner:** the `hardlight.md:50` nit.
