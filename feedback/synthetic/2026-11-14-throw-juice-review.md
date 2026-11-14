# Review: Juggernaut throw juice (branch juice 97b16ee6 on view d6f71163), round 1

Read cold against BOARD.md plan item 5 and the juicer's Feedback map, `hardlight-tdd.md` feel caps, GDD-D111, `art/style/hardlight-ink.md`. No Unity run; code, diff and the 12 captures read. `git diff view..juice` shows view's later BossView/JuggernautRig fixes as reversals only because juice branched earlier: the real diff (`merge-base..juice`) touches no `EnemyViews/*` and nothing under `Sim/` or `Core/`.

## Must-fix
1. **The landing is gated as a whole, so a held beat can be lost.** `LobView.cs` `ThrowFx.Impact`: `gate.Pass(1, Time.unscaledTime, 0.05f)` returns before the shards, rings, flash and the hit-stop. Two lobs bursting within 50 ms of real time (two bosses are not planned, but a throw and a Rocket-like blast frame, or a 20 Hz tick catching two lobs in one frame, are) drop the second impact entirely, including the pilot hit that `HitStopFor` would have held. Gate only the repeated sound or move the gate under the hit-stop block. Add a test with two `LobImpact` events in one tick, the second one the pilot's.
2. **The unlocked reticle and 7 m band read pink in the captures.** `Pale` = (1, 0.42, 0.24) with the sprite shader and the day/night grade lands as salmon/peach (`01-hold-close.png`, `02-ring-unlocked-night-40m.png`): next to crew pink `#ff4f9a` and the pink laser line in the same frame, a colour-blind or distant player cannot tell tell from crew. `hardlight-ink.md`: government tells are red. Use `HlPalette.GovRed` family (orange only if it still reads red at night), and add a test that no ring colour has hue within about 25 degrees of #ff4f9a. The locked red is correct.

## Should-fix
3. **Trauma over the plan's cap.** The `LobImpact` cue adds 0.3 (with falloff) and the hit adds `HitTrauma` 0.3 on top: up to 0.6, past the plan's "<= 0.5 per cue" and close to the slam's 0.7 (`ShakeBudget` only clamps at 1). Drop HitTrauma to 0.2 or make the sum explicit in a test. The 3 frame (0.05 s) hold is under the 0.08 s cap: good.
4. **`[DefaultExecutionOrder(100)]` on the whole `ActorViews`** also moves its `Update` (Render, Capture) after every order-0 script, not only the new `LateUpdate`. It ties with `TripoRig` (also 100; the order between them is undefined, harmless today because TripoRig drives mechs, not drones). Check nothing order-0 in `Update` (HlRunner, HlFeel hold) now reads one-frame-old views, or put `FollowHeld` in a tiny separate component with order 100. `HlFeel.LateUpdate` (order 0) pins a held enemy view; if the boss is ever the held-beat target the palm anchor and the frozen root can part for a frame: `HoldFrame` passes enemy -1, so safe today.
5. **LobView binds by aim point** (`Ax`, `Az` equality). Two lobs with the same aim (a still pilot, a fast second throw, or a Warden follow-up) take the first free view in list order and can swap, jumping the trail. Bind on a per-lob serial, or accept and test the swap does not teleport.
6. **Rings are one flat plane at `Ay + 0.2`** (`ThrowTellView.Tick`). On a ledge or ramp the red ring cuts into the slope; `05-impact-f3/f10.png` shows the 3 m and 7 m impact rings are invisible under the dust, as the juicer admits (they are the only landing information). Raise the impact rings' alpha and width, or draw them on top (queue above the dust) and keep the dust lower.
7. **Reduced effects leaks:** the lock `RedFlare` and the release steam/sparks still fire in full (`Emit` with no `FeelSettings` check); the ring alpha pulse is steady, good. Gate the flare's brightness the way `Flash` is. The trail and tumble are motion, so fine.
8. **Held pose vs F1 view:** with primitives (`tripoOn` false) `HeldAnchor` is null and the drone stays at the sim position (silently). Test that case.
9. **Boot cost not measured.** `HlSynth.BuildAll` now makes six more clips synchronously (LobBoom 1.3 s with `Grains`, others 0.3 to 0.9 s). Appended at the end so earlier clips are bit-identical (one sequential seed): good. Record `bootToTitleS` in preflight against the 15 s max.

