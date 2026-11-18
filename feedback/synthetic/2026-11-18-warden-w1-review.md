# Warden W1 review: the Uplink boss sim and view hookup (round 1)

Reviewer, 2026-11-18. Diff `origin/warden-sim...origin/warden-w1` (W1 commit `9e68214a` plus its merge of main, `134a5fce`; the merge only brings W2's
rig, gait, meshes and Lab files, already reviewed in `2026-11-17-warden-w2-review.md`). Checked against GDD-D133 (Accepted), the Warden plan on
`BOARD.md` (W1 bullet, Claims), the `hardlight-tdd.md` W1 row and the `metr0niks-unity` skill. The code was not compiled; I read it as a compiler.
kr0's priority today: features on main, so one round, and only merge or play breakers are block/fix.

## Verdict: pass (no block, no fix). Merge after the verifier's `unity recompile` and EditMode `--filter HardlightWarden`.

## What I checked and found sound

- **Compile.** Every member, overload and namespace the new code uses exists with that signature: `DetMath.{Sin,Cos,Sqrt,Atan2,Pi,TwoPi}`,
  `Raid.{AngTo,Emit(…x2,y2,z2),Los,FloorAt,Dist2,atPoint,pickBossSpawn,dropIn,reboot,fireSniper,hitMech,hitEnemy,blastDone,BlastOffsets}`,
  `District.{Damage(x,y,z,amount,by),Chunks,Grid.W/D,ChunkAtCell}`, `Chunk.{Kind,State,Cells,Min*,Max*}`, `Mech.{Grounded,Stats.Immune,Shove*,Bw.Add,Idx}`,
  `HlMoveTune.{MechHeight,ChestY,BossHeight}`, `RulesProfile.EnemyOverclockMul`, `WaveTable.BossOf`, `StateHasher.U/F/B`. `walk(Enemy,float)` is a
  new overload beside RaidBulwark's 5-argument one (no clash); the other new private names are unique in `Raid`. `pickPointLanding`'s new defaults are
  consts. `case EnemyKind.Boss when e.W != null` is legal before `default`. View: `WardenRig.{Ready,Build,Rest,Apply,RiderL/R}`,
  `WardenGait.{Evaluate(in …, rest, feet, pose),BodyVelocity,TurnRadius}`, `WardenGaitInput` fields (Velocity is a Vector2, as assigned),
  `TripoKit.MakeMaterial(a, Color, in LookProfile)`, `TripoKit.LookProfile.Boss`, `PInk.{Box,Cyl,Pivot,Orange}`, `Pal.{GovRed,GovDark}`,
  `EnemyView.{Last,Track,RM,mark}`; `Hardlight.Runtime.asmdef` already references Sim and Ink. Tests: `BossStage.*`, `Raid` ctor, `DevTeleport`,
  `DevCast`, `SpawnAt`, `Charge`, `Rng` exist; `internal` calls are covered by `InternalsVisibleTo("Hardlight.Tests")`.
- **`EnemyKind.Part` everywhere.** Sim: `updateBot` returns for a Part before any `switch (b.Kind)`; `ScrapRange`/`KillBandwidth`/`BodyOf`/`dropIn`
  defaults are never reached (killBot's Part branch returns first; parts are built by `addPart`, not `dropIn`). `Roster` is true for a Part (Kind >=
  Sniper), so its roster hash terms are hashed: deterministic, harmless. Runtime: `EnemyViewRoster` handles it; `NetsightScreen.KindName`,
  `EffectsRow` (`k >= lines.Length`), `RosterCues.Big`, `HlOffFx.IsBoss`, `DevConsole`'s per-kind count (array sized from `Enum.GetValues`) all tolerate
  6; `ActorViews` pools only Walker, Drone, Sniper. Net never sees `EnemyKind` (lockstep). Tests: `QaZoneAce`'s switch is non-exhaustive (fine);
  `HardlightNeonLookTests.NoEnemyOrMechRendererCarriesTheSpillLayer` now also makes a Part view (an empty mark: fine).
- **Switch off, goldens.** Every touched shared path is a no-op with `W == null`, `Host == 0`, `Fixed == false` and empty `WardenShells`; no RNG
  draw, no hash term. `landingStomp` and `pickPointLanding` moved from const-folded squares to runtime `r * r` of 9, 12 (exact): no float drift.
- **Co-op.** DetMath only in new code (`AngTo` is existing pure arithmetic); every loop is index or list order; no clock, no Unity in Sim; the view
  reads `Time.time` only for the idle sway.
- **Softlocks.** The hull is always hittable (aimed 3D rays; sphere 5.1 to 19.9 m up) and Extract's `ChargeBossId` is set as for the Juggernaut;
  `rosterDown` kills the parts and belly ticks with the hull (Owner), so nothing is left behind; riders are Owner -1, outside `Wave5Minors`, and
  fight on as snipers; `wave5Landed` fires on the Warden's point drop, so wave 5's groups release; no-landing (`n < 0`) falls back as the Juggernaut does.
- **NaN.** Every division is guarded (`d > 0.5`, `l > 1e-3`, `dt > 0`). No list mutation inside a `foreach` over `Enemies` (adds happen only in
  `wardenTick`/`stepDrop` under the index loop).

## Nits (newest first; none blocks the merge)

1. `Sim/RaidCombat.cs:180`: the pile's knockback skips only `Boss`, so a heavy on a leg Part sets `KnockT` that
   `partTick` never steps (stays > 0 for good; a `Knock` event fires). Harmless now; skip `Fixed` in the knock (`b.Kind != Boss && !b.Fixed`).
2. `Sim/RaidCombat.cs:173-178`: the pile's reach test is a vertical column, so a mech under the belly piles the hull 8 m above it. Fun risk with the
   safe spot under the hull in phase 1 (exploit-hunter's list); consider skipping the hull for the pile unless it is Down.
3. `Sim/RaidCombat.cs:217,219` + `RaidWarden.cs:206`: a leg-break stagger opens the whole hull (x2, armour ignored) and also adds `StaggerTaken`;
   D133 says the eye cluster. Fine as a W1 simplification; note it in the TDD row and let the probe say if the kill time is too short.
4. `Sim/RaidWarden.cs:152-155`: `partTick` ends a part's Blackout with no `EnemyOn` (a view that dimmed on `EnemyOff` stays dim). Call `reboot` or emit it.
5. `Sim/RaidDev.cs:85`: the net dev Spawn accepts `EnemyKind.Part` (only the console filters it): a hostless Part drops with boss health. Reject it there too.
6. `Runtime/Ui/NetsightScreen.cs:359-371`: the 6 parts draw as 6 extra small foe markers round the Warden (kind 6: drone icon, empty label). W3: skip Parts.
7. `Sim/RaidWarden.cs:192-199`: the belly hatch stops once it is Down; D133 lists only walk, claw and stomp as lost. Open in the note; kr0 or architect.
8. `Sim/HlWarden.cs:72`: `KillBw` is unused (the kill pays `HlTune.BwBoss`, also 40). Read it in `killBot` for the Warden or drop the const.
9. Claims: `Sim/RaidPods.cs` and `Sim/RaidDev.cs` are edited outside the W1 and J claims (one line each): add them to the Claims line.
10. Plan: no Warden golden recorded and the kill-time probe not run (both in the note). Verifier: run `HardlightWardenMeasure` and record the golden
    in its own commit; the 100 to 150 s pair target is untested.

## Open questions (none new for kr0 beyond the note's: footprint 22 x 18 vs 32 x 24, mid-side riders, hatch after the collapse)
