# Smarter mobs: reviewer, round 1 (2026-11-19)

Slice: BOARD "Smarter mobs" (GDD-D143, D144, D145 Proposed, ship-first). Diff `ee31f9d0..3cf277e7 -- unity/` (Sim, Net, Tests; juicer commits ignored). Read cold against the plan, the implementer hand-off, the decision rows and the exploit-hunter plan report. `tests/reference-sim` is untouched and nothing here ports a `sim.js` rule, so there is no `T` comparison to make.

**Verdict: fail (round 1).** The code is clean and deterministic, and every new hit has a tell. But in the only measurement there is, the slice makes standing still *safer* at level 1, which is the opposite of kr0's ask. Most of that comes from one rule (the fire turn, F1). F1 and F2 block. The rest are fixes the implementer can make in the same round.

## How I checked

- The 45 new tests pass in the .NET 8 harness (`dotnet test`, Squad, WalkerMenace and JuggernautThreat suites).
- A scratch probe (scratchpad only, no repo edits) builds `ee31f9d0` (main) and `3cf277e7` (head) side by side and runs `QaRunner.Run` with a copy of the implementer's camper policy, plus `ace` and `rookie`.
- Two controlled probes: a walker against a still mech, and a burst drone's fire turn.
- `coop` persona at levels 1, 3 and 5, seeds 4 and 5: `replayHashMatch` is true on all 6 runs.

## Findings, blocking first

### F1 (blocks: fun, kr0's ask). The fire turn cuts squad damage, and the camper lives about 2x longer at level 1
- **Where:** `Sim/RaidSquad.cs:98-108` (`turnFree`, `takeTurn`, `orbLeft`), gate at `Sim/RaidEnemies.cs:224`. Rule text in D143 (2).
- **What:** only one tell can be under way per mech, and the next may start 0.35 s after the last orb leaves. That caps each mech at one orb per 0.8 s (wind-up 0.45 + gap 0.35), or 1.25 orbs/s. Each drone fires about once every 2.15 s (1.7 x 0.85..1.15 + 0.45), so 4 drones used to put out about 1.86 orbs/s. The cap cuts that by about a third, and by more at level 3 and up, where bursts double the orbs. D143 says "orb damage, speed and cooldown are unchanged, so a pilot who moves meets about what it meets today". In practice every pilot meets fewer orbs from any squad of 3 or more.
- **Measured** (harness, camper persona, level 1, seeds 1 to 10; time to death):

  | Build | Mean | Died before wave 4 |
  | --- | --- | --- |
  | main | 131 s | 6 of 10 |
  | head | 276 s | 4 of 10 |
  | head with the turn turned into a start stagger (below) | 168 s | 5 of 10 |

  Head also gave the level-1 ace slightly longer runs. The plan's fun bar is "the camper loses armour at least twice as fast as on main and, at level 1, dies before wave 4 on most seeds". On this sample it loses armour about half as fast. The sample is small and autopilot-driven, so the verifier's Unity sweep decides, but the direction is clear.
- **Fix:** keep the beat and drop the throttle. Space the *starts* of tells by `SquadFireGap` per mech: `turnFree = Tick - p.LastTellAt >= gap`, with `takeTurn` stamping `LastTellAt`. No one holds the turn. A burst's second orb sits under the same spacing. Orbs still never arrive as one salvo (each is at least 0.35 s after the last), and the cadence each drone has stays the same. Rename and hash the field. Amend D143 (2). Re-run the camper and ace before and after. If the camper still does not lose at least 2x faster, the remaining gap is the walker (F5) and the rooftop case (F9), not more orbs.

### F2 (blocks: a stall a kiter can force at level 3 and up). A burst drone out of range holds the turn and silences its whole squad
- **Where:** `Sim/RaidSquad.cs:69-73` (the turn is released only on death, Wind 0 with Burst 0, held, Off or Dropping); `Sim/RaidEnemies.cs:224` (a tell needs `dist < DroneRange * 1.2`, which is 48.75 m).
- **What:** after the burst's first orb, `Burst = 1` keeps `p.Turn`. If the mech then gets more than 48.75 m from that drone while it is still in sight (DroneSight 62.5 m), the drone can neither tell nor clear its burst. Burst is cleared only when sight is lost. Every other drone on that mech waits. A mech walks at 8 m/s and a drone flies at 4.4, so a kiter can hold this state.
- **Probe:** level 3, drone A fires its first burst orb and is then held at 55 m in the open street. A keeps the turn for 6.0 s straight, and drone B at 25 m, in sight and ready, does not tell once in that time.
- **Fix:** F1's start stagger removes held turns entirely. If the turn is kept, release it in `squadTick` once `Wind <= 0` and `Tick - LastOrbAt > DroneBurstGap + DroneWindUp + 0.2 s`, and clear `Burst` (with the full cooldown, as when sight is lost) when the holder is past `DroneRange * 1.2`. Add a test: a burst holder pushed to 55 m, and a second drone still tells within 1.5 s.

