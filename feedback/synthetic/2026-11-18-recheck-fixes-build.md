# Release pass: fixes for the playtester re-check (run 2), implementer build note

Input: `feedback/synthetic/qa/2026-11-18-playtester-run2.md`. Branch `ui-pass` (worktree `Metr0niks-release-play`). View side only; `Core/Campaign/Ops.cs` untouched. After captures: `art/hardlight/playtest/2026-11-18-recheck/after/`.

| # | Finding | Fix | Files | Capture |
| --- | --- | --- | --- | --- |
| 1 | Blocker: op 2 starts with no Convoy or Strike view | `OpFlow.ViewsBuilt(kind)` (Runtime), off for Convoy and Strike until Foundry slice V-c. `OpFlow.Playable(id)` = `Ops.Startable` and every step has views. City map: LOCKED · COMING SOON in gunmetal, no resume, a "Coming soon: the Convoy and Strike raids are not in this build yet" note; `HlGame.PickOp` and `OpFlow.SoloDrop` refuse a viewless step (a resume code into op 2 lands on the map with the note; LEAVE OP still works). Dev `op N` sets `OpFlow.DevViewsBypass` (reset each Play); `convoy` / `strike` never go through an op | `Runtime/OpFlow.cs`, `Runtime/HlGame.Ops.cs`, `Runtime/Ui/CityMapScreen.cs`, `Dev/DevConsole.cs` | 01, 03 |
| 2 | Op loss shows the climb's words | Op branch: `ReportScreen.OpDestroyedLines`: LOST "N raid scrap and this Convoy's progress" (the wave only on an Uplink), "OP LOST · BACK TO STEP n KIND", no LEVEL or WAVE line. The button reads BACK TO THE GARAGE (where it goes: `OpFlow.Lost` returns Garage; I did not change the flow to the map) | `Runtime/Ui/ReportScreen.cs` | 02 |
| 3 | Netsight Bandwidth bar full at 0 | The Filled image gets `HlUi.Fill`. Also `HlUi`'s cached sprites are remade when Unity destroyed them (`??=` kept dead sprites after a test run's asset unload; 5 UiBuild tests failed in the long-lived Editor) | `Runtime/Ui/NetsightScreen.cs`, `Runtime/Ui/HlUi.cs` | 05, 05b |
| 4 | Far camera: boss bar jumps to the bottom | The live HUD keeps the bar home at the top (`BossBarPlace.Home`) and fades it to 35% while the boss's head-to-core column is under it (`AlphaFor`). `Choose` stays for its tests. Note for the reviewer: this trades QA-1's "the core is never under the UI" for a faded bar | `Runtime/Ui/BossBarPlace.cs`, `Runtime/HlHud.cs` | 06, 07 |
| 5 | Threat marks pile over the stat block and bar | `HlHud.ClearOfHud` slides an edge mark in along its own ray until clear of `BusyFor` rects plus the boss bar | `Runtime/HlHud.cs` | 06 |
| 6 | Label collisions | Pod arrow labels stack a row down (`HlPodHud.StackLabel`); pod tags keep out of the CONTRACT strip (`LoopHud.KeepWithStrip`) | `Runtime/Feel/HlPodHud.cs`, `Runtime/Ui/LoopHud.cs` | 06 (OVERCLOCK 78 M and REPAIR 77 M apart) |
| 7 | City map contradictions | A district this build cannot play says COMING SOON (name, card sub line), grey ground and blocks, no pulse; a disabled button (OP 2 IN PROGRESS) is gunmetal with grey words | `Runtime/Ui/CityMapScreen.cs` | 01, 01b, 04 |
| 8 | Crackdown, OVERCLOCK chip, `hud off` | Crackdown is its own block 10 px under the scrap: "CRACKDOWN · TIER n" (22 px), the ticks, a 12 px bar. The effect chip: name and seconds, then the 22 px line, then the bar at the foot (nothing overlaps). `hud off` hides the pod arrows, beacons and PODS box | `Runtime/Ui/CrackdownMeter.cs`, `Runtime/Ui/EffectsRow.cs`, `Runtime/Feel/HlPodFx.cs` | 08, 09 |
| 9 | DESTROYED BY on death | **Skipped**: the sim exposes no killer. `HlEv.MechHit` carries only how (0 shot, 1 ram, 2 collapse, 3 drop-in), not the enemy kind; a real line needs a Sim change (an attacker id on MechHit) | n/a | n/a |

