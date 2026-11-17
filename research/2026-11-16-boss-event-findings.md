# Juggernaut extraction event: findings from kr0's hand play (2026-11-16)

Investigation only; no game code changed. Probe: `unity/Assets/Hardlight/Tests/HardlightBossEventMeasure.cs` (all `[Explicit]`, scripted `PilotInput`, no autopilot). Numbers below come from the same file compiled with Unity's bundled Roslyn and run on dotnet 8, because no Editor was opened on this worktree (it was not imported); `unity command test run --mode EditMode --filter HardlightBossEventMeasure` runs the same code. Seed 4 (the district does not change with level; level scales HP, damage, counts). Main is `b839fe46`: GDD-D112 is accepted but **not built** (`RaidExtract.cs:224` `startCharge` runs only on the boss's death, `RaidCombat.cs:295`), so "charge alongside" cannot be measured; section 4 measures today's boss phase.

kr0's words: "the sniper should target the body like in risk of rain instead of the ground. Also I didn't see the boss use smash fist. I think we need to make the hospital area by the uplink larger and with a metroliner station and other things the boys can break. Not crowded the boss needs space to run around. The minor mobs accumulate too much."

## 1. The fist smash (the slam) can never fire at the uplink

The slam needs all of these, in `bossAI` order (`RaidBoss.cs:72-86`):
- Phase 2: boss health at or under 2/3 (`:32`, `HlRoster.BossPhase2`). Level 1 boss is 450 hp (900 x BossEase 0.5), level 3 is 1071. A firing mech reaches phase 2 at 12.7 s (L1) and 32.7 s (L3).
- `b.Aux <= 0` (8 s `BossSlamEvery`; first check 4 s after landing, `RaidRoster.cs:51`; 1 s after entering phase 2, `RaidBoss.cs:134`), and not blocking first (`:72`, a block starts 8.1 s after landing, then every 12 s; 5 in 60 s).
- `slamTarget` (`RaidBoss.cs:171-188`): a **standing Pillar chunk whose cap beam still stands**, within `BossSlamReach` 30 m of the boss and within `BossSlamMechRange` 28 m of the mech. With none it only retries every 0.5 s (`:83`). Then `b.Perch = pillar.Id` (`:78`).

**There is no pillar within reach of the pad, on any seed.** The district has 42 pillar chunks, all capped, all in two rows on the avenue's transit deck (x 107 and 135). Nearest to the terminal: **214 m** (seed 4; 208 to 221 m on seeds 1-8, 42, 1234). Within 30, 45, 60, 90 and 120 m of the terminal: 0 pillars. Of 1,597 boss-fit nav nodes inside the 45 m zone, 0 have an eligible pillar. Level makes no difference: the generator ignores level.

Staged wave-5 boss at the terminal, mech standing 3 m from it, God on, 60 s (`BossAlone`):

| level | mech | slams | throws | blocks | charges | phase 2 / 3 at |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | stands, no fire | 0 | 0 (no drone staged) | 5 (first 8.1 s) | 14 (first 1.9 s) | never |
| 1 | fires at boss | 0 | 0 | 3 | 10 | 12.7 s / 25.8 s |
| 1 | boss set to 60% hp | 0 | 0 | 5 | 14 | at once / never |
| 3 | fires at boss | 0 | 0 | 5 | 14 | 32.7 s / never |

Control (`SlamControl`): same boss in phase 2 beside the avenue pillar at (135,57), mech 14 m away: **3 slams in 60 s, first at 1.3 s** at both levels. The rule works; the pad has nothing to slam. With a full wave 5 around it (section 4), 120 s at levels 1 and 3: 0 slams, 2 to 3 throws, 9 blocks, 24 to 28 charges.

## 2. Shooting the held drone: possible, but the window is 1.5 s and it is exactly the kill time

Timeline: grab 0.6 s (`GrabTime`) + throw tell 0.9 s (`ThrowTell`) = **1.5 s** from the grab to the release (`RaidBoss.cs:355-366, 403`). `killBot` on a held drone calls `gripShot` (`RaidCombat.cs:265`), so a kill inside the window cancels the throw (boss recovers 0.8 s, cooldown restarts).