### F3. Bracing in Netsight counts as camping
- **Where:** `Sim/RaidSquad.cs:60-68` (the sample runs whatever the mech is doing); `Sim/Raid.cs:279` (`Braced = InMap`: no move, fire, dash or jet).
- **What:** Netsight is a GDD pillar ("Netsight", gdd.md:233), and opening it braces the mech. Stand and fire for 3 s, then open the map for 2 s to cast, and the pilot is camping. That brings the flank drone, sprints from any range, the hurl from 12 m and boss waits at 2x, all as punishment for using a core verb.
- **Fix:** skip the camp sample (freeze, do not reset) while `p.Braced`. Bracing cannot fire, so there is nothing to exploit. Test: braced for 8 s, `Camping` stays false. Add a line in D143.

### F4. The boss's camping speed-up runs when *any* mech camps, wherever it is
- **Where:** `Sim/RaidBoss.cs:39` and `:828` (`anyCamping`).
- **What:** in co-op, a partner standing still 200 m away makes the Juggernaut's leap and smash come twice as fast at the pilot who is fighting it. That punishes the mover for the camper. D145 (5) says "against a camping mech".
- **Fix:** apply `CampWaitMul` to `HurlCd` only when `hurlTarget` would be a camper. For `LeapCd` and `SmashCd`, apply it only when the boss's nearest or hunt target camps (`IsCamping(huntTarget(b))`). Test with two pilots: B camps 150 m away, A moves, and the leap wait is unchanged.

