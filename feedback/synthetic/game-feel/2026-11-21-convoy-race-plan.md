# Game feel: Convoy race and the Relink spike (plan)

**Verdict: concerns** (plan mode, on paper only; no rubric 0, so no block). Request `2026-11-21-convoy-race-plan`, plan `design/plans/2026-11-21-convoy-race.md`, rows GDD-D161, GDD-D162.

**Short answer.** Yes, the race is the right fix: the State plays the second team, every clear is a +2:00 you can hear, the clock adds the Overwatch push, and clamps are a short, readable beat. It falls short in three places. (1) The bail-out at stop 3 is always the right call solo. (2) The solo act-2 leg still kills every bot, and a wipe now loses the op. (3) A 3 s fuse can lose the op to one walker shove. The spike is the right size (144 at alert 2) but stands you up too weak, and nobody can have one before their first Convoy.

## High
1. **GF-1 Bail-out is always-take solo.** The bail sits just before the barricade leg (0/12 bots get through it), and pushing on puts the whole op at risk for about +48 scrap and a crate. Bailing also pays more per minute: about 84 in 5 min against about 144 plus the crate in 12. Try: `BailPayShare` 0.5 to 0.35. Add a new `RaceTimePay`: 1 scrap per 10 s left on the clock at the delivery, times the alert scale, so the time you bank pays out like Overwatch's. kr0 option for Q1: `BailAfterStop` 3 to 4, which lights the pickup after the fork.
2. **GF-2 The solo act-2 leg is still a wall.** The clock only feels tense if the run can be won. Try: solo `BarricadeHp` 420 to 350, and no first Bulwark solo (or move it to act 3). Add a verifier accept line: solo ace deaths on the stop 3 to 4 leg at most 30%.
3. **GF-3 The 3 s overtime fuse against the walker shove** (4.3 to 14.9 m in 0.5 s). Try: a new `OvertimeFuseSolo` of 5 (keep 3 with two pilots). Freeze the fuse during a Relink reboot.

## Medium
4. **GF-4 Overtime has two hold rules, but only the truck ring lights.** Light whichever ring the pilot holds (truck or control) and show HOLDING under the fuse bar.
5. **GF-5 The solo clock has 3:00 of slack and no cap.** It stays above about 2:30 until the dock, so it is tense only at the unload. Try: a new `RaceCap` of 240 s, and `RaceStopAddSolo` 120 to 105. The plan should say whether the "3:10 at the dock" includes the dock's +2:00.
6. **GF-6 Duo is tighter than solo** (1:30 of slack, overtime in "most runs", more drop bodies, and a relink costs fuse time). A pilot left alone still gets the duo adds. Try: `RaceStopAdd` 90 to 105, with the add chosen by how many pilots are alive at the clear.
7. **GF-7 The relink stands you up at 30% with 2 s of no damage, where you fell.** That repeats the playtester's worst moment (dead again 43 s after a 30% resume). Try solo: `RelinkArmor` 0.5 and `RelinkShield` 3. Co-op stays at 0.3.
8. **GF-8 No spike before the first Convoy.** Op 1 has no stops, and op 2 opens with the Convoy. A Bazaar shows up in about 2 of 3 op runs, and a pair who only play co-op never see one. For kr0: Dao fronts one spike when op 2 first opens, once a campaign. Q4: keep the price.

## Low
9. **GF-9 Route markers are free time with no fight.** Lead the drop before each marker with a clamper, so the add rewards a fight won. Q3: keep the markers rather than a faster truck.
10. **GF-10 Clamps hold.** A clamp matters only while the truck rolls, so a pilot is near and sees it. The verifier should log shoot-off time solo at alerts 2 and 5, and cap the scale if it goes over 5 s.

## Curve: clock budget against run time (architect's pace check)
| Team | Budget | Run | Slack |
| --- | --- | --- | --- |
| Solo | 3:00 + 4x2:00 + 2x1:00 + 2:00 = 15:00 | ~12:00 | ~3:00 |
| Two | 3:00 + 4x1:30 + 2x0:45 + 1:30 = 12:00 | ~10:30 | ~1:30 |

## Grades against the plan's fun criteria
- Stop clear as a relief you can hear: **met** on paper (add pop, +2:00).
- Clock never free, never hopeless at stop 1: **half**. Not hopeless, yes. Free mid-run solo (GF-5).
- Overtime often and winnable, readable: **at risk** (GF-3, GF-4). Duo is too often (GF-6).
- Clamp under 5 s solo: **met** at alert 1 (2.4 s). Unknown at alert 5 (GF-10).
- Bail-out a real choice: **not met** solo (GF-1).
- Spike precious, a planned second life: **half**. The price is right, but it is weak and hard to reach (GF-7, GF-8).
- 10 to 12 minutes, no 6-minute dead stretch: **met** on paper. The last leg is thin (GF-9).

## Not checked
No play, capture or sweep (plan mode). Clamp armour at alerts 2 to 5. Bail farming (exploit-hunter). Kill-code lore (narrative-consistency). Distance from the delivery to the extract after kr0's after-delivery wipe rule. Clock and alarm audio (juicer). Fun gate: build mode, after the verifier's pace runs.

Report: `feedback/synthetic/game-feel/2026-11-21-convoy-race-plan.json`
