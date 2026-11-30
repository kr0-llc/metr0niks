# S2 review: the Uplink raid without counted waves (GDD-D209)

Reviewer, 2026-11-30. Branch `s2-uplink` (`870f1e0c9..ab22cb7d6`, 3 commits), read cold against BOARD.md plan slice S2, GDD-D209 (with kr0's Crackdown correction), game-feel GF-4/GF-10 and exploit-hunter EX-4. Code read only; Unity not run. One round (kr0 2026-11-23): must-fix goes back to the implementer once, minor items fold into the next slice's plan.

**Verdict: two must-fix items.** The rules match D209 (1) to (6): the terminal lights and stays locked at the drop, the trail is laid, the trickle starts 10 s after the drop, rosters 2 to 4 land 1.75 s after splices 1 to 3, the hack is gated only by the splices, the activation cancels responses that have not landed, the full Crackdown table runs from the drop, x2 and the cap of 6 apply from splice 3, and the twist pool is Deeper insertion only. Determinism is sound: every draw uses the raid Rng in tick order, the candidate scans run in node order, `HashResponses` covers the pending list and anchor, and `uplinkOpened` is unhashed but only affects dev jumps. Liberation, Convoy and Sabotage are untouched: `Responses` is false for any kind but Uplink, the Liberation `PreClimax` and `CrackdownLate` branches are unchanged, and the Liberation and Convoy goldens did not move. At alert 1 the extra Crackdown pressure is bounded: tier 0 until about 300 points, trickle cap 2, hunter cap 5 until splice 3.

## Must-fix (implementer, once)

### M1. Splice responses can land on a mech (rule mismatch; solo and co-op)
`RaidRelays.pickResponse` measures 60 to 100 m from the anchor only. The anchor is the splicer's position at the splice, frozen for the whole roster. The pick never checks distance to any living mech. GDD Waves, Drop-in: "Each lands on open ground away from the mechs". `pickSpawn`'s band path enforces this for every mech (`d < lo` → near).
- **Solo:** the cone points toward the next goal, which is where the pilot is heading. A roster drops one unit per stagger over several seconds, so a pilot who walks or dashes 60 m toward the next relay runs into the arc and later units drop on top of them.
- **Co-op:** the partner can be standing anywhere in the arc.

**Fix:** in every pass, skip nodes within `HlTune.SpawnNear` of any living mech; `SpawnFar` for pass 0 is better. When no node qualifies, fall through to the band rule as now. **Test:** a pilot teleported into the arc between drops gets no unit within `SpawnNear`. A pair with the partner standing at the arc's middle gets the same.

### M2. Unity-tier rules tests for the old Uplink waves are red and were not rewritten
These classes are excluded from simtest (`tests/sim/exclude.txt`) and unchanged in the diff. On the S2 code they fail. The utest cache run `~/.cache/metr0niks-utest/runs/2026-11-30T00-48-04-360Z/shard*.xml` shows the failures, and the later 01:27 `--changed` run did not include these classes. So the hand-off's "LabArena and MetroGen only" does not cover them.
- `HardlightWave4LullTests`: `Crackdown_HoldsTwoPatrolUnits_UntilTheUplinkLights_ThenTheTable` fails with "Expected: Waves But was: Approach", which is certain from the code. Three more fail: `Wave4_LandsItsWholeRoster_InThreeGroups_InOrder` (PlayOut loops while Phase == Waves, so 1 group), `TheHudLeftCount_FallsToZeroAtTheClear_AndNeverRises` and `ACalledDrone_AndAResponseDrone_NeitherHoldWave4_NorGetMarked`.
- `HardlightKillWaveTests`: 4 tests fail (`AnyMobKilled_Counts...`, `MeetingTheCount_...` x2, `TheQuota_IsTheWavesRoster...`). The kill quota no longer exists in an Uplink raid; it is Liberation's now.
- `HardlightQAFixTests.AStragglerLeftAfterTheQueueEmpties_IsMarkedOnceTheTailPassesCloseInAfter`: "every straggler is marked" fails. Find out whether the test is stale or `updateResponses` really fails to mark stragglers. If it is a real gap, it breaks D209 (2), "marked when 2 or fewer are left, stragglers drop in again".

**Fix:**
- Retarget the counted-wave rules to Liberation: kill quota, three-group order, HUD left count and the 2-patrol cap. That restores the Liberation count coverage that `CrackdownTests` gave up (only `PreClimax` is asserted now).
- Re-express the Uplink rules through responses: wave 4's three groups in order after splice 3, and the lull between groups.
- Add tests for D209 (2) items that the new `updateResponses` path re-implements and nothing covers: the last 2 are marked; a roster that drags on is marked after `CloseInAfter`; each response plans its pods; a splice by pilot 1 anchors at pilot 1.
- Then run `utest --class HardlightWave4LullTests,HardlightKillWaveTests,HardlightQAFixTests` and put the result in the hand-off.

## Minor (fold into the next slice's plan)

1. **Juicer step outstanding (not the implementer's).** GF-10's sky streaks, the Krew bark, the per-relay click pitch and the Comms splice calls (`Comms.cs`, `krew-comms.json`) are not built. View consumers that never fire in an Uplink raid now:
   - `HlEv.WaveStart`: horn and toast (`FeelCues`, `HlHud` 496).
   - `WaveCleared`: `RelayFx` 269 and `VaultFx` 283 (the "CHECK NETSIGHT AFTER THIS WAVE" vault hint).

   The juicer pass must run before verify (Player moment).
2. **Fun and pressure at a carried meter.** At op 2+ (Foundry) with a carried op tier of 3 to 5, the following now all stack from the drop:
   - the full table (cap 4 to 6, a patrol every 24 to 12 s from 30 s);
   - the trickle (2);
   - the relay sites' own guard and response drones;
   - the splice rosters.

   Before, patrols were capped at 2 until wave 4's clear. Hunter cap 5 bounds the non-wave hunters per pilot, but the rosters stack on top. Game-feel build mode should measure a Foundry Uplink at tier 3 and tier 5.
3. **Insertion camping (exploit-hunter build mode, EX-2 watch).** Trickle drones (cap 2, every 12 s, half scrap) and patrols now come from 10 s and 30 s with no wave to clear first. Measure scrap per minute from camping at the insertion against splicing. Crackdown growth should self-limit it.
4. **Opening grace leaks.** `RaidEnemies.cs:121` gives every drone that drops while `Wave == 1` the opening grace: trickle drones, patrols, relay guards and vault squads alike. This lasts until splice 1's roster lands, which can be minutes. Key it on the wave-1 roster's own units, or on time since the drop.
5. **Vault patrol bonus is dead in Uplink.** `VaultCapBonus` (+1 patrol for 60 s after a breach, GDD-D166) is only added under `PreClimax`, so it no longer applies in an Uplink raid. Probably fine with the full table. Note it at the GDD fold and drop the test assumption if any.
6. **No relays means late from the drop.** With `RelaysPlaced == 0`, `LateSplices` is 0, so `UplinkLate` (x2, cap 6) is true from the drop and no roster after wave 1 ever lands. Guard it with `RelaysPlaced > 0`, or document that the Lab and dev maps with no relays play this way.
7. **Twist is now a constant.** The Uplink twist pool has one entry and no None, so every Uplink raid always rolls Deeper insertion and the splash always names it. The dev climb's `LevelPlan.For` still rolls Wave 4 elsewhere and Elite on wave 4. kr0 question: add None to the Uplink pool?
8. **Revive moved to the splices.** Revive now comes at splices 1 to 3 (it was the clears of waves 1 to 4; off by default, GDD-D152). This is not in D209's text: gdd-keeper should note it at the fold. `Spectate.cs:30` (`ReviveWhen.WaveEnd`) now says the wrong thing in an Uplink raid.
9. **Pods without a fight.** Response pods drop on the running `WaveT` even when the roster is dead or was dashed past. The old rule was "a pod due after the wave clears never drops". Confirm this is wanted ("two pods each").
10. **Anchor overwrite.** A later splice overwrites the anchor (`RespA*`), so an earlier roster still in the queue lands at the newer splice's arc. Acceptable; note it in the TDD.
11. **Naming.** `Raid.Responses` (bool, splice rosters) sits beside `Relay.Responses` (int, a site's response drones) and `Enemy.RespOf`. Rename the new one (for example `SpliceRosters`).
12. **Stale TDD text.** `hardlight-tdd.md` lines 139, 141, 143 and 171 still say wave 4's clear opens the point, revive comes at the clears of waves 1 to 3, and `planTrail` runs at the wave-4 clear. Mark them Liberation-only or superseded by the new S2 paragraph.
13. **Response timing test window.** `ASplice_LandsTheNextRoster_RespDelayAfterIt` allows plus or minus 2 ticks. Pin it to the exact tick (`Tick == splice tick + Ticks(RespDelay)`).

## Scope

The files outside the claim are justified:
- `RaidHunters`: cap on `UplinkLate`.
- `RaidVaults`: squad first-drop keyed on the cap. This maps 1:1 to the old phase rule for every kind.
- `HlEvents`: two appended events.

`RaidRoster` and `HlAutopilot` were claimed but not needed. The autopilot already routes relays first in `Approach`. Update the BOARD claim.

## Open questions for kr0 (after the round)

- Minor 7: should an Uplink raid's twist pool include None?
- Minors 2 and 3: carried-meter pressure and insertion camping wait on game-feel and exploit-hunter build mode.
