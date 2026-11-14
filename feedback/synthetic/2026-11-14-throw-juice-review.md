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
