# Game feel: salvage crate (one random item per climb) and Uplink antenna (build, 2026-11-08)

**Verdict: concerns.** 1 high, 6 medium, 2 low. Every finding is on paper: no capture, play log or sweep exists (nobody has seen the crate on the Elite or the antenna in the game view), so nothing here claims how it feels. An on-paper report cannot pass a build. No block: nothing scores 0 on readable, responsive or fair.

**Player moment:** the Elite has a crate on its back; I put it down, grab it before the street closes, and the garage greets me with a New card. **Fun criteria:** crate spotted before the kill, found after; never a dud; antenna a trade; casts earned; New marks tell me what changed.

## Rubric (on paper)

| Readable | Responsive | Satisfying | On-theme | Fair |
| --- | --- | --- | --- | --- |
| 1 | 2 | 1 | 2 | 1 |

## Answers to the juicer's three questions

1. **Is the 0.4 s fall readable with the thud at once?** No (GF-1). 400 ms is well past the point where a sound and an impact read as one hit. Move the thud and sparks to touchdown.
2. **Does the back crate read at Elite scale?** Not shown (GF-2). It is small on a body that fills the screen and the throb is 4%. Capture it at wave 3 from 30 m and 10 m; raise the throb, and start the fall from the carrier's back, not 9 units up.
3. **Is one item per climb worth chasing an Elite?** No, and it is not a chase (GF-4). The Elite comes to you at wave 3, so the crate costs a 4.4 m walk, a bonus, not a goal. That is fine. The risk is the empty back on raids 2 to 5 of a climb with no word why.

## High

**GF-5 Antenna plus Mk III breaks "casts earned, not constant" (kr0).** Hunter numbers: Mk I with antenna 6.1 to 8.9 casts a raid, Mk III 8.9 to 13.0, against the GDD's 2 to 4. Blackout stays up about 100% at Mk III. Knobs: `UplinkGain` 1.5 to 1.25, `UplinkCostPct` 80 to 90, or a cooldown above the duration. The Bandwidth sweep is still not run. A free antenna from a crate (1 in 20) puts this on a fresh pilot.

## Medium

- **GF-1 Thud 0.4 s before the landing (implementer).** Land cue and sparks on the landing frame.
- **GF-2 Back crate vanishes, fall starts 9 units up (implementer).** Hand the object over, do not pop it.
- **GF-3 Same reveal for a 15 scrap common and a 140 scrap epic (implementer).** About 75% of picks are not epics, and the average item is worth 60 scrap, a third of a raid. Carry rarity in ring size, spark count and chime. Weighting is kr0's (BOARD question 1).
- **GF-4 One item per climb: low cadence, silent when empty (kr0).** Add "Crate taken this climb" so the empty back reads as a rule.
- **GF-6 Co-op: the partner on the corpse takes it (architect).** Name the taker in the toast; consider 45 ticks of first touch for the killer.
- **GF-7 Crate lost beyond |dy| 6, and a death after pickup (implementer).** Settle to the floor or reach 8; name the loss in the death report.

## Low

- **GF-8 Pick and open on the same tick stack two FOV punches (-1.5, -2) plus flash and 52 sparks (implementer).** Keep the -2 only; check the toast stays readable.
- **GF-9 Antenna reads as a trade (shoulder active lost, visible mast); the discount shows only as a lower number (implementer).** No new cue needed; check the cost chip in a capture.

## What works on paper

- The toast says "Extract to keep it", so the cost of dying is told before it happens.
- Loss is quiet (vol 0.3, no shake); a death at level 1 does not set `CrateTaken`, so the crate returns on the next raid.
- A pilot with everything gets no crate, and an item is never a dud (the pool is only what they lack).
- Reveal tint by kind (gold part, pink Supply, cyan slot) and a reduced-effects path exist.

## Not checked

Captures of any of it; the garage "New" card; reduced effects; the antenna sweep; level 1 income against the walk to the crate; co-op two-build run. `node tests/crew/report-check.mjs` was not run: this agent has no Bash (the verifier or caller should run it).

Next evidence wanted: one Play session at level 1 with a capture of wave 3 (Elite approaching, the kill, the fall, the reveal, the toast) and a garage capture with the New card; then re-run this brief with `basis: capture`.
