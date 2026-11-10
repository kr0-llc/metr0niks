# Review: Unity Scuttler packs and the Bulwark (GDD-D40, D48)

Verdict: the sim port matches sim.js on every number and on the order of operations I could check, and nothing in `Sim/` reads Unity, the clock or hash order. It can ship once the test gaps below are closed. No blocker; 0 high, 5 medium, 5 low.

Reviewed: uncommitted diff under `unity/Assets/Metr0niks` against the BOARD.md plan and `tests/reference-sim/sim.js` (lines cited are sim.js unless a file is named). Editor not run; tests not run.

## Rule comparison (what matched)

All of these equal `T` and the reference order: Scuttler hp 18, speed 5, r .3, h .55, sight 12, pack 4, spread 1.2, trigger 1.2, flash .4, blast 1.5, dmg 10, hole 1000, turn 10, LOS .4, patrol x.5, engage straight at the mech under 3 m. Bulwark hp 220, speed 1.6, r .6, h 1.4, sight 10, turn 1.2, arc 60, bash 3 / 15 / shove 2 / every 2 s, broken 5 s, patrol x.7, LOS .8, loses the mech after 3 s, scrap 10 to 12. `HitEnemy` order is blocked, then base, power, grade, stagger x1.5, armor, round, then the frail line (`Math.max(d, ceil(hp))`), then credit and damage (1116-1133). `BulwarkBlocks` order matches 2096-2107: shield-down or dropping, collapse / non-blast hazard pass-through, centre-hit fallback to the attacker's side, arc test, Perfect breaks it and lets the hit through, else block with a 20-tick cue. `EnemyBlast` skips `from`, dropping and aloft enemies, and credits nobody (`By = -1`, `Blast`). `ZoneSlots` takes from the back of the queue, `Math.Max(1, Give)`, sorts by drop rank with an index tiebreak (stable, as in 1989-1992). `KnockBot` bump placement (after the position update, `Hp > 0`) matches 1202. The mortar now passes the shell centre as x,y (matches 1748).

## Items, newest problem first

### Medium

1. **M1. The 2 s bash cooldown is not really proven.** `SimTests.cs` `TheBulwarkBashesFifteen...`: it runs 100 ticks (1.67 s) after the bash and asserts no second bash. Any cooldown of 1.67 s or more passes, and for the first ~0.9 s the mech is out of range anyway (2.5 m + 2 m shove = 4.5 m, so the Bulwark has to close 1.5 m first). Do: run to about 125 ticks (no bash) and then to about 140 (second bash lands), or set `Cd` directly and step. Also assert the "waits" half with the mech inside 3 m (move the mech back after the first bash).

2. **M2. Hash test does not prove zone enemies were in play.** `ZoneEnemiesKeepTheSameSeedSameStateHash`: nothing asserts a Scuttler or Bulwark ever spawned in 1500 ticks, and `StateHash` (Match.cs near the end) mixes only position and Hp of bots, not `Kind`, `State`, `ShieldEnd`, `Blown`, `Stag`. A run with the wave never reaching the Pack would pass. Do: in `Play()` also count `m.Bots` of kind Scuttler/Bulwark seen (or `Run.Kills`) and assert it is above 0; add `(long)b.Kind`, `(long)b.State`, `b.ShieldEnd`, `b.Blown` to the hash.

3. **M3. Shield rules with no test.** Plan item "Shield never blocks Collapse or non-blast Hazard hits" has no test, and neither does "a blast is blocked from the front" (the whole reason for the mortar x,y change at `Match.cs` mortar `HitEnemy(... s.X, s.Y ...)`). `TheShieldBlocks...` also never tests outside the arc but not behind (for example 70 to 90 degrees must land). Do: add (a) `Src{Kind=Collapse}` and `Src{Kind=Hazard}` hit the front for more than 0; (b) `Src{Kind=Hazard, Blast=true}` from the front returns 0, from behind lands; (c) a hit at about 75 degrees lands; (d) a mortar-style hit with x,y at the shell centre in front vs behind.

4. **M4. Shield expiry untested.** `APerfectIntoTheShield...` asserts `ShieldEnd == Tick + 300` but never that the shield comes back. Do: step 300 ticks (or set `Tick`), assert a front minigun hit returns 0 again. Also assert the stagger/Perfect damage is the full graded amount, not just more than 0.

5. **M5. Scuttler death paths untested.** `ZoneDeath` (a Scuttler shot down blows up where it stands, `Match.cs` `ZoneDeath`/`KillBot` tail) has no test; the Perfect test never asserts `Blown` or that a nearby mech/bot took 10. `NoPods` (`PodFor`) also has no test. Do: kill a Scuttler with a Minigun hit at 1 hp next to a bot and assert the bot lost 10 and the shooter's `MkN`/credit for the bot is nobody; place a pod next to a Scuttler and assert it does not walk to it.

