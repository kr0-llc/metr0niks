# Review: Riot Captain kit (GDD-D142 Proposed), round 1, 2026-11-19

Verdict: pass with 3 should-fix items. Determinism is clean and every plan-review number checked is built.

Checked against the plan and review numbers (all match): spear 14/8, range 15-30, lead at the lock; gun min 12 m, 4 bolts at level 1, GunBar 1 s after a spear hit; lock tell 0.6, x0.65, 3 s, cooldown set at the lock's end, 10 s after a Perfect cancel, Blackout ends it (14 s); surge 4.0 m/s, treads half pull and no shove, Blackout re-arm 10 s, none at level 1; one Elite in a spear tell or surge at a time; first throws staggered by rank. Protocol 18. Hash: K only when Enemy.K != null, Spears only when Count > 0, SlamDmg/SpearImmT only when set; EliteKit=false builds no kit (test TheSwitchOff_HashesAsBeforeTheKit). No Rng in RaidEliteKit.cs; enemy order is list order; no clock or Unity. Math.Sqrt on floats matches the rest of the sim.

## Should fix / decide
1. Fun risk, evidence in the diff: HardlightExtractTests.cs:911 widened the seed floor 1-16 to 1-32 because the Extract prompt went from 1/16 seeds to 0/16 with the kit on (HardlightEliteKitMeasure). Plan criterion is level-1 extract no more than 10 points under the D138 baseline. Widening a test floor hides this. Verifier: run the autopilot L1/L3 x20 against the D138 baseline before this leaves Proposed; if over, tune before widening.
2. RaidEliteKit.cs eliteTaken (min of lock/surge/spin): the plan (steps 5 and 6) multiplies the spin x0.5 on top of the lock, and the surge shares LockTaken. Built: the smallest applies, and SurgeTaken 0.6 differs from LockTaken 0.65. Either is defensible, but it is a silent deviation. Add it to the implementer note or change it; kr0 to mark.
3. Missing tests: Perfect heavy cancelling the spear tell (eliteCancelled Spear branch, SpearCd reset); Blackout during a Spear tell (eliteOff does not touch Spear state; reboot resets it, and SpearCd stays 0 so it throws at once after reboot, add a BlackoutGrace); a surge pull pushing a mech into a wall while ShoveT > 0 triggers a spear slam (spearWallSlam does not check the source); two Elites' surges.

## Notes
- eliteClock only runs inside loaderAI, so SpearCd/GunCd/LockCd freeze while the Elite is Off or staggered. Intended? Say so in the TDD.
- RulesProfile.EliteKit is in the sim; check it is in the Setup flags or the netplay fingerprint, or two peers with different profiles desync (not found in Net/).
- GDD Elite row untouched (correct, waits for kr0's mark). Docs: hardlight.md and hardlight-tdd.md updated.