Hit test (`fireMinigun`, `RaidCombat.cs:22-45`): hitscan from the muzzle along the aim point; the **nearest sphere along the ray wins**, no aim assist and no boss preference (`HlAim.Point` is a plain camera ray, nearest enemy sphere, `HlAim.cs:20-39`). The drone's hit sphere is `R x 1.4` = 2.24 m (`:47`); the boss's is 3.7 x 1.35 = 5.0 m at its mid-height 8.1 m. The held drone sits at the fist, 17.75 m over the boss's feet and 2.2 m toward its facing (`fistOf`, `RaidBoss.cs:347-351`), above the boss sphere's top (13.1 m), so the body does **not** absorb shots aimed at the drone (checked 20, 30, 40 m; shield blocks do not apply, the drone is a separate target). Drone hp 60 x (1 + 0.1 per level above 1): 60 at L1, 72 at L3. A minigun hit is 4 x power; 11 shots/s.

Measured with the real hit code (`HeldDrone`), boss 20/30/40 m from the mech:
- Perfect aim from the first tick: **L1 dies in 1.37 to 1.47 s** (15 hits of 17 shots), inside the 1.5 s window by 0.03 to 0.13 s. **L3 (72 hp) is thrown anyway**: 15 to 16 hits (60 to 64 dmg) in 1.5 s. It cannot be stopped with a minigun at any distance.
- With a 0.3 s reaction: 13 hits, 52/60 damage at L1: thrown. So a human with a minigun never cancels it; distance changes nothing (20 vs 40 m identical to within one hit).
- Camera cursor on the drone (chase cam 20.5 m behind, 13.9 m above) gives the same numbers as a perfect muzzle line: no occlusion by the boss, no lock.
- A pilot shooting "at the boss" (the natural aim): 0 hits on the drone, 17 on the boss. kr0's answer "Not really" fits: nothing in the loop tells him to look up.
- Other weapons: shotgun 6 x 5 dmg per 0.55 s volley (cone 0.42 rad, so mostly misses a 2.24 m sphere past about 15 m); bunker-buster 70 hitscan, one-shots L1 only. The pile and winch cannot reach 17 m.

View: `HeldScale` 1.9 (`LobView.cs:65`) draws the drone 1.9x, and from 0.3 s into the grab it is moved to the rig's **palm** (`HoldInHand`, `ActorViews.cs:679-686`, `BossView.HeldWorld`) while the sim sphere stays at `fistOf`. A drawn drone about 1.9 x the 1.6 m body is wider than its 2.24 m hit sphere, and the palm may sit away from `fistOf`. I could not measure the palm offset headless (needs the rig in the Editor): verify by drawing a gizmo of the sim sphere in `FollowHeld`.

## 3. The sniper

Today it already aims at the body in the sim: `RaidSniper.cs:153,160` sets the aim to the mech's chest (`p.Y + ChestY`), tracks it for 1.15 s, **locks 0.35 s before the shot** (`SniperLockAt`, `:161`), and `fireSniper` (`:169-187`) walks the line from the sniper to the locked point (a wall stops it) and hits any mech whose chest is within `SniperHitR` 2.6 m of that point (3D sphere, so a jump also dodges). There is no lead and no hit-scan after the lock. The "ground" is the view: `SniperView.cs:233` draws the danger ring at `aim.y - ChestY + 0.15`, on the floor, and the beam ends at the chest. The ring is what kr0 reads as "the ground".

Measured (`SniperDodge`, mech vs a sniper 60 m away, 40 s): stand 7/7 hits; run sideways from 0.5 s before the shot 7/7 hits (walk 8 m/s covers only 2.8 m in the 0.35 s lock, and the 2.6 m sphere plus acceleration eats that); dash (22 m/s, 7.7 m) 0/5. Sidestepping on foot does not dodge, which is the opposite of the RoR2 laser.

RoR2 reading: a thin laser painted on the player's body, locked for the last beat, the shot goes down that line; you dodge by leaving the line or breaking sight. Sim changes: (a) shrink the hit to the body: sphere 2.6 to about 1.8 m (mech radius 1.56) or a capsule segment test of the locked line against the mech's body; (b) keep the lock 0.35 s but lengthen it to 0.5 s so a walking sidestep (4 m) clears 1.8 m; (c) re-test sight at the shot (already done by the wall ray). View changes: delete or demote the ground ring (`RosterLook.Ring`), end the beam on the chest with a dot or reticle that sticks to the body, thicken at the lock, and draw the beam through the mech to the wall behind it.

