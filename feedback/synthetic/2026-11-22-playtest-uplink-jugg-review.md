# Review: Playtest fixes, Uplink bubble and Juggernaut throws (round 1)

Reviewer, 2026-11-22. Branch `claude/playtest-fixes-uplink-jugg`, `git diff f15cb55e..3d6b6dcd`, against the BOARD.md plan "Playtest fixes: Uplink bubble and Juggernaut throws (architect, 2026-11-22)", GDD-D173/D174 (Proposed), GDD 74-81 and 473-475. `npm test` green (exit 0). No Unity run (the implementer's batch results are on BOARD.md).

**Verdict: pass, with minor items.** No rule mismatch against the plan or D173/D174. No rule here is ported from `tests/reference-sim/sim.js` (both are new rules), so there is no T comparison.

## What checks out

- **Determinism:** the new code is float compares in the existing `grabbable` pattern, a `foreach` over `Mechs` in list order (`winched`), and a pure `Carried` predicate. No clock, no Unity, no new hashed field (`Grip/HeldBy/Thrown` already hash for any Enemy, `Raid.cs` 0x6819). Ties still go to the lower Id.
- **Mag-winch:** a walker cannot be on a winch and in the fist at once. `grabbable` skips `WinchStun`, `YankBy`, and `winched` (WinchOn 1/3 on that Id). The hook skips a held target (`RaidItems` 177), and a latched winch drops if its target gets held (`RaidItems` 253). The release paths (shot dead `gripShot`, heavy hit `gripHeavy`, stagger or Blackout `breakGrip`, boss death `dropHeld`) all clear `HeldBy`, set `Dropping` and leave the walker alive and fighting.
- **Pay:** `release()` sets `Alive=false` with no `EnemyKilled`, so a walker gets no pay when thrown or when it lands. Shot dead, it pays once through `killBot`, which then calls `gripShot`. Nothing pays twice. The x2 damage is kind-blind (`RaidCombat` 260). The hit sphere stays at the drone-only x1.9, which is correct.
- **Held walker AI:** the `HeldBy` early return in `updateBot` covers all kinds. `startGrab` resets the walker to Hunt and calls `packOff`.
- **Net:** there is no new message. Protocol 39 is a sim change and both peers compute it. All five protocol pins moved together.
- **Goldens:** no golden file is in the diff. The implementer reports 5/5 GoldenHash (Level1Solo, Level1SoloWithElite, Level3Pair, FoundryConvoyPair, DeckJuggernaut). ScriptedWave5 was re-recorded once with a cause line, and the implementer proved D173 alone keeps the old hash.
- **Mag-winch-claimed files:** `HlTune.cs` changed one line (181) and `HlBuild.cs` one line. Both are minimal.
- **Docs:** `hardlight.md` 73/75, `hardlight-tdd.md` 120 and the protocol row, and the `tuning-runs/README.md` row are updated. D173/D174 are logged as Proposed.

## Items (newest problem first)

1. **Hidden crush on a grip break (fun or rule risk).** A walker dropped from the fist lands through `stepDrop` (`RaidEnemies` 127-130). Walkers are `Armored`, so any mech within R + MechRadius under the fist takes 10 x DmgMul, and `EnemyLanded` fires as if it were a drop-in. Drones never did this (not Armored), and D174 does not state it. Breaking the grip with a Perfect in melee can therefore hurt the player who made the good play. **Implementer:** skip the landing hit for a walker that fell from a grip, for example with a flag set in `breakGrip`/`gripHeavy`/`dropHeld`, or ask the architect to write the crush into D174.
2. **Missing tests.** Add the following to `HardlightJuggernautWalkerThrowTests`:
   - a heavy hit on the held walker drops it (`gripHeavy`, `BossGripBreak` V 3);
   - the boss dies holding a walker (`dropHeld`): the walker falls, lives and pays nothing extra;
   - the plan's "a thrown walker frees wave 5's room (D120 cap)" case. Today only `Alive` is asserted. Either add a cap test or note on BOARD that the `Alive` check is accepted as coverage.
3. **Unalerted garrison guard (minor).** `grabbable` does not exclude `Site >= 0 && !Alerted`. If the grip breaks, the guard lands somewhere new and stands at a "post" that is not its own. **Implementer:** exclude unalerted guards, or alert one on grab.
4. **Claim and scope.** `Sim/RaidWorld.cs` (`Carried`) is outside the claimed files. The edit is justified, small and does not move drones. **Implementer:** add `Sim/RaidWorld.cs` to the BOARD claims row (line 51).
5. **Docs left for others.**
   - `design/gdd.md` 78 still says 11 s, and the Juggernaut grab text (473-475) is drone-only. The gdd-keeper folds these once kr0 accepts D173/D174.
   - The plan's out-of-scope ideas (ticks, snipers or wrecks as ammo; a walker throw with its own damage; thrown enemies hurting enemies; a shorter E hold) are not in `design/proposals.md`. **Implementer or architect:** add them.
6. **Pin note.** The ScriptedWave5 comment says "batch, Mono". The plan asked for an Editor re-record. Both run Mono, so the hash is valid; no action unless the verifier sees a mismatch in the Editor.

## Determinism and co-op

No risk found. The pick, target and timing are tick-driven and order-stable. `TwoMachines_PickTheSameWalkerAndTarget_AndHashAlike` and the input-log replay test cover it.
