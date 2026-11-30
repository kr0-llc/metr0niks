# Review: Undercity polish round P1, P2, P3 (reviewer, 2026-11-30)

One review round per slice (kr0 2026-11-23). Plan: BOARD.md "Undercity polish round (2026-11-30)" at `f3722797b`. Branches `polish-p1` (57b11748d), `polish-p2` (6d410c533), `polish-p3` (882e31606), each diffed with `git diff f3722797b...<branch>`. Utest logs read, not rerun: `utest-polish-p1.log`, `utest-p2-1.log`, `utest-p2-play.log`, `utest-p3-1..5.log`. Inputs: DP (deep playtest), GF (First Light game-feel).

**Scope checks**
- P2 and P3 change no files under `Sim/`, `Core/`, `Net/` or `Gen/`; P3's sha1 of an empty diff matches.
- Every changed file is in its slice's claim, apart from the protocol pin lines in P1's tests and the test files each slice updated, which the plan allows.
- `git merge-tree` merges all three pairs cleanly, and a three-way merge (p1 then p2, then p3) is also clean.
- `qa-fixes-1` has no commits yet and is still at protocol 113.

## P1: drone hover cap and damage probe (Sim, protocol 114)

Rule check:
- `HlTune.DroneHoverMax` is 12. `RaidEnemies.hoverCap` is called after the hunt branch and before the pod pull. It does not run for a Decoy lure. Its reach is `DroneRange` x 1.2. This matches plan step 2.
- The GDD still says "hovers at 8 m". `DroneHover` is still 8, and 12 is a ceiling, so the GDD text needs no change.
- Determinism: there is no Rng, the 8 headings are walked in a fixed order, the code reads only `FloorAt` and `DroneSolid` grids, and it uses the same `(float)Math.Sqrt` as the code around it. There are no clock or Unity reads. The goldens were re-recorded under .NET 8 only (the known Mono gap).
- Utest: 94 classes pass. The 3 reds (`LabArenaTests.Arena_SniperFindsARoof`, `HardlightDistrictScaleTests.ClutterStaysOffTheWalkingLanes`, `QaSnagTests`) also fail in older logs (`utest-main.log`, `s5-utest-run*.log`), so they were there before this slice.

### Must-fix
1. **Step 1's probe stops at about 40 s, so most damage sources are never measured.**
   - Where: `Tests/QA/QaUplinkDamageProbe.cs`.
   - Problem: the pilot dies 3 of 3 at 40 to 43 s with 0 relays spliced. The plan asks for armour lost from the patrol, the vault squad, the trickle after splices and the boss. None of these is ever reached.
   - Why it matters: what the probe did measure undercuts GDD-D226's premise.
     - Patrols did 0 damage in that window.
     - After the fix, relay guards are the largest source (38%), and D226 does not touch them.
   - Fix: add a run mode that lets the pilot survive while damage is still counted (for example `PT_GOD=1`, or refill armour and log what it took). Then the pilot walks the whole raid to the activation and the boss. Post that full table under the slice before steps 3 and 4 move any number. The change is test-only and stays Nightly.

### Minor (fold forward)
- `HardlightUplinkEaseTests` tests a made-up street-and-roof pair, not the plan's "relay-0 leg" on op 1. Add the relay-0 case when steps 3 and 4 land.
- Fun risk: at a roof edge, the hunt branch can lead a drone back over the roof and `hoverCap` then sends it off again, so it may bounce in and out. Add a trace over 10 to 20 s showing it settles, or add hysteresis.
- `hardlight-tdd.md` s10 (the testing table) has no row for `HardlightUplinkEaseTests` or `QaUplinkDamageProbe`.
- Fun criterion not met: the probe pilot reaches the activation on 0 of 3 seeds. P1 alone does not make op 1 survivable, so the itch NO-GO stands until steps 3 and 4.

## P2: HUD and onboarding (views)

Checked:
- **35% vs 30%:** the implementer is right. GDD Interface says "below 35% armour"; the plan was wrong.
- **Strip box:** P2 writes `_HlStripBox` as (xMin, yMin, xMax, yMax) in viewport units 0..1 with the origin bottom-left. P3's shaders decode it as clip to NDC, with the `_ProjectionParams.x` flip, then `*0.5+0.5`. The coordinates match; only what "all zero" means differs (see cross-branch).
- **Per-frame cost:** `StripReadout` is a struct, `GetPreferredWidth` is cached, and globals are set only when they change. No per-frame garbage beyond the per-event closures noted below.
- **Utest:** 70 classes. One fail, `HardlightUiS4FixTests`; the builder changed that test and reports a PASS rerun, which is not in a named log. PlayMode `TutorialPlayTests` 1/1.