## 4. Mob accumulation (today's boss phase, activation at t=0)

Wave 5 queue (`beginWave`, `Raid.cs:575-592`; `WaveTable`): boss in the Elite's slot, then Bulwarks, walkers, snipers, drones, ticks, one drop per 0.8 s, all landing **60 to 105 m round the terminal** (`AroundLo/Hi`, `HlTune.cs:172`). Level 1: 4 drones, 1 walker, 1 sniper, 4 ticks, 1 Bulwark = 11 minors, all down by 7 s. Level 3: 5 drones, 2 walkers, 2 snipers, 5 ticks, 2 Bulwarks = 16 (drone count x1.15 per level, others x1.35, `LevelScale`). Two approach-trickle drones planted (cap 2, `ApproachCap`, flagged `Trickle`, never marked, never cleaned up at activation).

Alive minors (`Mobs`, 120 s):

| level | mech | peak | at 60 s | at 120 s | note |
| --- | --- | --- | --- | --- | --- |
| 1 | stands | 13 (7 s) | 8 | 6 | ticks gone by 30 s (latch, fuse 3 s), throws eat 3 drones |
| 1 | kills nearest minor | 11 | 3 | 0 | 11 kills, boss 38% hp at 120 s |
| 1 | shoots only the boss | 14 (30 s, 5 swarm ticks) | 10 | 10 | boss dead at ~50 s, charge trickle 4 |
| 3 | stands | 18 (11 s) | 11 | 10 | 2 snipers, 2 Bulwarks, 2 trickle drones never leave |
| 3 | kills nearest minor | 16 | 8 | 6 | 10 kills, boss still 77% |
| 3 | shoots only the boss | 18 | 12 | 12 | phase 3 at 67 s, swarm calls 5 x 2, boss dead ~110 s |

Sources and caps: wave 5 rest (11 or 16, no cap, no respawn, one per kind persists until killed); boss throws consume drones (1 per 9.8 s at L1, 7 s at L3, only when a mech is 12 to 48 m away); ticks vanish by detonation; approach leftovers (2, cap `ApproachCap` 2, forever); enrage swarm (`callSwarm`, 5 per 15 s, cap `BossSwarmMax` 8 alive, phase 3 only, killed with the boss, `rosterDown`); charge trickle after the boss dies (`TrickleCap` 4, a drop every 8 s). Stragglers marked at 2 left or 20 s after the last drop close in (`MarkLast`, `CloseInAfter`). The pad is 94 m wide, so 11 to 18 minors converge on one stationary mech inside a 45 m zone within 10 to 20 s, and a mech fighting the boss never thins them.

## 5. The uplink area

Seed 4: district 400 x 336 m; the terminal is at (349,21,53) on the podium, 51 m from the east edge and 53 m from the south edge (`RaidGen.cs:288-313`, a 94 m reserve at the far corner). **The pad is already empty and large**: within 60 m of the terminal 10,644 of 11,289 m2 are free for the boss (17 m headroom); the whole 45 m zone, 6,361 m2, is bare floor; the **largest open disc is 58.3 m radius**, centred 8 m west and 5 m north of the terminal. The only losses are the map edge (645 m2). The boss body is 3.7 m, its charge is 12.7 m/s x 1.8 s = 23 m. Nothing there can be broken: 0 chunks, 0 cover, 0 pillars.

There is **no hospital** anywhere in `RaidGen` or the views. The one building near the pad is the cream 36 m "vault" tower, 60 to 85 m tall, at (298,20,135), 97 m from the terminal; a second 48 x 56 m tower stands at x 279-327, z 223-271. The rest of the podium (x 219-400) is open floor; the plaza uplink plinth is at (259,21,135).

Where a metroliner station fits (`design/city-planning.md` rows 3 and 8: El station 24 x 96, deck 40, hall 56, always on pillars with a stair tower): the podium band z 160-215 (x 219-400, 55 m wide, nothing in it) or the pad's north edge (x 306-396, z 104-150, between the pad reserve and the vault). Put its deck on **two pillar rows with cap beams** so each pillar is a slam target, within about 35 m of the zone rim and clear of the central 58 m disc.