## Nits
- `01-hold-side-30m.png` and `-40m.png` do not show the held drone at a readable size (30 m shows only mechs); the claim "reads from the 30 m side" is not backed by that capture. `01-hold-close.png` does.
- Hit-stop and the audio sting are sound: the hit-stop is decided from the tick's `MechHit` payload for `LocalIdx` only (A and exact X, Y, Z match), calls `HitStop(seconds, -1)` (view only: camera hold and the local Breaker disabled, `Raid` keeps stepping), so each co-op machine holds only its own pilot and none stalls the sim; `StingClock` is a pure function of `Raid.Tick` and `ActivatedAt` (no clock, no `NightBlend`).
- `ThrowTellView.Tick` and `FollowHeld`: no per-frame allocation seen (List struct enumerators, reused arrays, no `new Material` per lob; mesh and materials built once and destroyed in `OnDestroy`). Trail `Clear` on release; `ThrowFx.Clear` on raid change.
- Camera push is 0.5 m toward the arc midpoint, none past 80 m, half in reduced: small, not nauseating.
- `Sfx` ids appended at the end of the enum: correct. Line widths scale 1 to 2.2 with distance (`DistanceScale`): reads at 40 m in the captures.
- Edits outside the plan's claim list: `HlFeel.cs` is the plan's "FeelLayer" (fine); `HlSynth.cs` and the `hardlight-tdd.md` row are not listed, both needed. `Sim/` hash unchanged per the note (not re-run here).

## Merge notes
- Plan merge order is S-a, S, K, L, V, juice after V. `BossView.HeldWorld` exists on view, not on juice: switch `ThrowFeel.HandWorld` to `b.HeldWorld` (and keep a null check on `HeldAnchor` for the F1 path). Take view's `BossView.cs`, `JuggernautRig.cs`, `HardlightJuggernautViewTests.cs`; juice must not carry its older copies (the diff against view shows them reversed; a three-way merge from d6f71163 is clean).
- `BOARD.md` conflicts: add the juice note under the view note, do not replace it.

## Verdict
Changes requested (round 1 of 3). Must-fix 1 and 2, then should-fix 3, 4 and 6; the rest can ride with the merge. The hit-stop design is correct and local; no determinism risk found.

---

# Round 2 (juice e1c3f25e, diff `97b16ee6..juice`)

Read the diff, `HardlightThrowFeelTests`, the merged view round 2 (HeldWorld), and captures `01-hold-close`, `01-hold-side-30m`, `02-ring-unlocked-day-40m`, `05-impact-f3`, `05-impact-f10` plus the gait anchor sheets. No `Sim/` or `Core/` change; views read `raid.Enemies`, `raid.Lobs`, `raid.FloorAt` (all sim state, no clock beyond the existing `Time.unscaledTime` local gate). Unity not run.

