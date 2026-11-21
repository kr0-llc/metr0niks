# Game feel: weak-point rework (GDD-D153 (8)), plan and code audit

Verdict: **concerns** (nothing compiled, seen or heard; basis `on_paper` caps this at concerns). No finding is a block.

The rework meets kr0's ruling and the plan's fun criteria on paper: one persistent diamond per marked mob, hard cap 6, nothing spawned per hit, a gated quiet tick, and a two-press card that names mob, odds, multiplier and cost. The concerns are about small mobs, the weight of the price and a few copy gaps.

## Your five questions

1. **Reads at a glance, no clutter at wave 4?** Probably. 10 elites at 1 in 3 gives about 3.3 diamonds, the cap of 6 is a rare worst case, phases are staggered. Open risks for the capture: 0.9 m half size is as wide as a small body, depth-testing at 0.75 H can hide it behind other mobs, and yellow is also the hazard colour (GF-2, GF-3).
2. **x1.5 on 1 in 3, meaningful but not mandatory?** Yes. +16.7 percent on a type, a marked mob dies a third faster, below a core hit. It is a target-choice gain, so the diamond's hit brighten is the only confirm (GF-4).
3. **Tier-2 start, fair "a lot"?** Fair, mild. 300 of 1000 points is the 5:00 mark, patrol cap 3 from second one, ends at one solo extract, against a permanent buff. A death keeps it, so a retry spiral is hunted again (GF-5, kr0 call: 300 or 450).
4. **Choice clear before paying?** Mostly. Mob, odds, x1.5, cost, price, two presses, Esc. Missing: what tier 2 does, and that a death keeps it (GF-6).
5. **Ticks and drones visible and worth marking?** Visible by size, but not worth it. They die in a hit or two, the diamond fades in over 0.4 s, and x1.5 on a one-hit kill is overkill (GF-1). Drop them from the offer, price them lower or speed the fade-in.

## Findings

| Id | Sev | Level | Finding | Route |
| --- | --- | --- | --- | --- |
| GF-1 | medium | minute | Tick and Drone Plans: marker seldom seen, no gain from x1.5 | architect |
| GF-2 | medium | second | 0.9 m marker floor equals a small body; depth-test and 0.75 H can hide it | implementer |
| GF-3 | low | minute | Wave 4 clutter bounded (3.3 expected, cap 6); check yellow vs hazard in capture | implementer |
| GF-4 | medium | minute | x1.5 at 1 in 3 is sound; if thin, raise the chance not the multiplier | architect |
| GF-5 | medium | raid | Tier-2 start is mild for "a lot"; death keeps Heat (retry spiral) | kr0 |
| GF-6 | medium | campaign | Card says "tier 2" with no meaning, hides death-keeps-it | implementer |
| GF-7 | low | second | Global tick gap 0.25 s allows a 4 Hz beep under sustained fire | implementer |

## Rubric (on paper, whole feature)

readable 1, responsive 2, satisfying 1, on_theme 2, fair 1. No 0, so no block.

## Owed before this can pass

A playtester capture at tier 2 start with 6 diamonds at wave 4, including a Tick swarm, then game-feel in build mode.

Evidence: `BOARD.md` 190-209, `unity/Assets/Hardlight/Runtime/Feel/MobAiFx.cs` 64-113, `unity/Assets/Hardlight/Sim/HlTune.cs` 205-209, `RaidCombat.cs` 224. Files: `feedback/synthetic/game-feel/2026-11-21-weak-points-rework-audit.json`.
