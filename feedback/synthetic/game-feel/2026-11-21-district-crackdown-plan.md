# Game feel: District Crackdown plan (GDD-D158), 2026-11-21

**Verdict: block, on one open call only.** The plan recommends counting a crash as a wipe (`q-crack-quit` (a)), and losing an op to our bug scores fair 0 (GF-2). Choosing "a crash retries the mission" clears the block. Everything else is concerns. This is plan mode, on paper; the pace numbers are the plan's estimates.

Rubric overall (without GF-2): readable 1, responsive 2, satisfying 1, on-theme 2, fair 1.

D158 answers the last report. A fresh meter per run, a restart at full armour and a new draw of stops mean a retry is never harder than the run it replaces, so the spiral (old GF-3) is gone. Endless tiers fix the flat late game (old GF-1). The 750 spacing suits runs of 1 to 4 missions.

| Run | Points at pace | @600 | @750 | @1,250 |
| --- | --- | --- | --- | --- |
| op 1 | 600 | 1 | 1 | 1 |
| ops 2, 3, 5 end | 2,500 | 4 | 3 | 2 |
| ops 4, 6 end | 3,100 | 5 | 4 | 2 |

## High

- **GF-1 The director past tier 5 turns into sponge, not overwhelm.** The levers stop one by one: the interval floors at 10 s around tier 6, the alive cap reaches 8 by tier 9, and the unit mix tops out at Elites. After that only +10% health a tier grows, which a player feels as "my guns got weaker". And "fills the rest" with no limit on units per patrol turns spare credits into drones: the spam kr0 ruled out. Fix:
  - A hard 3 units per patrol; spare credits upgrade units instead of adding them.
  - Publish the credit numbers and a tier 1 to 12 table (makeup, interval, cap).
  - Say whether "one Elite alive" still holds past tier 5.
  - Weight the scaling toward damage and aggression (+6% health, +6% damage, faster catch-up).
  - One affix (fast) at tier 7 in this slice.
  → architect.
- **GF-2 A crash counts as a wipe (fair 0).** An in-game quit as a wipe is fair. A crash is our fault, and it costs a whole 3 to 4 mission op, with the replays paying Sweep rates. Take (b) for crashes (retry the mission at its start meter), once a run if the exploit-hunter worries about alt-F4. → kr0.

## Medium

- **GF-3 Losing the op is fair; make the stakes read.** The drop splash and the stop's Continue should say "A WIPE LOSES THE OP". The loss report lists what is kept (bank, vows, goods, Plans, unlocks) before OP LOST. Forgiveness is uneven: a Convoy gets 3 resumes, while the Uplink (boss, highest tier, solo one life) gets none. Watch the solo Uplink loss rate in the verifier's run; above about 1 in 3, ease the Uplink, not the rule. → architect.
- **GF-4 Back 750.** At 1,250 the meter is decoration. At 600 op 2 ends at tier 4 on an Uplink with no resume. At 750 each run climbs from tier 0 to tier 3 or 4, and tiers 5+ become an opt-in ladder (linger, Plans, record), as in RoR2. The cost: no Crackdown ramp across ops, since every op opens quiet, so the alerts must carry that ramp (check alert 3 to 5 openers in the verifier's run). → kr0 (`q-crack-step`).
- **GF-5 The record is good bait but unseen mid-run.** Counting only won runs makes it push-your-luck: good replay value. But the choice to linger happens in the mission, and the record shows only on the city map and the report. Add a BEST tick on the HUD bar with a silent PAST BEST pulse, and "NEW RECORD · TIER 7 (was TIER 6)" on the report. Optional: a Krew tag on the district at record tiers, since a record Sweep pays only 60% scrap. → architect.
- **GF-6 The HUD has five ticks and comms at tiers 1, 3 and 5.** Endless tiers need a growing TIER n numeral, a stronger pulse from tier 6, and a bark for each new tier past 5. State procedure labels per band (lore-writer, `faction.government`) would make "overwhelming" read on-theme. → architect.
- **GF-7 Convoy and Sabotage still have no patrol cap** (carried from the last report's GF-7). Convoy is now the meter's main source (about 1,300 of a 2,500 run), and a wipe loses the op. Set 2 alive until the final act. → architect.

## Low

- **GF-8 Stolen plans warning:** say it in tiers ("every op now starts at TIER 1 (+750 Crackdown), for good"). Back option (b), +375 a Plans on every run.
- **GF-9 Retired word:** the plan's route table says "Strike"; the mission is Sabotage (GDD-D151).

## Not checked

Co-op convergence and per-pilot records, wipe-to-reroll of stops and Sweep record farming (exploit-hunter); saves beyond GF-2; Expunge (about 1.3 tiers of relief at 750 that trades against the record, fine on paper); the climb.

## Hand-off

Orchestrator: put GF-2 and GF-4 on the Review Desk under `q-crack-quit` and `q-crack-step`. The architect folds GF-1, GF-3 and GF-5 to GF-9 into the plan. The verifier's pace run logs points per mission, tier at each Uplink, and the solo Uplink loss rate. Game-feel re-grades tiers 6 to 10 in build mode with a capture. RAG query still needed (no Bash): `npm run lore:ask "State procedure escalation levels"` for GF-6's band labels.