### F5. A walker sprint from 31 to 55 m never lands, and the stomp replaces a 22 ram with a 14 stamp
- **Sprint:** `Sim/RaidWalker.cs:88-93`, `Sim/HlTune.cs:231-232`. From `SprintHi` 55 m the run covers 5.82 x 3 = 17.5 m and stops at about 37 m, outside `WalkerEngage` (13.75 m). It then recovers 0.6 s and waits 7 s. A ram follows only from about 31 m or nearer. My still-mech probe (level 1, open street) agrees: first hit from 50 m at 13.6 s on head against 17.5 s on main, and 9.6 against 13.2 s from 40 m. That is better, but from 55 m a sprint is mostly pawing and standing. The implementer flagged this (open item 3).
  - **Fix (architect's tunable, pick one):** `SprintHi = 30` (every sprint lands, and the 30 to 55 m band walks), or `SprintTime = 4.5` with `SprintHi = 40` (5.82 x 4.5 = 26 m + 13.75 m). Either keeps the sprint under the mech's 8 m/s.
- **Stomp:** `Sim/RaidWalker.cs:81-87` runs before the ram check (`RaidEnemies.cs` walkerStart, then the ram). On main, a mech within 13.75 m beside the walker got the ram: its tell aims `Cx/Cz` at the mech, so the ram does reach the flank, despite the plan's premise. Now a mech within 7.5 m outside the front 45 degrees gets a 14 x DmgMul stomp instead of a 22 x DmgMul ram. That is a nerf for flank-huggers.
  - **Fix:** stomp only while the ram is cooling down (`b.Cd > 0`). Or give the stamp at least ram damage. Then fix the D144 wording ("where the ram cannot reach").

### F6. Cancels skip the sprint and stomp cooldowns
- **Where:** `Sim/RaidCombat.cs` stagger, `Raid.cs:583` Blackout end, `RaidWalker.cs:34` Decoy. Each sets Recover or Hunt but never `SprintCd` or `StompCd`.
- **What:** a staggered walker tells again as soon as its 0.8 s Recover ends. That makes a tell-stagger-tell loop, and Perfect play is paid back with more tells.
- **Fix:** set `SprintCd` or `StompCd` at the tell's start, as `startHurl` already does for `HurlCd`.

### F7. Called drones count against the enraged tick swarm cap
- **Where:** `Sim/RaidBoss.cs:803-807` (`swarmAlive` counts every unit with `Owner == b.Id`).
- **What:** with 4 called drones alive, phase 3 calls at most 4 ticks instead of 8. The enrage gets softer because of the new move.
- **Fix:** count `Kind == EnemyKind.Tick` only. Test: 4 called drones alive, and an enraged swarm still lands `BossSwarmSize`.

### F8. Rule text no longer matches the code (architect)
- **D143 row:**
  - It still says the pilot's aim sends a drone to cover. EX-4 removed that.
  - It says half a squad may hide (the code allows a third).
  - It says "within 8 m of one spot" (the code uses a 14 m box over a 12 s trailing window).
  - It says the zone is "never camping" (the code says 10 s in the zone).
  - It does not say Marked drones skip cover.
- **D145 row:** "they fight as any drone (D143)". In practice called drones are Marked once the wave tail marks everything (`Raid.cs:646` and `:667`), so they never run the squad brain.
- **Docs:** `design/prototypes/hardlight.md` (enemy lines, Try it) and `hardlight-tdd.md` §4, §5, §7 (protocol 20) and §10 are not updated yet. That is the plan's architect step after each slice, so it is open, not a code fault.

### F9. Fun risk: the rooftop camper, the player moment, is barely touched
- **Where:** walkers see only within 4 m of height (`RaidEnemies.cs:317`). Cover is tested at the drone's own height against the mech's eye.
- **What:** the player moment ("I plant my feet on a roof") gets the flank drone and the hurl, but no sprint. Cover spots are rarely hidden from a roof eye, so drones on a roof mostly do not hide. That may be right, but it should be judged.
- **Fix:** none in code now. Ask game-feel and the playtester to play the roof case named in the plan.

### F10. Minor
- **Hurl lead:** `RaidBoss.cs:876` uses `LobLead` 0.6. A pilot walking in a straight line at about 6 m/s is still caught by the outer ring (impact about 5.7 m from it at 50 m). A turn or a dash beats it, so this is fair, but the rule's promise is about camping. Consider `LobLead` 0 for the slab, so the ring sits on the mech.
- **No cancel events:** a hurl ring, stomp ring or sprint lane cut short by a stagger, Blackout or Decoy emits no cancel event. The juicer must drop those visuals from state (`Raid.HurlTelling`, `SprintTelling`, `Enemy.State == Stomp`), not from event timers. `HurlAt` also stays set after a stagger. It is hashed and harmless, but reset it to -1 in the stagger path for tidiness.
- **Weak test:** `HardlightSquadTests.cs:333` (`InTheChargingZone_CampingWaits10s`) only asserts a constant. Make it a behaviour test: a mech in the charging zone for 8 s is not camping, and at 11 s it is. There is also no test that the truck never camps.

## Determinism, co-op, performance: pass
- **Determinism:**
  - New math is `DetMath` (Atan2, Sin, Cos, Pi) plus `Math.Sqrt` (IEEE-exact, used throughout the Sim already).
  - Cover hold and call placement draw from the raid `Rng`.
  - Every loop runs over `Enemies` or `Mechs` in list order, and tie-breaks fall back to Id or Idx.
  - There are no engine types, clock reads or dictionaries.
- **Hash coverage:**
  - Hashed: the drone fields `Sq`, `SqT`, `SqX/Y/Z`, `SqHp`, `SqAll` and `CoverCd`; the walker's `SprintCd` and `StompCd`; `Called`; the boss's `HurlCd`, `CallCd`, `Calling` and `HurlAt`; a tick's `Owner`; the mech's camp ring, `CampT`, `Camping`, anchor, `Turn` and `LastOrbAt`; and `Lob.Slab`.
  - `SquadRaysPeak` is diagnostic and correctly left out.
  - If F1 adds `LastTellAt`, hash it.
- **Co-op:** the 2-pilot replay matches at levels 1, 3 and 5. A per-mech turn means two pilots each get their own beat. Protocol is 17 to 20, and the NetCore, Flag, Salvage and TuneData pins are updated. Golden and co-op replay pins still need re-recording in Unity (verifier).
- **Missing test:** add a 2-pilot `SameSeedTwice` to `HardlightSquadTests`, with one camping and one moving and the boss called. The existing one is solo.
- **Performance:**
  - Squad rays: at most 4 per think (cover) and 3 (peek), only after a hit or at a peek, never per frame.
  - The hurl target check casts one ray per mech in range, and a miss retries after 0.5 s.
  - The per-tick work is O(mechs x enemies) for the turn lookup and O(n^2) per drone think for slot ranking. Both are negligible at wave sizes.
- **Tells:** sprint 0.7 s then the ordinary 0.5 s ram tell (no contact damage on the run), stomp 0.6 s with a ring, hurl 1.2 s with the ring locking at 0.35 s, call roar 1.0 s. The chain from phase 2 uses the smash's own tell. Nothing lands without one.

## On the implementer's open items
1. **Golden and co-op pins:** verifier, in Unity. They cannot be judged here.
2. **QA1 quiet gap (seed 5, 36.4 s against 25.8 s):** my runs show longer quiet gaps with enemies alive on head (ace L1 up to 49 s, main up to 39 s). That fits the "timeline shift into a pre-existing Marked-hunt stall" reading, but F1's slower drone damage also lengthens waves. Re-measure after F1 before the architect decides. Do not loosen the test.
3. **Sprint from 55 m stops short:** confirmed. See F5.
4. **Sweep not run:** my numbers above are a pre-sweep signal, not the sweep.
5. **Level-3 boss phase-3 test widened to seeds 1 to 12:** acceptable as a search, but it hides a difficulty change. Record in the tuning run which seeds reach phase 3 on main and on head, so game-feel can judge "still falls on some seeds".

## Hand-back
- **Implementer, round 2:** F1 and F2 (blocking), then F3, F4, F6, F7 and the F10 test and reset items. Re-run the 3 suites, plus camper and ace at levels 1 and 3, seeds 1 to 10, main against head.
- **Architect:** F5 numbers, F8 rows and docs, the F9 roof case for the playtester.
- **Juicer:** F10, the visuals cut short.