## Tests

Recompile: 0 errors. EditMode in the open Editor:

- HardlightCityMapViewTests 37/37 (new: ReleaseGate_Op2IsComingSoon, ReleaseGate_FlippingTheViewsFlag_UnlocksOp2, ReleaseGate_TheDevBypass_PlaysOp2, ReleaseGate_AResumeIntoOp2_OpensTheMap, AnUnbuiltOpsNode_SaysComingSoon_NotOpen, WhileOp2Runs_Op3sButton_IsGunmetalAndDisabled; Foundry tests now build the views with `BuildFoundry()`)
- HardlightOpFlowTests 41/41 (new: ReleaseGate_ConvoyAndStrikeShipWithoutViews, ReleaseGate_SoloDropIntoAViewlessStep_OpensTheMap)
- HardlightReport* 24/24 (new: AnOpRaidDeath_SaysOpLost, AnOpUplinkDeath_KeepsTheWave, AClimbDeath_KeepsTheClimbWords)
- HardlightUiBuildTests 77/77 (new: Netsight_BandwidthBar_IsEmptyAtZero_AndFullAtMax)
- HardlightHudLayoutTests 32/32 (new: boss bar home and fade, edge marks clear the HUD, pod labels stack, pod tags off the contract strip, Crackdown block, effect chip rows)
- HardlightNetsight* 59/59, HardlightCrackdown* 10/10, HardlightTip* 74/74
- Also: HardlightShipCheckTests 23/24 (1 inconclusive: the batch canvas is 1280x720), HardlightKrewCommsTests 15/15, HardlightOverclock* 39/39, HardlightFeelTests 71/71, DevConsoleTests 84/84
- `npm test`: pass

## Not done / notes

- No OVERCLOCK chip capture: no dev command grants the effect; the layout is held by the test.
- The op 2 card's sub line wraps to three lines while it is in progress and locked (03); readable, could be shortened.
- The playtester's "give the edge marks a shape that says what they are" is not done (only the clamp was asked).
- Flip `OpFlow.DefaultViews` for Convoy and Strike when slice V-c lands (one line; the city map tests' `ReleaseGate_*` then need their expectations moved).

Sim events for the juicer: none new (view-only pass).

## Review follow-up (pass-with-fixes, `2026-11-18-recheck-fixes-review.md`)

1. Boss bar fade: the beat cue keeps full alpha and the name never goes under 0.5 (`BossBarPlace.NameFloor`). Each has its own CanvasGroup that ignores the bar's group. Track and pips still fade to 35%.
2. `OpFlow.SoloDrop` checks the whole op for views before the rest-stop return, so resuming op 2 at a Safehouse goes straight to the map note. Turning on views for Convoy alone no longer plays op 2; the whole route must have views.
3. Tests: `ReleaseGate_AnOp2ResumeAtItsRestStop_GoesToTheMapNote_NotTheSafehouse`, `ReleaseGate_PickOp_RefusesAnOp2InProgress_AndChangesNothing`, `TheInProgressComingSoonCard_HasATwoLineSubHead_AndLeaveSaysWhatIsKept`.
4. City map card: `SubLine` gives two lines (for op 2 in progress: "COMING SOON · STEP 1 OF 5"). The Leave button reads "LEAVE OP n · keeps scrap, unlocks, paid steps" (`Campaign.LeaveOp`). The note says the op restarts at step 1.
5. DevConsole in release builds: the `Hardlight.Dev` asmdef has `defineConstraints: UNITY_EDITOR || DEVELOPMENT_BUILD`, so it is compiled out of non-development players. `HardlightBuild.cs` only adds `BuildOptions.Development` with `-hlDevBuild`, and no Runtime asmdef references `Hardlight.Dev`. `OpFlow.DevViewsBypass` is set only by `Dev/DevConsole.cs`, so it stays false in a release build and also resets at every Play (SubsystemRegistration).

Counts after the follow-up: HardlightCityMapViewTests 40/40, HardlightOpFlowTests 41/41, HardlightHudLayoutTests 32/32, HardlightUiBuildTests 77/77, HardlightShipCheckTests 23/24 (1 inconclusive, the 1280x720 batch canvas).
