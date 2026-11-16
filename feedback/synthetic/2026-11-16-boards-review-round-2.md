# Boards slice review, round 2 (reviewer, 2026-11-16)

Branch `boards` tip 9261c93f against round 1 tip 060a6d68 and `origin/main`. Read only (no Unity run, no test run: I read the diff, the tests, `boards-v0.json` and the BOARD note). Round 2 of 3. Round 1: `2026-11-16-boards-review.md`.

## Round 1 must-fixes

**1. Lettering crops: fixed, with a test that can fail.**
- `tools/boards/pack_v0.py` now finds text lines from the pixels (`ink_lines`) and writes them as `ink` into `boards-v0.json`. The JSON holds the lines I expected: `a-officer-drones` 0.858 to 0.901, `b-exec-smile` 0.822 to 0.917, `b-grin` two lines, `b-helper-bot` three.
- `a-officer-drones` `Pic` bottom is now 0.835, so it clears the 0.858 line with room. `b-exec-smile`, `b-grin`, `b-helper-bot`, `b-umbrella-family`, `a-eye-crowd` and `a-feeds-all` are tightened.
- `Lettering_PictureMissesEveryInkLineTheAtlasPixelsHold` checks every `Pic` against the packer's ink lines, so it no longer compares the hand `Bands` with themselves. `Lettering_NoDarkInkLinesInAnyPictureCropOfTheAtlas` runs the same finder in C# on the atlas JPEG crop and asserts `full > 0` for every cut that has ink lines, so it cannot pass by finding nothing. That is the meaningful part.
- Limits, none blocking:
  - Both finders ignore light text (Chinese lines, `f-eye-truss`'s garbled band). Those stay on the hand `Bands`, and `f-eye-truss` has no ink entry. The BOARD note says so. The hand `Bands` for those cuts are still only checked against themselves.
  - A crop that slices a line through its letters leaves under 6 whole components, so the finder reads 0 lines. The Python tests it against 0.5 percent slack, so the first test covers this case. The C# crop test alone does not.
  - The Python finder runs on the original, the C# one on the 2048 JPEG; thresholds are in fractions of the cut, so they agree. Fine.

**2. Rooftop boards: fixed in effect, but a rule was relaxed.**
- Scaffold is 9 m (`Billboards.ScaffoldH`). `KeepBox` now measures a perch against the panel only for Rooftop as well as Pole. The panel bottom sits 9 m over the roof, so the 3D distance to any perch is at least 9 m and the 6 m rule holds for the panel.
- The legs and scaffold are not measured. The plan clause "no rooftop board within 6 m of a sniper perch" now holds for the panel only. The implementer's argument (the perch lattice puts a perch within 0.5 to 1.6 m of every roof edge) is sound, and the code and `hardlight.md` say it plainly. This is the architect's and kr0's call (Open call 1 on BOARD.md is still listed as open). I read it as acceptable. The test `KeepOut_NoBoardWithinSixMetresOfAPerchSpawnOrLanding` uses `KeepBox`, so it follows the new rule.
- No sim or collider effect. `git diff origin/main...boards` shows nothing under `Sim/`, `Gen/` or `Core/`; the `RaidWorld.cs` change in the round 2 diff is the `grid` merge from main. `RaidSniper` perch code (`PerchDx/PerchDz`, `gatherPerches`) is unchanged and reads the voxel grid, not boards. Boards have no collider (BOARD note, `Bound`/`Lo`/`Hi` are view boxes). Sniper cells are untouched.
- Count: 6 to 9 boards claimed on 38 of 40 seeds, cap 8 (drop-in pass can add one), seeds 1 and 32 with 5 and 4. `Rooftop_SixToEightOnMostSeeds` asserts 20 of 40 seeds with 6 or more and `over == 0`. That is looser than the note's 38 of 40; fine as a guard, but the 38 is unpinned.
- Fun risk: a 12 m panel on 9 m legs over a 16 to 48 m roof is a 15 m structure. The sweep found 9 m and 12 m both give 96. Prefer 9 m. Whether stilts read as a billboard or as a floating sign is for game-feel on the captures; ask for one frame from the street.
- Cost of the choice: the whole "no sniper perch beside a board" clause is gone for the scaffold, so a sniper stands next to the legs. Cosmetic only.

**3. Placement time: acceptable, record it properly.**
- Round 2 reports 46 to 88 ms, mean 70 ms (scan 15 to 18, keep-out 5 to 8, roofs 0.4, poles 3, passes 46 to 50), once per raid build, against a 1.1 s raid build and a 3 s budget. Round 1 was 47 to 178 ms and could run twice. Roof candidates and the flood-fill key are now cheap, the second order reuses the candidates, and the Stopwatch, `why` and `LastProfile` are `#if UNITY_EDITOR`.
- Under 60 was not met and the 20 ms plan number is wrong. 70 ms once, off the frame loop, on a loaded machine is acceptable at raid build; the tuning run shows `raidBuildMs` 1110 to 1150 on versus 1081 to 1234 off, inside the noise. Not a blocker. Two asks: (a) the numbers sit in BOARD.md only, so put the 46 to 88 ms table in `tuning-runs/2026-11-16-boards/summary.txt` (it holds raw Unity logs, no placement table); (b) amend the plan's 20 ms to about 70 ms so nobody chases it. A worker thread would only matter if this runs on every respawn, which it does not.

## Determinism

- Sound. Own salt `0x0B0A2D`, `HlDressing.Hash`, integer hashes, sorted lists with a total-order tie-break, dictionaries and sets only looked up. Round 2 adds only a list and a flag; no new `Time`, `Random`, `Camera` or `Application` read in placement (`lensCam` is in the mesh/tick path and is now reset on rebuild). `Billboards.Place` takes a `District`, a seed and the item list and returns a list: a pure function. Boards are drawn from that list per region, so views are functions of the list.
- The pinned-hash test `Place_BoardListHashIsPinnedForSeeds1_4And42` is meaningful: FNV-1a over Kind, Fac, Cut, Dir, position to 0.01 m, and the Torn/Tagged/Upgraded flags, plus the count. It has a hole: the pins were recorded on one machine (BOARD says so); the cross-machine check only exists when the verifier runs it on a second platform. Ask the verifier to run it on the Windows or Mac player once. It also pins the dressing (input) as well as the placement, so a legitimate `HlDressing` change fails it; the message says re-record only on a deliberate change, so that is intended. Size and band are not in the hash; a face resize would pass.
- Floats: `FaceAt`, `Cell` and the cone test use floats; positions are `x + 0.5` and exact integer offsets. `Mathf.Sqrt` in `DistToBox` is only compared, not branch-hashed. No change from round 1's read.

## Faction separation

- The new corner clause `CornerGap = 15` fires for faces at right angles within 15 m horizontally on the same `StreetY`; `Conflicts_RoundACornerAtRightAngles` tests inside, outside and a different street level. Back-to-back is still not a conflict. One gap remains: it is 2D and ignores `Dir` pairs that are neither equal, opposite, nor at right angles (none exist: dirs are 4). Fine.
- Megacorp faces only on Megacorp-kind buildings, State everywhere else, locks per building (`Lock`), podium plate never on a megacorp face. Unchanged and tested.
- The drop-in fallback: a loose pole may stand beside AC units when nothing else gives the view its face. It still goes through `ConflictsAny`. State 40 of 40, megacorp at least 39 of 40 on the test (`LessOrEqual(miss.Count, 1)`); BOARD says both earlier misses now pass, so the allowance of 1 is slack. Tighten to 0 once the verifier confirms 40 of 40, or the test will hide a regression to 1.

## Should-fix and nits

- BOARD.md Open call 1 (rooftop rule) and call 2 (placement time) are still listed as open above the round 2 note. Close them, or ask kr0 to accept in `review/questions.json`.
- Item 4 (`IsVault` after the plaza merge) is still the plaza thread's; the no-board-on-vault test (seeds 1 to 40) guards it. Keep that on the merge note.
- Night flood: left to the tech-artist with the same-commit rule, written down. Good.
- `Rooftop_LogsTheCountForEachScaffoldHeight` mutates the static `ScaffoldH` with try/finally; safe in a single-threaded EditMode run, but it ends in `Assert.Pass()` so it asserts nothing. Fine as a log; label it `[Explicit]` so the run does not spend 4 sweeps each time.
- The Walker skin failure was recorded as the Null device, and round 2 ran with the display: 2030 total, 2015 passed, 0 failed. That matches my round 1 reading. I did not re-run it.
- Scope: the diff also carries the merge of `grid`, `helpers` and `detmath` docs from main (88 files). `git diff origin/main...boards` is the boards diff and is clean of Sim.

## Verdict

**Approve with notes.** All three must-fixes are done and tested, no Sim, Gen or Core file differs from main, determinism holds, and faction separation has the corner clause. The relaxed perch rule for rooftop legs is a deliberate call that kr0 should see.

Shortest list (none blocks the merge):
1. kr0 to accept the rooftop rule (panel measured against perches, legs not; 9 m scaffold) and the 70 ms placement time; close Open calls 1 and 2 on BOARD.md and amend the plan's 20 ms.
2. Verifier: run `Place_BoardListHashIsPinnedForSeeds1_4And42` on a second platform; write the placement table into `tuning-runs/2026-11-16-boards/summary.txt`.
3. Tighten the megacorp drop-in test to 0 misses if the verifier sees 40 of 40; mark the scaffold sweep test `[Explicit]`.
4. Game-feel: one street-level frame of a rooftop board on its 9 m legs.