## Round 1 items
- **Must-fix 1 (landing gate): closed.** `Land` has no gate; only the cue's 50 ms `Gap` gates the repeated boom. Test: two `LobImpact` in one tick, both land (2 landings, 4 waves), the pilot's hold survives.
- **Must-fix 2 (pink rings): closed in code, thin in the capture.** `UnlockedRed = GovFlash ff3c1e` (hue about 8), `LockedRed (1, .28, .24)` (about 3.5): gaps to 335 are 33 and 28.5 degrees, tested at 1, 0.85, 0.5 brightness plus `IsGovernmentRed`. In `02-ring-unlocked-day-40m` the rings read red-salmon, no longer the laser's pink, but thin and low saturation after blending over the grey ground; next to the hot-pink laser they are tellable, not bold. Unlocked and locked now differ by width and alpha only (hue test only for hue): fine, but the unlocked ring at 40 m should be a touch thicker or brighter.
- **3 (trauma): closed.** `HitTrauma` 0.2, `MaxTrauma` 0.5, test sums cue plus hit.
- **4 (execution order): closed.** `ActorViews` loses the attribute; `HeldFollow` (order 100, own component, added once by `Init`, test) calls `FollowHeld` in LateUpdate.
- **5 (lob binding): closed.** Nearest lob of the same boss within 12 m; the test makes two lobs with one aim, lands the first, and checks the survivor kept its age and position.
- **6 (rings): partly.** Rings now follow the ground (12 samples of `FloorAt` on the outer ring, interpolated to 48 points, scaled by radius; resampled only when the aim moves 0.5 m; no per-frame allocation, wave buffers are pooled) and the impact waves are queue 3500. `05-impact-f3` shows no ring at all (dust and flash only); `05-impact-f10` shows the pale ring ring around the dust. So the landing's size is legible only after about 10 frames. Inner rings (3 m) use the outer ring's samples scaled, an approximation on a ledge between 3 and 7 m: acceptable.
- **7 (reduced effects): partly.** The lock flare is gated. The impact's `RedFlare` and the `Kill` shards (line about 448) still emit in full, and the test checks `Count()` arithmetic, not the emitters. Gate the impact `RedFlare` with `FeelSettings.Reduced`.
- **8 (F1 primitive): closed** by a test (no anchor, no exception, drone stays at its sim position).
- **9 (boot cost): handled by design.** Six clips are lazy (`IsLazy: s >= Sfx.GrabServo`, ids still at the end), built one a frame in `HlAudio.Update` after `Init`, or at once in `ClipFor` if needed earlier, each from its own seed (`0x7A5C0DE0 ^ id x golden`), so build order cannot change a sound (test builds `LobBoom` twice and compares). Risks: (a) one clip a frame is still a hitch of the clip's build time (`LobBoom` is 1.3 s of grains) in the first 6 frames after Init, which is during title or boot, not a raid, so fine if Init is at boot; confirm `bootToTitleS` anyway (the test only logs ms, asserts nothing). (b) A first use before its turn builds synchronously in the audio call: a one-off hitch if the first throw happens within 6 frames of boot, which cannot happen. (c) `BuildLazy` saves and restores the shared static `seed`; main thread only, fine. (d) Clip bank overrides still win.
- **Nit (30 m hold capture): not closed.** `01-hold-side-30m.png` shows the player's mech in the foreground and no readable held drone from 30 m; the claim "reads from the 30 m side" has no capture. `01-hold-close` does show it, at the palm, big, beside the head, in front of the shield plate.

## New problems
1. **ZTest Always on the impact waves draws through walls and the boss.** `waveMat.SetInt("unity_GUIZTestMode", Always)` (Sprites/Default reads it): the two rings (ink and cream, 7 m) paint over a building, the boss or the pilot's own mech for 0.45 s and show a landing that is behind cover. It is view-only and local, so no determinism issue, but it violates the ink look's depth reading and fights the 6 px ActorLayer exemption. The queue 3500 already fixes the dust order if the dust does not write depth; drop `Always` (or use `LessEqual` with a small depth offset) and re-capture `05-impact-f3` to show the ring.
2. **Held drone drawn 1.9x** (`HeldScaleAt`, eased with `HeldBlend`): identical on both machines (pure in grip age from `EState` and `T`; `EnemyView` resets scale on release and on pool reset, tested). In `01-hold-close` it reads and does not clip the head; it overlaps the shoulder and shield plate a little (rotors behind the plate), acceptable. Cost: a 5.7 m drone with a 3 m collision radius, so a shot that grazes the visible drone misses and a shot through the gap hits. Is the held drone targetable? If yes, say so in the TDD row; if not, ignore.
3. **Aim for the juicer-side `Sim/`-free promise:** `raid.FloorAt` is called from a view (12 per resample). It is read-only today; add one line to the `hardlight-tdd.md` row that views may call it only as a pure read.
4. `TheUnlockedAndLockedRingColours...` has one vacuous assert (`|| k < 0.6f`); the real checks are the hue ones. Tidy.

## Merge notes
HeldWorld is merged (b52a27d6); `ThrowFeel.HandWorld` should use it (not re-verified line by line). Take view's rig files unchanged.

## Verdict
**Approved to merge (round 2 of 3), with one should-fix first:** new problem 1 (ZTest Always) and the impact `RedFlare` under reduced effects; re-capture `05-impact-f3` and a 30 m hold shot on the next pass. Must-fix 1 and 2 are closed; no determinism risk found, hit-stop stays local.
