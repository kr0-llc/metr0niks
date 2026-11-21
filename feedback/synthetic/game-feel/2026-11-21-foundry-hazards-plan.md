# Game feel: Foundry hazards plan (2026-11-21-foundry-hazards-plan)

**Verdict: concerns** (plan mode, on paper; no capture, so it cannot pass). No 0 on readable, responsive or fair. Satisfying is 0 on the pool moment as written.

The hazards have the right shape: each has a cue, a window you can read, a player cause and kill credit. Two sim timings undercut the Player moment. Pools spill on the rubble top, where no ground enemy stands. The chimney lays down instantly while the view is still swinging it. Steam also needs a cue for when the jet ends, and a rule for which mech a sniper targets.

## Player moment and fun criteria

| Criterion | On paper |
| --- | --- |
| Pool rim reads at 30 m, never in the truck lane | Plausible (white-hot rim, light); the rim must sit where it hurts (GF-1, GF-6) |
| Jet cue reads from 40 m, 1 s ahead | Plausible; add a ground ring vs pale towers (GF-12) and an end cue (GF-4) |
| Laser dark the tick its mech enters | Yes by `sees`; it must read as steam's doing (GF-5); hop and retarget side effects (GF-3) |
| No spot hidden > 4 s in 11 | True per vent, not per mech: 3 staggered vents cover 100% of the cycle (GF-11) |
| Stack footprint red through the creak, fall reads at 60 m | Damage lands before the proxy does (GF-2) |
| Burning enemies read as the player's doing | CRUSHED window for pool kills unstated (GF-7) |
| "the garrison under it burns in white-hot slag" | Fails as written: pools on the rubble top (GF-1) |

## High

- **GF-1** The pools spill on the rubble top and only burn feet within 2 m (`PoolReachY`), so walkers on the street never burn. The glowing slag would lie to the player. **Change:** put each pool on the lowest walkable floor in the vat's column, or let it pour onto the street cell just past the rubble edge. Test it with a walker standing on the street beside the landed gallery.
- **GF-2** The sim lays the chimney down at the end of a 0.9 s creak, but the view's proxy swings after that. The player takes damage before the chimney visibly lands, and 0.9 s is short warning for a 60 x 8 m crush lane. **Change:** give the chimney its own creak of at least 1.5 s (`SpanCreakTime` is 1.2), then a 0.8 s swing, and apply the Landing on the swing's last tick. Keep the fall rect red through both.

## Medium

- **GF-3** `nearestPlayer` picks the mech in steam, and blind time triggers a hop at 2 s (`SniperBlindHop`), so every jet makes the painting sniper hop. In co-op, the visible partner is spared. **Change:** skip mechs in steam when picking a target (fresh 1.5 s tell on the partner). Choose on purpose whether steam counts as blind (default: no; kr0 may want "steam flushes snipers").
- **GF-4** Hiding and cooling stop abruptly when the jet ends, and a guard alerts on that tick, so the +15 quiet bonus is lost without warning. **Change:** in the jet's last 1 s, the column thins, the hiss drops in pitch and the IN STEAM tag drains. Add a criterion: "the end of every jet reads 1 s ahead".
- **GF-5** The laser goes dark through the generic lost-sight path. **Change:** when the laser goes dark on a mech that is in steam, draw a 0.25 s red scatter at the column's edge with a crackle under the hiss, so the player reads "steam beat the lock".
- **GF-6** The 4 m pool is smaller than a 6 m mech, and a walker at alert 2 (192 HP) needs 7.7 s in one. Pools kill ticks and deny ground; the crush does the real killing. **Change:** name the hit test and draw the rim exactly at it. Ask kr0 about `PoolSize` 6 m. Give burning enemies a visible state (white-hot feet, smoke), since there is no hit event per tick.
- **GF-7** Pool kills land up to 8 s after the collapse, and the plan does not say how they count. **Change:** keep the landing's CRUSHED x N open for `PoolTime` and add pool kills to it, with the +15% scrap burst at the body.
- **GF-8** The mech's slag burn needs feedback that lasts and names its source. **Change:** one flash and a sizzle on entry, then a burn vignette, a looping hiss and an orange edge on the heat bar; no flash on every pulse. +8 heat/s only slows the 14/s Furnace-draft drain, so the bar edge is the only sign of it.

## Low

- **GF-9** The test's "100 to 60 over one jet" leaves out the base drain (in Furnace draft, steam takes the drain from 14/s to 24/s). **Change:** fix the test, and tint the heat bar steam-white while venting.
- **GF-10** The fall lane is shown only during the creak. **Change:** draw a faint dashed lane from the moment the base cracks or a charge is planted, so players can lure the garrison into it.
- **GF-11** Three vents offset by 11/3 s always have one jet on. That is fine at 69 m apart, but not once the pump-house vents land. **Change:** vents within 30 m share a phase, with a Gen check. Reword the criterion per mech.
- **GF-12** A 12 m column can hide the player's own mech, and a white cue is hard to see against pale towers. **Change:** dither the column to 30% near the local mech and on the camera line, and draw an ink ground ring at `VentJetR` through the cue and the jet.

## Rubric (worst across findings)

Readable 1, responsive 1, satisfying 0, on-theme 2, fair 1. Basis for all: on_paper.

## Not checked

Real feel (the build-mode gate on the juicer's pass), rubble height once built, Elite and Juggernaut in steam, co-op sync, Convoy pools near the lane, the hiss mix when several vents fire at once. RAG queries still wanted: `art:find` "slag pool rim", "steam vent plume".

## Hand-off

To the architect: GF-1 and GF-2 change sim timing or placement in the plan before the implementer starts. Fold GF-3 and GF-11 in as rules and tests. GF-4, 5, 7, 8, 9, 10 and 12 go to the juicer's brief. GF-6 (`PoolSize`) is kr0's call.
