# Review: slice V (Juggernaut gait, grab/throw poses), branch view d6f71163, round 1

Read cold: `JuggernautRig.cs`, `BossView.cs`, `HardlightJuggernautViewTests.cs`, `hardlight-tdd.md` (extract...view), S's `RaidBoss.cs`, BOARD items 4-6 and the V note, the handoff, 3 captures. Unity not run; `npm test` passes (JS side only). No rule number differs from `T`: V changes no sim rule.

## Must-fix
1. **Held anchor and the "drone follows the hand" claim are unproven.** `art/.../sheet_grab_small_close.png`: the drone stays at its sim position all through Grab 0..35 and Throw while the arm goes straight up, so nothing shows the anchor lands on the palm. `real_raid_grab_throw_release.png` is a 40 m shot (boss about 25 px): it proves the poses run in a live raid, not the look. Add a test: world position of `HeldAnchor` vs the posed hand (small arm tip, super fist) at Grab tick 18, Throw and Release 0, within 0.05 of the height; and one close capture with a stand-in sphere parented to the anchor.
2. **ForearmStretch 1.15 is uniform, not a length change, and is untested for clearance.** `holder.localScale` scales the whole forearm (fist and girth 15 percent, not just length). The handoff measured x1.10 (0.1 percent gap at bend 30); the code comment still says "x1.10" beside a default of 1.15, and V also added a shoulder sink (0.04/0.06) on top. Two compensations stacked; the BOARD note says only "judge in the sheet". No test checks the block (`BlockFoldsTheSuperArm` asserts spread, not forearm vs core lens or shield mount), the core window, or `PopOut` with the bigger forearm. Add: block pose and CoreOpen pose, forearm renderer bounds vs the core lens centre (no overlap while `CoreOpen`), and a test at ForearmStretch 1.10 + sink to say which one is needed. Fix the comment. Make `ForearmStretch` const/readonly after Build: it is a mutable static read at Build and again in `RestReach`/`Dims`, so changing it from the A/B console after a boss exists desyncs the IK from the mesh.
3. **Recover to Hunt after a throw or break pops** (V's own note: the 35 degree lean starts at once, S sets no `Cd`). That is a visible 35 degree snap one tick after a 24-tick follow-through, on the signature new attack. Fix in view: let the Hunt ramp (`HuntIn`) also start after a release/break Recover by deriving it from the same lob/`ThrowCd` signal, or ask S to set `Cd` there (one line; V says no change was needed, but this one is).

## Should-fix
4. **Recover kinds are inferred, and the order matters.** Slam by `Weak-T`, charge by `Cd` agreement within 2 ticks, release by `Lobs.Any(From==Id)`, else break. I could not make it misfire: `Cd` is unclamped so after 2.3 s min (0.8 recover + 0.6 + 0.9) it reads far from `BossRecover - T`; two bosses are safe (`From == e.Id`); a lob is always longer than the 0.4 s Recover (flight min 0.8). But the safety rests on three sim constants (S can change `ThrowRecover`, flight min, or Cd handling and the view silently falls to the "break" pose). Add one pin test asserting `LobFlightMin > ThrowRecover` and that no charge Cd value can collide (loop all phases and T), and ask S for the explicit flag (`Enemy.Grip` is cleared on both exits; a `LastExit` byte hashed or not is the clean answer). Also a lob that hits a mech and is removed within a Recover of a different boss move is not handled (flight 0.8 s makes it impossible today).
5. **Gallop switch.** Judged: acceptable and co-op safe. `GallopWeight` is a smoothstep of `Speed(e)` from `Vx,Vz` (sim state), pure, no history; the "no true hysteresis" is moot because the smooth band 5.5..7.5 is continuous and the sim's speed does not oscillate across it (walk 5.46 is below the band, gallop 7.4 inside it, so the walk-to-gallop switch lands mid-band at 0.9 weight: the gallop never reaches full weight at 7.4 m/s; assert the weight at 5.46, 7.4 and 8.4 so a retune of the refs is visible). Phase uses nominal speed (fixed cadence), so it never jumps with speed noise: good.
6. **Anchor frame trap.** `HeldAnchor` is in torso units under a scaled Root; the doc says place by world position. The juicer will get this wrong; expose `HeldWorld` (position) as a method returning `Transform.position` so no one reads local values, and assert it.
7. **Super fist A/B (`Arm = Super`)** is tested for bend ranges only; no capture of the super-arm grab. Either capture it or drop the switch until kr0 asks.
8. **Reach yaw is the one non-snapshot input:** `ReachAt` scans `raid.Enemies` for the gripped drone (per frame, O(n), no allocation). Pure in (Enemy, Raid), so allowed, but state it in `hardlight-tdd.md`; the TDD paragraph says "pure function of the snapshot and tick" and omits `Raid.Enemies` and `Raid.Lobs`. Needs the one sentence (design/tdd.md co-op determinism names Raid.Lobs).

## Nits
- `GrabTime` etc. are `const = HlRoster.*`; fine. `Walk` caps 1.25 stride share: comment it.
- Hold arch asserted 18..22 against `ArchBack` 20: the assert is the constant, not a rule. Assert the torso pitch from the pose instead.
- The walk-side sheet (`sheet_walk_side.png`) does read: fist planted, long arm, knees bent. The shoulder sink is not visible and cup seating under sink is not asserted (`BallsSitInTheirCups` runs at rest only): add it at max sink.
- IK: `SolveHip` clamps asin and breaks on tiny `df`; `Stance` clamps `acos` and reach; no NaN path found. Add one sweep test over speed 0..14 step 0.1 and all states asserting `float.IsFinite` on every field (the existing range test covers speeds only at 5 points).
- Allocation: `Views_AllocateNothingPerFrame` plus no `new` in Compute; `ReachAt`/`LobFlying` loop without alloc. OK.

## Pooled view / determinism
`BossView.OnDisable` clears Raid and state; `PooledView_PosesLikeANewViewAfterReuse` covers it. No `Time.time` in Compute; `Hold`, `Ticks` use integer ticks. `BossView` still reads `t` for shake (pre-existing, cosmetic). GDD-D105 hooks unchanged; the 6 px ActorLayer exemption kept (`renderingLayerMask |= ActorLayer`); the shield mount is torso-parented, so the longer forearm does not move it, which is why no existing test breaks.

## Merge notes
- Full suite after the S merge is unrun here. HardlightAudioGateTests: the claimed failure is plausible: `AudioGate.TestRun || Application.isBatchMode` (line 38) fails when run from a non-batch editor with no runner hook, and line 39 depends on the `-audio` opt-in env; nothing in slice V or S touches it. Verifier must rerun it in batch mode before calling it environmental.
- BOARD.md was edited in d6f71163 (50 lines removed from a shared file, "BOARD.md | 50 +---"): check the merge to main does not drop other threads' rows.
- `art/` captures (9 files) are binary and in the commit: fine per CLAUDE.md.

## Verdict
Changes requested (round 1). Must-fix 1, 2, 3 before merge; nothing blocks the sim.

---

# Round 2 (view e876e635 on d6f71163, read from branch juice e1c3f25e)

Read the diff `d6f71163..e876e635`, the new tests, and the captures `sheet_anchor_small_close.png`, `sheet_anchor_super_close.png`, `sheet_walk_side.png`. Unity not run; the test claims below are read, not executed. No `Sim/` change, no clock, no Unity read in `Compute`; determinism unchanged.

## Round 1 items
- **Must-fix 1 (anchor on the palm): closed.** `HeldWorld_IsOnThePalm_AtGrab18_ThrowAndRelease0` runs both arms at Grab 18, Throw 0 and Release 0, within 0.05 H of the posed hand (small: palm lerp; super: `Fist()`), plus "within 0.06 H of the fingertips" and overhead height. The two anchor sheets show a stand-in sphere on the palm at every beat, including the super fist.
- **Must-fix 2 (forearm): closed.** `ForearmStretch` is now `const 1.10` (test asserts `IsLiteral`, mesh scale and `ForearmScale`), the comment says whole-part scale. New tests: `CupSeating_HoldsAtMaxSinkAndPopOut` (5.46, 7.4, 8.4), `Forearm_NeverCoversTheOpenCoreLens` (the lens inside the forearm's local bounds, over 300 ticks), `Forearm_StaysWhereMeasured_AgainstTheShieldPlates_InABlock`. I did not get the "which compensation is needed" A/B (1.10 with and without sink): it is a const now, so it cannot be A/B'd, acceptable.
- **Must-fix 3 (Recover to Hunt pop): closed in view.** `intoGait` blends the last `StrideIn` (12) ticks of a release or break Recover into the walk stance (`walk = intoGait`, beat weight `1 - intoGait`); the old `afterBreak` HuntIn hack is removed. `RecoverToHunt_AfterAThrowOrABreak_JoinsWithoutAPop` bounds per-tick change (lean < 6, legs < 16, arms < 14 degrees) and ends at `Walk == 1`.
- **4 (Recover kinds): partly.** `RecoverKinds_PinTheSimConstantsTheViewInfersFrom` pins `LobFlightMin > ThrowRecover`, `GripRecover > ThrowRecover`, and sweeps `Cd` x `T` for a false charge read. No explicit sim flag (S's file); still the right answer later, open question, not blocking.
- **5 (gallop): closed.** Band now 5.5..7.0 (`GallopOn` 6.25, band 0.75): 5.46 gives 0, 7.4 and 8.4 give 1, asserted, plus monotonic and a 0.02 and 0.2 m/s flip test. Note for balance: phase-3 walk is 3.0 x 1.82 x 1.25 = 6.83 m/s, inside the band (weight about 0.95), so an enraged boss shows a near full gallop while walking. Probably wanted; if not, move `GallopOn` up. Pin it with an assert.
- **6 (`HeldWorld`): closed**, asserted equal to `HeldAnchor.position` and unlike the local value.
- **7 (super grab capture): closed** (anchor_super sheet).
- **8 (TDD sentence on `Raid.Enemies`): closed** in `hardlight-tdd.md` (reach yaw reads the gripped drone's position; `HeldWorld` documented).
- **Nits: closed** — finiteness sweep over speed 0..14 step 0.1, all states, both arms; cup seating at max sink; 1.25 cap commented.

## New problems
1. **Half the throw's follow-through is now a walk-in.** The release Recover is 24 ticks and the blend takes the last 12 (`intoGait`), so for 0.2 s the legs walk in place (sim velocity is 0 in Recover) while the arm is still finishing. Not a pop, but a stationary boss stepping on the spot reads as sliding. Look at it in motion; if it slides, run the blend over 8 ticks or start the stance blend only from the knees (legs) and leave the arms to the beat. The test only measures per-tick deltas, on a synthetic `DroneBeats` snapshot, not the look.
2. **The retaken captures are partial.** Only the two anchor sheets are new. `sheet_walk_side`, `sheet_gallop_side`, `sheet_charge_side` and the 40 m sheets are from before the sink went 0.04/0.06 to 0.07/0.08 and the stretch 1.15 to 1.10 (the stat shows only two PNGs in e876e635). The walk sheet I read shows a planted long arm, but it is the old geometry; the claim that the 0.07/0.08 sink is visible or does not clip the cup is only test-backed. Retake walk_side and gallop_side before kr0 judges the gait.
3. **Real-raid test does not reach Hunt after the release.** `RealRaid_GrabHoldRelease...` stops at the release; the join is tested only on `DroneBeats`. Extend it by 30 ticks.
4. The blend also needs the break case in the real raid (a shot-dead drone): the same, low priority.

## Verdict
**Approved for merge (round 2 of 3).** Must-fix 1, 2, 3 are closed. New items 1 and 2 ride with the merge: retake the walk and gallop sheets and look at the join in motion; nothing blocks the sim.
