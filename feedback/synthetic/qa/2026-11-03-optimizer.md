# QA optimizer, 2026-11-03

Verdict: fun 3/5, clarity 3/5, overall **block** (basis: numbers).

Fail condition hit: Blackout or Mark is cast more than once per wave in several runs (7 Blackouts in 5 waves). The economy is bimodal: a clean extract banks 531 to 934 scrap, a death loses it all. Buster + cryo extracted at L3 and L5 where the Pack A builds all died; one seed per build, so a lead, not proof.

## Bugs
- **QA-5 [medium] A power is cast more than once a wave (Blackout 7 in 5 waves; Mark 8 in 4)** (repro: optimizer seed 4, level 3 (Blackout); optimizer seed 6, level 3 (hand Ping, Mark, Supply: Mark)). Evidence: optimizer-4-L3.json: powers.blackoutCast = 7 | optimizer-4-L3.json: endWave = 5 | optimizer-6-L3.json: powers.markCast = 8 | optimizer-4-L3.json: bandwidth.spent = 280 Route: architect.
- **QA-6 [medium] Buster + cryo extracts 3 of 3; the other builds extract 1 of 10 at levels 3 and 5** (repro: optimizer seed 9, levels 1, 3, 5 (seed 9 maps to buster + cryo; level 1 has no spend)). Evidence: optimizer-9-L5.json: outcome = "extracted" | optimizer-9-L5.json: garage.0.fitted = ["minigun@Mk3","buster@Mk3","cryo","jets","mk1"] | optimizer-8-L5.json: outcome = "dead" | optimizer-5-L5.json: outcome = "dead" Route: architect.
- **QA-7 [medium] Pack A builds underperform at level 5: rail, plasma, mortar and winch builds die in wave 2 to 4** (repro: optimizer seeds 4 to 7, level 5). Evidence: optimizer-4-L5.json: garage.0.fitted = ["rail@Mk2","pile@Mk2","vent","jets","mk2"] | optimizer-4-L5.json: endWave = 4 | optimizer-5-L5.json: garage.0.fitted = ["minigun@Mk3","plasma@Mk2","mortar","jets","mk1"] | optimizer-6-L5.json: durationSec = 60.083 Route: architect.
- **QA-8 [low] The Nanite core cannot be bought (Crate-only), so no run fitted it** (repro: optimizer seed 6, levels 3 and 5: "nanite" in the build is skipped by CanBuy). Evidence: optimizer-6-L5.json: garage.0.fitted = ["minigun@Mk3","winch@Mk3","jets","mk2"] | Parts.cs: Id = "nanite", ... Source = PartSource.Crate Route: kr0.

## UX confusions
- **UX-1** Netsight hand: Ping, Decoy and Supply are cast rarely even by a pilot who holds them (Ping 0 to 6, Decoy 0 to 2, Supply 0 to 1 per run): little reason to pick them over Blackout and Mark. (optimizer-6-L3.json: events.byType.PingStart = 6 | optimizer-7-L5.json: events.byType.DecoyStart = 2 | optimizer-9-L3.json: events.byType.SupplyDropped = 1)
- **UX-2** Bandwidth meter: Winners waste meter at the cap: 115 s at 100 with 13 credits lost while 4 Blackouts were cast; non-casting runs waste more. (optimizer-9-L5.json: bandwidth.secondsAtCap = 114.633 | optimizer-9-L5.json: bandwidth.creditsWhileAtCap = 13 | feel-8-L1.json: bandwidth.secondsAtCap = 155.717)
- **UX-3** Pods: Enemies take 37% of pods across optimizer runs (7 of 11 in one), so the pod-greedy player often arrives second. (optimizer-9-L5.json: pods.stolenByEnemies = 7 | optimizer-9-L5.json: pods.spawned = 11)

## Best moment
Optimizer seed 9, level 3: the boss down with buster Perfects, 33 Perfects and a clean extract with 795 scrap. (ring.perfect = 33)

## Worst moment
Optimizer seed 8, level 5: a Mk3 shotgun build is dead at 144 s in wave 2, 11 sniper shots fired at it. (durationSec = 144.167)

## Top 3 fixes
1. Decide the cast budget: raise Blackout and Mark Bandwidth costs or slow the fill so a pilot casts about once a wave, or accept the rate and move the fail condition. Why: Bandwidth spent is 80 to 90% of earned and Blackout is cast 7 times in 5 waves. Route: architect (QA-5).
2. Run a seed sweep (at least 6 seeds per build) on buster + cryo before any rebalance, then tune rail, plasma, mortar and winch against it. Why: One seed per build cannot separate a dominant build from an easy seed. Route: architect (QA-6, QA-7).
3. Decide whether a loss should bank part of the haul: a clean extract banks 531 to 934, a death 0. Why: Winners snowball and losers cannot catch up (held 53 to 422 lost in the dead runs). Route: kr0 (QA-6).

Not checked: The 2x price-curve test: Parts.Price x 1.75 was read, but the entry bank (130 per level) is the runner's guess, so scrap per minute against price is not a clean test; Per-weapon kill credit for rail and plasma (the recorder files rail kills under minigun); Seeds 8 and 9 reuse builds 0 and 1, so builds 2 to 7 have one seed each