## Smallest fixes (no edits made)

1. Slam: add 2 to 4 pillar pairs with cap beams (a short station deck or two skywalk spans) on the pad's rim, 36 to 44 m from the terminal, in `RaidGen.cs` after `Lv.Extract` (`:311`); keep the 45 m disc empty. Each rim pillar then covers boss positions within 30 m, most of the zone. Add one EditMode test: a capped pillar within 45 m of `Level.Extract` on seeds 1-8.
2. Held drone: either widen the window (`ThrowTell` 0.9 to 1.5 s, or `GrabTime` 0.6 to 0.9 s) or lower the held drone's hit HP (a held drone takes x2 in `hitEnemy`); at 60 hp a human needs 2.3 s at 11 shots/s with 0.3 s reaction. Fix the hit sphere to the drawn drone: hit radius x1.9 while `HeldBy != 0`, and draw the sim sphere gizmo to check the palm offset.
3. Sniper: view only first (ring off the floor, beam and dot on the chest), then `SniperHitR` 2.6 to 1.8 and `SniperLockAt` 0.35 to 0.5.
4. Mobs: land the wave-5 minors in 2 or 3 groups spaced by the boss's block and throw beats instead of 11 to 16 in 7 s; cap living wave-5 minors at 6 (queue the rest until one dies); expire approach-trickle drones at activation. For D112 the same cap should include the trickle (cap 4 minus living minors).
5. Pad size: the floor is already 58 m open; add breakables around it (station, rim buildings, the vault as a hospital) rather than more floor; keep the central disc.

## After: round 2 rules built (implementer, 2026-11-16, slice S; GDD-D116 to D120 and D128 Proposed)

Same probe (`HardlightBossEventMeasure`, scripted `PilotInput`, no autopilot), re-run on commit 7ee46a86. One change to the probe: it now reaches wave 5 by the real activation (hold E 2 s at the terminal), because the dev jump to wave 5 is not staged (GDD-D116); the "Before" tables above used the dev jump. `BossAlone` clocks from the boss's landing in both runs. `Slams` counts the pillar slam and the new ground smash (`Smash`). Raw output: the probe's `BOSS_PROBE_OUT` text files.

| What | Before | After |
| --- | --- | --- |
| Slams at the terminal, mech standing, 60 s (L1 / L3, no fire) | 0 / 0 | 4 / 4, first 12.2 s after the landing (the first block at 8.1 s comes first) |
| Slams, mech firing at the boss (L1 / L3) | 0 / 0 | 2 (boss dead by then) / 4 |
| Held drone, minigun with a 0.3 s reaction, 20 / 30 / 40 m, muzzle or camera cursor on the drone | thrown in all 12 (52 of 60 or 72 hp dealt) | shot dead in all 12: 1.02 s after the grab (L1, 8 hits), 1.10 s (L3, 9 hits); the window is 2.2 s |
| Held drone, pilot firing at the boss's centre | thrown | thrown (unchanged: the cancel needs aiming at the drone) |
| Sniper, 7 shots: stand / walk sideways from 0.5 s before the shot / dash | 7 / 7 / 0 of 5 hit | 7 / 0 / 0 of 5 hit |
| Peak living minors, wave 5, the probe's six rows (swarm ticks excluded) | 11 to 18 | 6 in every row; rows with an enraged swarm show 11 counting its ticks (outside the cap, a watch item) |
| Minors alive at 120 s, L3, the pilot shoots only the boss | 12 (4 of them trickle) | 6 (the rest of the list waits in the queue; the boss dead, the charge trickle inside the cap) |
| Approach-trickle drones planted before the activation | stayed and fought | recalled at the activation (`TrickleRecalled`, no pay) |
| Charge trickle during the fight (`TrickleDuringCharge` true) | only after the boss's death | from the moment wave 5's list is spent, inside the 6 |

Not measured here (tests instead): the 8 s staging (`HardlightBossStagingTests`: lands on tick activation + 480 on the fixed spot, stomp 18 x level damage within 9 m, charge from the landing), the shockwave and jump dodge (`HardlightJuggernautSmashTests`), the ricochet spray (`HardlightRicochetSprayTests`).
