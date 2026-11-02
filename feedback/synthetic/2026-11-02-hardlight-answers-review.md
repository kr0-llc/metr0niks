# Hardlight answers (GDD-D59..D67): verifier play check and review (2026-11-02)

Scope: `git diff 0381d3d..b2c4d55 -- unity/Assets/Hardlight` (seed per raid, half scrap, air dash, MechScale 0.8, pod beacons, Tripo meshes) against `decisions/gdd-decisions.md` D59 to D67. Severity as in `2026-11-02-hardlight-m1-review.md`: High blocks a start-to-extract run or breaks a decision, Medium should be fixed now, Low can wait.

**Verdict: the game works.** No High item. Two Medium items. Console: 0 errors, 0 warnings from the game over the whole session (only UAC1001 serialization analyzer warnings on `HlGame`, `NetsightView`).

## Test counts

| Run | Result |
| --- | --- |
| `unity recompile` | zero errors |
| EditMode `--filter Hardlight` | 176 / 176 |
| PlayMode `--filter Hardlight` (`--async_tests`, then `test status`) | 9 / 9 |
| `npm test` | passes (all checks) |

Caveat: the tree under test was b2c4d55 plus another agent's uncommitted work (`HlGame`, `HlRunner`, `GarageScreen`, `Raid.cs`, `Net/`, `Garage/`, "look 2" grade in `HlRunner.InkGrade` and `HlInkLit.shader`). The shared Editor recompiled twice mid-Play (script reload wipes `HlGame.Instance`, then the Editor pauses); I set `ScriptCompilationDuringPlay` to 1 for the run and put it back to 0.

## Play log (`HardlightRaid.unity`, Editor, save redirected to a temp folder; kr0's save untouched)

| Step | Result |
| --- | --- |
| Title with kr0's old save | "Continue - Level 2", bank shown: the old save (with the removed `ClimbExtracted` field) loads |
| New campaign (UI handler), garage | level 1, seed label "(random)", plan card matches the raid |
| Typed seed: `kr0`, blank, 12 digits, `12345` | words hash to a stable seed (657191403 both times); blank rolls; 12 digits hash; `12345` used as typed |
| Drop in | save written first (`InRaid`, seed); HUD chip and report both show the seed; pods drop |
| Move, ground dash (10 m), jet (~15 m up), air dash (8.9 m in 3 directions; the 4th hit a wall), landing re-arms | OK; a second air dash in the same airtime is refused |
| Minigun, kills, scrap, Bandwidth fill | OK |
| Tab brace, Blackout (-40), Structural mark (-30; pillar 172 to 35 hp) | OK, braced mech does not move |
| Pods: two taken on foot, one lost at death | OK |
| Autopilot wave 1 to 5 (one armour top-up by eval), then Extract prompt | prompt text right; Enter extracts: level 1 to 2, bank 218, `InRaid` false, one write |
| Death by standing still (twice) and by Abandon from pause | report "MECH DESTROYED", level reset, bank kept |
| Esc pause (`SetPaused`), F1 (`TripoKit.Set`), second and third raid, Settings | tick stops while paused; both looks render; no errors |
| Speed | about 225 fps in the background Editor, 0.34 ms per sim tick |

Not exercised with real devices: the Editor was not focused, so injected keyboard and mouse events were dropped. Menus used the buttons' click handlers; the raid used `ScriptedInput`. Key paths (Tab, Enter, Esc) stay covered by `MenuInputPlayTests` and `NetsightPlayTests`. Captures: none, because nothing looked broken.

## Bugs and risks

| # | Sev | Where | Problem | Suggested fix |
| --- | --- | --- | --- | --- |
| R1 | Medium | `Sim/RaidRules.cs:16` `LevelPlan.For(seed, level)`, `Runtime/Ui/ReportScreen.cs:88` | The plan is drawn level by level from one stream, so the same seed gives a different contract, condition and twist at another level. After a death the climb is back at level 1, and an extract moves up a level, so typing the report's seed does NOT replay that raid, though the report says "type it in the garage to replay". | Show "SEED s, LEVEL n" in the report and accept a level with the seed, or change the line to "same seed, same level". Cheapest: report line "seed s at level n; reach level n to replay". |
| R2 | Medium | `Sim/RaidEnemies.cs` drone fire, `Raid.cs` spawn | No grace at drop-in: the first drones start hitting within seconds, and an idle mech is dead in about 18 s at level 1 (seen twice; armour 100 to 37 in 13 s). A first-time player reading the HUD dies on wave 1. | Hold drone fire until the mech has moved or 6 to 8 s have passed on wave 1 only (game-feel to confirm). |
| R3 | Low | `Sim/RaidCombat.cs:233` | `Math.Round(n * 0.5)` rounds half to even: a drone's 3 to 5 scrap becomes 2, 2, 2 (1.5, 2, 2.5), so a normal drone kill is always 2 cubes and the range is gone. Walker 4, 4, 5. | `Math.Round(x, MidpointRounding.AwayFromZero)`, or round once per raid at the Perfect multiplier. |
| R4 | Low | `Sim/RaidEnemies.cs:91` | The drone sight ray still ends at `p.Y + 6`, now 75% of the 8 m mech instead of 60%. Other lines were scaled (`6f * MechScale` at line 32). | Use `HlTune.ChestY + MechScale` or `6f * MechScale`. |
| R5 | Low | `Sim/RaidWorld.cs:173` | Scrap magnet aims at `q.Y + 4`, not scaled (3.2 now). | `4f * HlTune.MechScale`. |
| R6 | Low | `HlTune.PileReach` | The Heavy's reach shrank 20% (8.75 m to 7 m) with the mech; D64 only asks for size. Enemies keep their size. | kr0 to confirm, or keep reach at `LenK * 1.4`. |
| R7 | Low | `Runtime/Ui/ReportScreen.cs` | At level 1 a death reads "Climb lost: 1 to 1". | Say "Back at level 1" when both numbers match. |
| R8 | Low | `Resources/Meshes/*.glb` | 25 MB of GLBs (six files at about 4 MB) sit in `Resources`, so they ship in every build and live in git. | Move to cloud storage when the repo size bites (CLAUDE.md), or Addressables later. |
| R9 | Low | `Runtime/Feel/PodWatch.cs`, `LoopHud` chip | The chip "LEVEL n - CONDITION - SEED 9 digits" is about 30 characters and runs past the Bandwidth panel in cyan over the street; the pod status line has a long dark strip behind "POD 1". | Move the seed to a second line under the chip; narrow the strip. |
| R10 | Low (question) | `HlGame.DropIn`, `Raid` ctor | The seed changes the RNG and the plan but not the map (`districtSeed` stays `HlTune.Seed`). A typed seed will not give a different street. | State it on the garage label, or leave for GF-12. |
| R11 | Low (process) | whole tree | Another agent edits `Hardlight/` while the Editor is in Play, and the recompile wipes the run (`HlGame.Instance` null, Editor paused). | One owner of the Editor per window; `play.lock` should also cover edits to `unity/Assets`. |

Checked and fine: StateHash covers `AirDashReady`, the pod set and `Rng.S` (seed); `HlSeed.Roll` and `Parse` land in 1..2^30-1 so `Validate` always passes; the Sim has no clock or Unity RNG (entropy comes in from `HlGame`); `BeginRaid(seed)` writes the seed before the first tick; an old save loads; air dash, scrap and size changes have tests (`HardlightDecisionTests`); pods expire only at the Extract prompt (D62); Blackout name and brace match D67; Tripo views unregister in `OnDestroy`.
