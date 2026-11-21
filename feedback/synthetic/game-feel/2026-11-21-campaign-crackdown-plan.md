# Game feel: campaign Crackdown plan (GDD-D154), 2026-11-21

**Verdict: concerns** (plan mode, on paper; Stolen plans at +1,250, kr0's follow-up card).

Rubric overall: readable 1, responsive 2, satisfying 1, on-theme 2, fair 1. No 0, so no block.

The clock works as a Risk of Rain 2 clock through op 3. After that it goes flat. At pace (the plan's own estimate: about 600 per wave mission, 1,300 per Convoy) tier 3 lands at op 2's Uplink and tier 5 by op 3's Uplink. From then on, lingering, Stolen plans and Expunge change nothing the player feels. Today's First Light loop is a ratchet with no relief. Deaths make the retry harder.

| After | Points (est.) | Tier |
| --- | --- | --- |
| op 1 | 600 | 1 |
| op 2 Convoy | 1,900 | 2 |
| op 2 Uplink | 3,100 | 3 |
| op 3 Convoy | 5,000 | 4 |
| op 3 Uplink | 5,600 | 5 |
| op 6 end | 13,800 | 5 |

## High

- **GF-1 Flat late game (escalation, campaign).** Tier 5 by op 3, so ops 4 to 6 (alerts 3 to 5) play at a full meter. A lingering minute raises nothing. The Plans' +1,250 costs nothing. Expunge does nothing above 6,300. The report's +N counts up to no effect. Keep kr0's pace, but give the meter somewhere to go: tiers past 5 every 1,250 (patrol every 10, 8, 6 s, caps unchanged), or a step per op so tier 5 lands at op 5. → kr0 (proposed).
- **GF-2 First Light loop has no relief (fairness, campaign).** Op 2's missions are not playable yet, so a solo pilot can only replay First Light. Op 1 has no stops, so there is no Defector and no Expunge. Each run adds about 600, so tier 5 comes after about nine runs of the only content there is, and the pilot carries it into op 2. Bank nothing (or half) from op 1 Sweeps while op 2 cannot start, or hold the meter below 1,550 until op 2 starts. → kr0 (proposed).
- **GF-3 Death spiral (fairness, campaign).** A death keeps the points and resumes the same step, so every retry is harder than the try that failed. With two lost missions in op 2, the Uplink starts at about 4,500 (tier 4: Elite-led, 3 units every 18 s, 5 alive) on top of wave 5, the boss and the charge trickle, at alert 2. D155's cap covers waves 1 to 4 only. A knob that keeps kr0's rule: the retry plays the patrol table at the tier its first attempt started at, and every point still banks. The verifier's op 2 run should include a two-death line. → kr0 (proposed).

## Medium

- **GF-4 The fun criterion contradicts D154.** "Tier 3 around op 3, not op 2" cannot pass at the 1,250 step, which D154 itself says puts tier 5 around op 3. Restate it to tier 3 at op 2's Uplink (±1 mission). → architect.
- **GF-5 Silent start tier (readability, raid).** No siren at the drop is right. But at tier 5 the first patrol lands 12 s in, and the tier shows only in a quiet corner strip. Co-op guests play at the host's tier and may never have seen it, and the drop splash is out of scope. Add a silent pulse of the strip at the drop, set the first patrol at max(CrackEvery[tier], 30 s), and bring the splash line into scope for co-op. → architect.
- **GF-6 Warning text misreads (readability, minute).** "TIER {n} for the rest of the campaign" reads as "stays tier n", which is false both ways. It also hides the tier the meter starts from, and at tier 5 it warns of a cost that does not exist. Use "Crackdown TIER 2 → TIER 3 (+1,250), for good". At max, say "already TIER 5". Expunge mirrors it: "TIER 3 → TIER 2" when the tier moves, "stays TIER 3" when it does not. → architect.
- **GF-7 No patrol cap for Convoy and Sabotage (fairness, raid).** The before-Uplink cap hangs on waves 1 to 4. Op 3's Convoy starts around tier 3 to 4 and runs 15 to 20 minutes, so the full table could run the whole escort. Write the cap for non-wave missions (2 alive until the final act). → architect.

## Low

- **GF-8 Wrong row cited.** The BOARD plan and D154 (3) call the patrol cap D152. It is D155; D152 is the name and no-revive row. → architect.

## Reads well (on paper)

- The report's "+N CRACKDOWN" with a tick per 100 and a red tier stamp, death and quit included, fits the Player moment. Grade it in build mode with a capture.
- Two-press confirm with the warning repeated, and Expunge greyed at 0: good guard rails.
- One number for both deals: Plans +1,250 against Expunge -1,000. Expunge drops a tier in 80% of each band, so it reads as relief, not a farm (at most one Defector a run, and op 2 adds about 2,500).

## Not checked

Report capture, co-op meter abuse (exploit-hunter), the climb meter, Sabotage length (assumed 600), garage and city map widgets, comms and sound on a tier change. Build mode on the juicer's pass is the fun gate.

## Hand-off

To the orchestrator, then the architect: fold GF-4, GF-6, GF-7 and GF-8 into the plan. Put GF-1, GF-2 and GF-3 to kr0 as Review Desk questions (they touch accepted numbers). The verifier's pace run should log points per mission, op by op, including a two-death op 2. RAG queries still needed (no Bash): `npm run lore:ask "Defector warning card State red"` for GF-6's wording tone.