Playtest items:
- **Fixed in code:** DP-2, DP-4, DP-6 (see the D211 note below), DP-9, DP-10, DP-12 (receipt only), DP-13, DP-17 (rings, keys, combo), GF-1, GF-5, GF-7, GF-8.
- **Partly fixed:** DP-14 and GF-3 (must-fix 1 and 2).

### Must-fix
1. **Only the Uplink terminal's prompt holds the lane.**
   - Where: `HlHud.TickLane` sets `Lane.Prompt = holdLabel.gameObject.activeSelf || ...`. `holdLabel` shows only for `HoldShown`, which means `HoldPick == HoldTerminal`.
   - Problem: the HOLD E prompts for relays, vault doors, crates and First Light's junction box are drawn by `InteractFx`/`RelayFx`, so they never hold the queue. DP-14's frame 74 (HOLD E · SPLICE RELAY) and the plan's "the bestiary card waits for ... any prompt" are not met.
   - Fix: set `Prompt` from any E prompt on screen (a bool exposed by `InteractFx`/`RelayFx`, or the raid's `HoldPick` for the local mech in reach). Add a lane test with a relay prompt.
2. **Wave and Elite toasts can be dropped under a card.**
   - Where: `ToastLane.Tick`.
   - Problem: a toast queued behind the current item ages and is dropped at `ToastWait` 1.5 s, but a BESTIARY or COLLECTION card holds the lane for 2.2 s. So "Wave n incoming", "Wave n · Elite incoming", "Elite walker inbound" and "Wave n held" disappear if a new-kind kill or a poster card is up. GDD Interface and GDD-D211 (4) announce wave arrivals and Elites with a toast.
   - Fix: those toasts cut a card, as a grade does (the card goes back to the queue whole), or they are exempt from the drop. Add a test: a card is up, a wave toast is pushed, and the wave toast shows.

### Minor (fold forward)
- **GDD conflict, plan's call:** "HOLD THE BLOCK · 3 CAMERAS" puts a count in the line. GDD Interface's Liberation line is "HOLD THE BLOCK", GDD-D211 (1) keeps counts out of the strip, and the TDD says "D211 keeps counts out of the line". The plan asked for it (DP-6). Either kr0 accepts it and gdd-keeper folds it in, or revert to the plain line plus Dz33's zone-entry line (DP-6's other half, not built).
- **Low-armour bark:** the 3 lines are the implementer's placeholders. The plan's lore-writer drafts and critic pass did not happen. "She can't take much more" calls the mech "she"; run it past narrative-consistency. kr0 picks before itch.
- **Per-event allocations:** `Lane.Push` allocates an `Item` and a closure on every event. Spamming DashDenied or JetDenied allocates each press. Pool the items or cache the delegates.
- **`Lane.Clear` and the bestiary flag:**
  - Problem: `Lane.Clear` drops queued cards without calling `Show(false)`. If the HUD clears the lane (`ClearToast` or a raid change) without `PropagandaFx.Clear`, `monsterPending` stays true and no more bestiary cards show that raid.
  - Fix: check the order at raid start and add a test.
- **Stale strip box:** `_HlStripBox` keeps its last value after the HUD goes away. HlHud has no `OnDisable`/`OnDestroy` that zeroes it.
- **Weakened test:** `HardlightUiS4FixTests.BreatherStrip_IgnoresADashToast` now ticks the WAVE CLEARED toast away before it checks, so "the countdown still shows" passes trivially. Rewrite it to keep the original intent.
- **Not done, next slice:**
  - DP-12's "2 PODS LOST" HUD callout at LIBERATED (`HlPodFx`/`HlPodHud`).
  - The Netsight header still reads UPLINK READY in a Liberation (`NetsightView`, unclaimed).
  - GF-3's box lamp above the mech while it is held (not in the plan).
- **Captures:** they are batchmode renders with the canvases in camera space, so the crosshair and arrows sit off their in-game spots. The verifier owes a hand capture of DP's frames 20, 45, 74 and 85.

## P3: look (views and shaders)

Checked:
- **Draws:** none added; no new keyword or pass.
- **Orbs:** emission stays under the bloom knee.
- **Holograms and screens:** the core cap and the screen punch are on `look` switches, ALU only.
- **HudKeepOut:** its strip band (580 x 120) covers P2's plate (at most 568 x 113).
- **holostreet:** off by default, with evidence (the plan said on unless kr0 says no): a kr0 call.
- **Utest:**
  - The only `--changed` run (`utest-p3-2`) had 5 `HardlightShipCheckTests` reds, which the final lift rework fixed.
  - It also had "no results" for the Voxel2 classes and `HardlightUndercityHousingViewTests`.
  - Final-tree rerun: 4 classes pass (`utest-p3-5`).
  - The other `ActorViews` users passed only on the older orb code.

