# Review: GDD-D105 Juggernaut build (round 1)

Branch `worktree-agent-a380b2e825c0ce4b2`, commits `b7dda538` (rules, views, tests) and `211e4e80` (goldens), against merge base `57a77ca6`. Rule: the GDD-D105 row (`decisions/gdd-decisions.md`, accepted by kr0 2026-11-13) and its fold in `design/gdd.md` (Juggernaut row line 492, Boss placement line 501). The reference sim (`tests/reference-sim/sim.js`) has no block, ricochet or core window (`T.juggernaut` only has the charge), so there is no `T` value to compare against. Every number is checked against the row instead.

**Verdict: fix.** The numbers match the row. One must-fix: the hold and the core window use the boss's AI clock, so they freeze while it is staggered or shut off. A Perfect into the shield, the main way to beat the block, therefore opens a 3 s core window, not the row's 2 s. One fold gap goes to the architect.

## Numbers against the row (all match)

| Row | Build | OK |
| --- | --- | --- |
| tell 0.5 s, hold 3 s | `HlRoster.BlockTell` 0.5, `BlockHold` 3 | yes |
| first 6 s after landing, then every 12 s, 9 s enraged | `BlockFirst` 6 set in `landRoster`; `BlockEvery` 12 / `BlockEveryEnraged` 9, counted from each block's start | yes |
| never during a charge or slam | the check sits after the Tell/Charge/Recover/Roar/Slam early returns (`RaidBoss.cs:71`), and it also waits while the core is open | yes |
| front 120° | `BlockHalfAngle` 60 through `InArc` (shared with the Bulwark) | yes |
| a Perfect heavy into the shield staggers it and drops the block | `dropAfter`, then `dropBlock` (`RaidCombat.cs:231`); the damage goes through, as with a Bulwark | yes |
| every 2nd block ricochets | `Blocks % RicochetEvery == 0`, shown as `0,1,0,1` in the test | yes |
| ricochet = the shot's damage minus 50% | `Round(d × 0.5)`, where `d` is taken after power, upgrade, Overclock and grade (damage-order steps 3 to 6), before stagger, trace and armour | yes |
| ricochet hits mechs only and can be dodged | an `Orb` with `Red`, 24 m/s, flying straight; `updateOrbs` tests mechs only and dies on a wall | yes |
| core open 2 s, hits ×2, armour ignored | `Weak = max(Weak, CoreTime 2)`, reusing the slam's weak path | yes, but see item 1 |
| landing 18 m out, inside the 30 m zone, away from the activator, ≥12 m from every living mech | `pickPointLanding`: `LandFromNode` 18, `ZoneRadius - r`, `LandMechClear` 12 | yes |

## Must-fix (implementer)

1. **The hold and the core window freeze during a stagger or a Blackout.** `bossAI` counts down `Weak` (`RaidBoss.cs:30`) and the block's `T` (`bossBlock`, `RaidBoss.cs:210`). `updateBot` skips `bossAI` while `Stag > 0` or `Off > 0` (`RaidEnemies.cs:19-26`). This causes three problems:
   - A front Perfect drops the block and staggers the boss for 1 s (`RaidCombat.cs:231-235`). The core window then lasts 1 s + 2 s = 3 s real time, the first second also ×1.5 for the stagger. The row says 2 s. This happens on every Perfect drop, the main way to beat the block.
   - A side Perfect during the hold staggers the boss without dropping the block. The shield stays up and stops front hits for 1 s past the 3 s hold.
   - A Blackout on a blocking boss leaves `Guard` true, so a shut-off boss still stops front hits. `reboot` (`Raid.cs:541`) does not reset `EState.Block`, so after the reboot the boss finishes its hold.

   Fix: count `Weak` and the block's hold down in real time, outside the Stag/Off early returns (as `Ping` is counted). Have the architect decide whether a Blackout or a side stagger drops the block. The row is silent on this, so do not invent a rule. Add tests: (a) after a front Perfect the core is open for `CoreTime × Hz` ±1 ticks; (b) a side Perfect during the hold does not extend `Blocking` past `BlockHold`; (c) a blocking boss under a Blackout, asserting whatever the architect picks.

## Should-fix (implementer)

