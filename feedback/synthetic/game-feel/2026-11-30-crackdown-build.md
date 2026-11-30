# Game feel: Crackdown build (2026-11-30-crackdown-build)

**Verdict: concerns.** Not a block: no rubric score is 0 on readable, responsive or fair. GF-1 (known, being fixed) must land before Done.

Rubric for the slice: readable 1, responsive 2, satisfying 1, on-theme 2, fair 1.

At tiers 0 to 4 the clock reads at a glance. The captures show the red CRACKDOWN · TIER n label, eight pips, the bar easing toward the next tier (01, 03, 04) and the Krew at tiers 1, 3 and 5: Dz33 "Heavies are coming." (05) and Dao "Leave now." (06). The comms card sits left-middle and leaves the meter clear. Patrols arrive as the table says (tier 3: two walkers every 24 s, at most 4 alive) and lift off at the 160 m leash.

Three things are weak:
- the tier-5 peak is covered by the COMBO block (GF-1);
- the strongest push to leave, the double clock, is invisible (GF-2);
- the Liberation reset is not felt as a reward (GF-3).

Basis: 10 Editor captures and NOTES. Tiers 3 to 7 were reached by dev jumps with god on, so pressure is shown, not felt (GF-4).

## Findings

**High**
- **GF-1** (second, readability): at tier 5 the COMBO x2 and STILL · DRAINS x2 draw over the plate and the scrap count. Known and being fixed; re-capture with a combo up at tier 5 or higher. Evidence: `06-tier5-max.png`, NOTES line 14.

**Medium**
- **GF-2** (raid, readability): after wave 4 the clock runs double (GDD line 110), but the plate shows no x2, cue or line. Try `TIER n · x2` while CrackdownLate holds, plus one silent pulse at the switch. Evidence: `08-liberation-wave4-ended-x2.png`, `CrackdownMeter.cs` line 191.
- **GF-3** (campaign, reward_cadence, satisfying 0): GDD-D208's reset is the Liberation's real reward, but nothing on screen says so.
  - At LIBERATED (09) the plate still reads TIER 4 with the bar about 75% full, and the banner says only +30 SCRAP.
  - The report (10) has no Crackdown line.
  - Say it at LIBERATED and on the report, and drain the bar at the extract. Re-check after S3; the UPLINK READY top line stays with S4.
  - Evidence: `09-liberated.png`, `10-liberation-report.png`, gdd-decisions line 19, NOTES line 24.
- **GF-4** (raid, escalation): tiers 3 to 7 came only from `crackdown N` with `god on`. At tier 7 (07) nothing is on screen: the Bulwark and Elite patrols fall 100 to 160 m behind a running mech.
  - Run one natural, mortal op and log the tier at each wave and the damage taken from patrols.
  - Consider one fast unit in each tier 5+ patrol.
  - Evidence: NOTES lines 3, 22 and 23, `07-tier7.png`.

**Low**
- **GF-5** (minute, readability): in Liberation, the red WAVE 4 HELD 4/5 · 80% line overlaps WAVE 5 IN 4: ... at the top centre, on the same beat as GF-2. This is S4's HUD. Evidence: `08-liberation-wave4-ended-x2.png`.
- **GF-6** (raid, fairness): a still mech in god mode drifted 160 m out of the zone over about 100 s of wave 5. If knockback causes it, the fill pauses through no fault of the pilot. Find the cause before S3 makes Liberation the first mission. Evidence: NOTES line 27.

## Loop walk

| Level | Holds | Weak |
| --- | --- | --- |
| second | the strip's label and pips, the bar easing | the tier-5 overlap (GF-1); the tier-up pulse was not seen in motion |
| minute | Krew lines at tiers 1, 3 and 5; shimmer near the next tier | the wave-end HUD collision in Liberation (GF-5) |
| raid | patrols per tier, leash, cap of 6 holds | the double clock is unsignalled (GF-2); top tiers not felt (GF-4); zone drift (GF-6) |
| campaign | the meter is the op's; the reset is tested | the reset is never shown (GF-3); not playable until S3 |

## Not checked

- The pulse, flash, glow and siren in motion (stills only, audio muted).
- The Rising card on screen (it was said, but not captured).
- Whether pips 5 to 8 read as taller.
- Co-op meter and the Defector deals.
- Lighter mobs early (needs a sweep).
- No Bash in this run: `rag:context`, `lore:ask` and `node tests/crew/report-check.mjs` were not run.

Report: `feedback/synthetic/game-feel/2026-11-30-crackdown-build.json`.