### Must-fix
1. **The 8 m near plane slices bodies that are not world cells.**
   - Where: `ChaseCamera` (`look lensnear`).
   - Problem: the plan asked for a fade. The build moves the camera's near clip out to 8 m and keeps it clear only of the followed mech and the district grid, sampled by 5 rays.
     - The co-op partner's mech within 8 m of the lens is cut open.
     - So is the Juggernaut's hull while it stands 5 to 8 m from the lens. The lift starts only once the lens is pulled under `LiftKeep` 5 m, so this is DP-16's boss frame again, now showing the cross-section.
   - Fix: add two more minimum terms to `NearPlane`: the distance to the nearest other mech's bounds, and to `Boxes`/`Blockers` (boss parts), times `NearWorldK`. Add tests for both.
2. **The boss lift has no evidence.**
   - Problem: the harness did not reproduce frame 84, and "the mech is visible in every boss frame" is the slice's fun criterion. One EditMode test is not enough for a camera rewrite that broke 5 ship-check tests along the way.
   - Fix: build a repro (dev console: spawn the Juggernaut 6 to 9 m behind the mech in TopDown and Chase, or a `Scenarios/*.json`). Capture before and after, with `bosslift` on and off.

### Minor (fold forward)
- **Orb hue model vs capture:** `HardlightOrbHueTests` models the shown hue at 353.5 ± 10, but the live captures read hue 6 to 9 (`#fb5c3f`, `#ff6049`), outside the model's own band. The model and the grade disagree. The tech-artist should recheck it with a live pixel sample, which is what the plan asked for, and kr0 should judge whether `#fb5c3f` still reads as State red rather than orange.
- **Near-hidden drones:** a drone within 8 m of the lens is hidden but can still be aimed at (the crosshair snaps to something invisible), and its kept tell lamps float alone. Eye check in play.
- **Gaps in WorldDepth:** its 5 rays miss geometry between samples, so a building corner at the side of the frame can be cut by the near plane. Verifier eye check at street corners.
- **Co-op keep-out:** the `HudKeepOut` strip band is centred, but in co-op the strip is shifted +150 px (`CoopWaveShift`). After the merge, read P2's plate rect or `ObjectiveStrip.CentreX`.
- **Sniper arrow:** `PodWatch.EdgeArrow` now pushes every off-screen arrow out of the panels, including P2's sniper-paint arrow, so the arrow and its beam can leave the true bearing near the vitals. Check that the direction still reads.
- **Material leak:** `OrbMaterial(true)` makes a new Material on each `look orbred` flip and leaks the old one (dev only). If `InkVolumeFactory.Lit` is not cached, the inner material leaks too.
- **Screen size at build:** the landmark sets `_HlStripBoxDefault` from `Screen` at build time, so a resize leaves it stale. This goes away with cross-branch fix 1.
- **Not done:**
  - The zone disc fade (`MechLensHide`/`ZoneFieldPass`, unclaimed).
  - The CAMERA marker keep-out (`LiberationZoneView`, held by qa-fixes-1).
  - The night haze/LUT pink lift on saturated reds (change request for its owner).
- **Verifier:** at `--final` on the merged tree, include the `ActorViews` and `ChaseCamera` users (Spectate, ThreatTell, ThrowFeel, TickClimb, TuneData, HudLayout, JuggernautView). Find out why the Voxel2 and `HardlightUndercityHousingViewTests` classes gave "no results".

## Cross-branch

1. **Must-fix (P3, on top of P2): "all zero" means two different things.**
   - P2 writes all zero while the strip is down, meaning "no strip".
   - P3's shaders read all zero as "not set" and fall back to `_HlStripBoxDefault`.
   - After the merge, holograms and screens would dim in an invisible top band whenever the strip is hidden (map open, the boss bar up and the strip under it, between lines).
   - Fix: once P2 lands, remove the default fallback (`HoloStrip`/`ScStrip`, `HudKeepOut.StripDefault`, the landmark's `SetGlobalVector` line), so all zero means no dim.
   - P2 (minor above): zero the global when the HUD is disabled.
2. **Protocol:** P1 takes 114. qa-fixes-1 has not bumped; whichever lands second renumbers.
3. **Docs:** all three edit BOARD.md, `hardlight.md` and `hardlight-tdd.md` in separate places, and the merges are clean.
4. **GDD:** no branch touches `design/gdd.md`, and no build wording has crept in.

## Open questions for kr0 (after this round)
- GDD-D226 and D227: P1's probe shows that relay guards (38%) and the approach trickle (31%) cause op 1 deaths in the first 40 s, and patrols do 0. D226 targets the trickle and patrols, not relay guards. Should the architect revisit D226 with the full-raid probe table (P1 must-fix 1) before you decide?
- "HOLD THE BLOCK · 3 CAMERAS" against GDD-D211's line rule: accept it, or keep the plain line?
- Street holograms (`holostreet`): off by default, as built, or on, as planned?
- The low-armour bark: the drafts need the lore-writer and critic, then your pick, before itch.
