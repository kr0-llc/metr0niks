# Game feel: Foundry Belt (op 2), plan mode

**Verdict: concerns** (on paper only, no capture or play; basis `on_paper`, so never better than concerns). Rubric across the op: readable 1, responsive 2, satisfying 1, on-theme 2, fair 1. No zero, so no block. Fix 1, 2 and 5 before build.

Reviewed: `design/plans/2026-11-16-foundry-belt-district.md`, campaign spec sections 4 and 5, GDD-D129.

## Findings (full detail in the JSON)

| Id | Sev | Touches | Finding |
| --- | --- | --- | --- |
| GF-1 | high | spec 4 route, 5 checkpoints | No rest stop between Strike and the uplink: a boss death replays Strike (14 to 18 min retry) |
| GF-2 | high | district 1, 4 | Too many new ideas at once (13 in op 2 vs 9 in First Light) |
| GF-3 | med | spec 5 Strike | Loud and quiet pay the same, so quiet has no point |
| GF-4 | med | district 3, 4 | Strike order mostly fixed; slag barrier stated as 8 s and as "rest of raid" |
| GF-5 | high | spec 4, district 4 | Juggernaut twice back to back; slag twist needs telegraph, pool cap, a new attack |
| GF-6 | med | district 1, 3 | Heat rule is half penalty; slag heat stacks on it at the boss |
| GF-7 | med | district 4 | The gallery collapse is the set piece of all three raids |
| GF-8 | med | spec 5 Convoy | Near rule: Longshot, bait, camping, solo versus co-op |
| GF-9 | med | district 4 | "Gentle" first Convoy has a roof garrison and a held gate under waves |
| GF-10 | med | district 3, 5 | Orange on orange; cues for gate, fuse and pool not set |
| GF-11 | low | district 7 | 25 min adds up, but truck travel is about 150 s of the raid |
| GF-12 | low | district 2, 4 | Convoy route geography contradicts itself |

## Numbered fixes

1. (district 1, spec 4) Add a rest stop, or a checkpoint on extract with an armour top-up, between Strike and the uplink raid.
2. (district 4) Phase the teaching: Convoy gives near rule, gate hold, one ambush; Strike site 1 teaches alert and response with a comms line; heat pressure arrives last, in the uplink.
3. (district 4 Strike) Add a quiet bonus per un-alerted site (about +15) or a stronger response on a second alert.
4. (district 3, 4) One slag duration (8 s). Give each Strike site its own reason to go first; keep the pickup path clear of pools.
5. (spec 4, district 4 boss) Move the Juggernaut off op 2 or give it a new alert-2 attack. Pools: 1 s glow telegraph, at most 4 live, none on the terminal, they hurt the boss's ticks too.
6. (district 1, 3) Lead with the heavy-charge buff in the briefing; sweep the heat shift; trim slag heat at the boss.
7. (district 4) Keep the gallery drop in Strike only; give Convoy the train and a crane or blast-door beat.
8. (spec 5 Convoy) Near radius 20 to 25 m with a ground ring; a lamp for moving or held; no drops while stationary; no friendly fire on the truck from collapses or slag; say what stopped trucks attract.
9. (district 4) Keep one hard beat in the first Convoy (the train hold); roof garrison at cp2 becomes flank-only; retry from the last checkpoint inside the raid.
10. (district 3, 5) Distinct hot cue for pools (white-hot pulsing rim, hiss); gate states (red, cyan, filling ring); charge fuse countdown and blast ring; steam never hides the truck. Mock at 40 m.
11. (district 7) Record real lengths in the first sweep; Convoy idle time is the thing to watch.
12. (district 2, 4) Fix the route: the gallery is on the slag run, not in the canyons; list the rail crossing once.

## Four loop levels, short

- **Second:** hits are not the concern here; slag and heat decide whether the heavy shot feels good or punished (GF-6, GF-10).
- **Minute:** gate holds, plants and pools need cues the player can read at 40 m (GF-10).
- **Raid:** the three raids differ in goal, but share zones and one set piece (GF-7); quiet play is unrewarded (GF-3).
- **Campaign:** retry cost and the repeated boss are the real risks (GF-1, GF-5).

## Not checked

Real feel (nothing built); heat baselines; Juggernaut numbers at alert 2; income; co-op scaling.