### Low

6. **L1. Flash-timer test is loose.** `AScuttlerFlashesThenBlasts...`: lower bound is checked (no damage at tick 11) but the upper bound is not (damage at 41 ticks only). A flash of 0.8 s passes. Also `Assert.AreEqual(0, m.Run.Kills - 1, ...)` is a puzzle to read; write `Assert.AreEqual(1, m.Run.Kills)`. Do: assert damage has landed by tick 26 (0.4 s + 1 tick) and not at 22, and assert the Scuttler is gone from `m.Bots`. Also assert no scrap came from the self-destruct.

7. **L2. Scrap RNG draw differs from sim.js.** `Match.cs` `KillBot`: `ScuttlerScrap` is a constant and draws no `Rnd()`; sim.js 1166 draws one (`sc[0]+((rnd()*(sc[1]-sc[0]+1))|0)` with `[1,1]`). The seeded stream diverges from the reference after each Scuttler kill. Gameplay is unchanged. Do: either draw and discard `Rnd()` to keep parity, or note on BOARD that Scuttler kills desync from sim.js on purpose.

8. **L3. Rounding differs from JS (pre-existing, now more exposed).** `MathF.Round(d)` in `HitEnemy` rounds half to even; JS `Math.round` rounds half up. The Bulwark (x.5 armor, x1.5 stagger) and Scuttler blasts make x.5 values common, for example 5 x 0.5 = 2.5 gives 2 in C# and 3 in JS. Do: use `MathF.Floor(d + .5f)` in `HitEnemy` / `HitMech` and add one test with d = 2.5.

9. **L4. Shield pass-through for the rail is not ported.** `BulwarkBlocks` has no `src.w === "rail"` exception (2099). Fine today (no rail in Unity). Do: add a comment so it is not forgotten when the rail ports.

10. **L5. View: flash is white, not red; the `BashT` flash and the fuse pulse are small additions.** `EntityViews.cs` flash line. Implementer already noted the white pulse. Not scope creep in effect (view only, a few lines), but check readability in a play session: an 8 Hz pulse on a 0.55 m body at 5 m/s may be easy to miss.

## Determinism

- `Sim/` has no `UnityEngine`, `Time`, `System.Random`, `Dictionary` iteration or `HashSet` iteration in the new code. All randomness is `Rnd()` (seeded). `Bots.ToArray()` snapshots keep iteration order stable while blasts kill bots. `ZoneSlots` sort has an explicit index tiebreak, so `List.Sort` instability cannot matter. Rng call order in `NewUnit` (hp, then angle, then route) matches sim.js. No finding here beyond M2 (the hash does not cover the new state) and L3.
- `MathF` trig is the same engine-level risk as the existing code; nothing new.

## Scope

- Inside plan: Pack as a queue-only kind, `Frail/NoPods/Blown/ShieldEnd/BlockCue/BashT`, view models, mortar x,y, per-kind scrap and colour. No Wrecker, charge, Elite, vent slow or zone-home spawn crept in. The omitted vent `Slow` lines are the right call.
- `Tune.DropRank` is a static method on `Tune` rather than data; fine, but if kr0 later tunes drop order per level it needs to become a field.

## Fun risks (for kr0 to judge; not rule faults)

- **Scuttlers from wave 2 with no counter.** Packs of four at 5 m/s against a mech at 4.4 m/s (dash 12, 1.3 s cooldown): you cannot walk away, and 4 blasts is up to 40 of 100 armor. The Arc caster that GDD-D40 pairs with them is out of scope, so the player has only minigun and pile. In the real game packs arrive only when the zone is open. Suggest the verifier log hp lost per pack in wave 2 and 4; if it is above about 40 for a careful player, start packs at wave 4.
- **Waves 4 and 5 both have a Bulwark (kr0's open question).** In wave 5 that removes the only loader, so the wave is Bulwark + pack + sniper + 3 bots. A Bulwark is a time sink for a minigun-only build (front blocked, behind 2 per hit). Flanking works because of the 1.2 rad/s turn, but a co-op build with one mech may feel slow. Playtest note only.
- **Pack chain reaction.** Scuttler hp 18 and blast 10 mean two blasts kill a neighbour. A tight pack can wipe itself on one shot. Likely fun; worth noting for the tuning pass.
- No audio cue for the fuse or the shield break; the white pulse and the "SHIELD BROKEN" toast carry it.
