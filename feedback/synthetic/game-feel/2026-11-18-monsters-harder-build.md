# Game feel: Monsters harder (GDD-D138), build

Verdict: **concerns**. Basis is a sweep (kiter and ace, seeds 4-6, levels 1/3/5) read on paper; no capture or play log of any new hit. One fix needed: level 5.

Graded against the plan's fun criteria (`BOARD.md` line 899).

## Criteria

| Criterion | Read | Basis |
| --- | --- | --- |
| New hits tell first, dodgeable | Tell constants kept (WalkerTell 0.5, DroneWindUp 0.45) and test-asserted. Burst and Elite double ram unseen: GF-4 | on paper |
| L1 stand-still pilot loses about a third before wave 3 | Not measured per wave. Ace reaches wave 5 3 of 3 with 100+ armour lost, kiter 120-212 s (main 159-240): plausible | sweep (GF-3) |
| L3 about right | Ace: within noise (death waves 5, 4, 3 vs 4, 5, 4). Kiter: 55-94 s vs 119-201 s | sweep (GF-2) |
| L5 not spikier | **Fails.** Ace seed 6 dies at 16 s in wave 1 (main 82 s); kiters 25-30 s (main 51-117) | sweep (GF-1) |
| No minute with only the boss to dodge | Kiters now lose armour to walker rams at every level, not just orbs | sweep |
| Burst reads as two shots | Unknown, needs a capture | on paper |

## Rubric (worst finding)

readable 1, responsive 2, satisfying 1, on_theme 2, fair 1. No zero, so not `block`. An `on_paper` or sweep-only report cannot be `pass` for a build.

## The L5 knob (one)

**Wave-1 walker only at levels 1 and 2.** In `RulesProfile.Waves` row 1, keep the walker column at 1 for levels 1-2 and 0 from level 3 up (the old `{3,0,0}` opening). Cause per the implementer: the level scale turns wave 1's one walker into 2 beside 5 drones at L5. This keeps the level-1 Player moment (a walker in the first thirty seconds) and returns L3-5 openings to what they were. The rest of the slice (drone speed and cadence, tick, bulwark, sniper, Elite, wave 2's fourth drone) stays and still makes waves 1-4 less flat.

Do not use the alternative "cap wave 1 at one walker" first: it leaves L5 with a walker against five drones, which is still more than main.

Re-run after: kiter and ace, L5 seeds 4-6. Pass if kiters are back near 50 s or more and ace seed 6 clears wave 1. If L3 kiters stay under 90 s, try `DroneBurstFrom` 4 (GF-2).

## Asks

1. Verifier: stand-still L1 run with armour at the wave 1, 2, 3 boundaries (GF-3).
2. Verifier: one capture each of an L3 drone burst and an Elite double ram (GF-4). Widen `DroneBurstGap` 0.6 to 0.8 if the orbs merge.
3. kr0: the boss is untouched and the ace arrives at it hurt (GF-5); watch the wall after the change.

## Not checked

Played feel, co-op, level 2 and 4, more seeds (ace L5 ranges 16 to 401 s over three seeds), Warden/Juggernaut/Crackdown interplay.

Findings: GF-1 high, GF-2 to GF-4 medium, GF-5 low. Data: `tuning-runs/2026-11-18-monsters-harder.md`.