2. **Stale comment.** `RaidExtract.cs:270` still says wave 5's boss and Elite "land on the terminal by pointNode". Point it to `pickPointLanding`.
3. **The landing-hit exemption is no longer tested.** `Wave5sBossDrop_DoesNotHitTheActivator` (`HardlightExtractTests.cs:410`) now asserts the boss lands 12 m clear, so "no landing hit" passes trivially. The exemption in `stepDrop` is only reached through the fallback branches. Either add a test where every node breaks the mech rule (the `loose` fallback, so the boss lands near a mech) and assert no landing hit, or say in the test that it now covers only the clearance.
4. **Rounding.** `Math.Round` is banker's rounding. The test `ARicochetBolt_DealsTheShotsDamageMinusHalf` uses a 21-damage shot, which makes 10.5, a midpoint, and rounds to 10. `hitEnemy` also uses `Math.Round`, so the build is consistent. Elsewhere the TDD says "half up" (Uplink cost). Pick one rounding rule for bolt damage, note it in `hardlight-tdd.md`, and use a test value that is not a midpoint, or assert the midpoint on purpose.
5. **The 8 m terminal clearance is a new number.** `LandNodeClear` is not in the row. It is harmless (the 18 m target rarely lets it bind) and it is documented in the TDD. List it as a sweep value next to the row's numbers.

## For the architect (GDD fold, not code)

6. **Damage order step 1** (`design/gdd.md:195`) still names only the Bulwark's shield. The Juggernaut's block also stops the whole hit, and the ricochet takes the damage after step 6. Add both to step 1 so the order is complete.
7. **Activate bullet** (`design/gdd.md:61`): "lands at the terminal" now reads against Boss placement ("never on the uplink node itself: 18 m from the node"). Reword it to "lands by the terminal (see Boss placement)".
8. **Elite landing.** The row says it explicitly ("the Elite that holds the slot below level 5 lands the same way"), so moving the level 1 to 4 Elite is intended, not scope creep. A wave 5 that holds a boss or Elite plus extra Elites would land them all through `pickPointLanding` onto the same node. Wave 5 has one Elite today, so this is a note only.

## Open questions (kr0 / architect)

9. **The ricochet can hit a partner.** The bolt hits "the first living mech it reaches" (`RaidEnemies.cs:324`), so a partner standing in the line takes it. The row says it "flies back at the shooter". This counts as a dodgeable projectile, but it is a co-op friendly-fire reading the row did not make. Confirm it, or limit the bolt to the shooter.
10. **The bolt's flight numbers are build values, not row values.** 24 m/s, 4 s life, 1.5 m out. A minigun at a ricochet block sends one bolt per stopped bullet. Dodgeability is tested with a 9 m teleport, not with a real dash at the gun's fire rate. The playtester and game-feel should check that a human can dodge a stream of bolts.

## Determinism

- No new RNG. `pickPointLanding` is a fixed index-order scan over `Nav` and `Mechs`. The old `pointNode` path also drew nothing, so the RNG stream is unchanged.
- `Raid.Activator` is set in `activate`, reset in `resetExtract`, and hashed under marker `0xAC1` when it is ≥ 0. The boss fields are hashed under `0xB10C` for the boss only, and `Orb.Red` under `0x8ED` only when set. `EState.Block` and the four events are appended. Nothing reads the clock or Unity.
- Views read the sim only (`Blocking`, `BlockTelling`, `CoreOpen`, `Ricochet`, `Orb.Red`, the `Ricochet` event). `Time.deltaTime` is used only for the plate-spread easing in `BossView`. Fine.
- The autopilot change (`HlAutopilot.cs:37-38`) is in `Sim/`. It treats a front-facing block like a Bulwark's shield (stop firing, flank at about 9 m). It is a QA bot change that moves goldens. It is justified and documented in the TDD.

## Goldens and seeds

- They are in their own commit (`211e4e80`). `HardlightGoldenHashTests` did not move: the 30 s runs meet no boss and never reach the terminal, so that is consistent.
- Co-op Tandem/revive pair moved from seed 4 to seed 6. The autopilot now flanks the block and no longer reaches a Tandem on seed 4; seeds 1 to 12 were scanned and 6 and 11 qualify. The move is justified, and the hash and end tick are recorded.
- Autopilot charge pair moved from seeds 5 and 10 to seeds 5 and 7. Seed 10 now dies to the Elite, which lands 18 m out and walks in on the pilot holding the terminal. The move is justified.
- **Extract rate dropped from 12 to 7 of 20** (level 1 solo autopilot). Most of the drop comes from the Elite's new landing at level 1, which has no Juggernaut. That is a difficulty change kr0 did not ask for at level 1. Flag it for game-feel and the sweep, and put it on `BOARD.md` as a watch item. If it holds in human play, kr0 should see it before the next itch build.

## Tests assert rules

Yes, mostly. `HardlightJuggernautTests` has one rule per test, pins each constant to the row's value, and checks tick-accurate tell, hold, cadence and core length, the 50°/70° arc edge, collapse, Perfect drop, plain block vs ricochet, damage, hit on the shooter, dodge, no enemy hit and a double-run hash. The landing tests cover seeds 1 to 5 at levels 1 and 5, plus partner clearance. Missing: the cases in item 1, a Perfect during the tell (the code cancels the tell, untested), and item 3.

## Bookkeeping

The GDD-D105 row and `BOARD.md` H2 still say "not built". The verifier updates both when this lands.
