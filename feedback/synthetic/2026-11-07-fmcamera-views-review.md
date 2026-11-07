# FmCamera view cycling review (commit 74f3c24), round 1 of 3

Scope: `unity/Assets/FrameMech/Runtime/{FmCamera,FmGuns,FmHud,FmPilot}.cs`, `unity/Assets/ProtofactorMech/Runtime/{PfGuns,PfHud,PfPilot}.cs`, `CONTROLS.md`, the `BOARD.md` row. Read only: nothing compiled, nothing played, no code edited. Line numbers are at 74f3c24.

No game rules are involved, so there is no GDD or reference-sim comparison. No plan on `BOARD.md` (small change); checked against kr0's brief. FrameMech has no prototype spec or TDD (`design/prototypes/README.md:9`), so none went stale. Nothing under `Sim/` changed; no determinism risk.

## Verdict

No blockers and no compile errors found by reading. Chase is unchanged until T. Protofactor keeps working. Two brief items are not met yet: Isometric zoom (finding 2) and possibly all wheel zoom (finding 3). Isometric is also likely to look wrong in the default look (finding 1). Send findings 1 to 6 back to the implementer.

## Findings, worst first

1. MAJOR (from shader maths, not seen on screen) - Isometric breaks the ink look, which is the look both scenes start in (`Set(0)`, `FmLooks.cs:62`, `FmLookTable.cs:14`). `FmCamera.cs:94`, `Hardlight/Shaders/HlInkOutline.shader:46`, `Hardlight/Shaders/HlInkJfa.shader:37-39`
   Both shaders call `LinearEyeDepth(raw, _ZBufferParams)`, which is perspective-only. There is no `unity_OrthoParams` branch. With near 0.3, far 900 and reversed Z, an ortho depth of 45 m reads 0.316 and 70 m reads 0.325, so every "eye depth" lands near 0.3. Effects:
   - `DepthEdgeNear` needs `dz` above 0.06. A 25 m drop gives 0.019, so world silhouette lines disappear unless the jump is about 75 m or more, or against sky.
   - `cd` near 0.3 turns off the distance taper and the crease fade at `HlInkOutline.shader:120,127`, so creases stay full strength everywhere.
   - The JFA occlusion test `clip(sceneEye + 0.3 + 0.01 * fragEye - fragEye)` can never fail, so the heavy actor line draws through blocks.
   - The sky branch (`:201-202`) builds a direction from the camera position, which means nothing in ortho.
   Do: capture Isometric on look 1 first. If confirmed, either branch those depth reads on `unity_OrthoParams.w` (Hardlight shader, shared: tech-artist, claim the files, keep Hardlight's output identical in perspective), or ask kr0 whether a long-lens perspective view (about 10 degrees FOV) is acceptable, which needs no shader change.

2. MAJOR - Wheel zoom in Isometric cuts away the floor. `FmCamera.cs:107,167`
   `IsoBack` stays 45 while `IsoSize` runs to 120. Camera height is 3.5 + 45 x sin 35.26 = 29.5 m, and the frustum's lower edge starts 0.8165 x `IsoSize` below that. Past `IsoSize` of about 36 the bottom of the frustum starts under the floor (top at y = 0, `FmSceneBuilder.cs:40`), so the near plane removes it. At 120 about 35% of the screen is bare background. This fails "wheel zoom does something sensible".
   Do: at `:167` use `dist = IsoSize * 1.5f` and drop `IsoBack`. The lower edge then always stays above the floor, and the default drops to 39 m, which also helps finding 7.

3. MAJOR (needs a check) - The wheel may do almost nothing in every view. `FmCamera.cs:136`
   The new zoom steps inherit `scroll.y * 0.02`, which assumes 120 per notch. As far as I recall, Input System 1.20 on Unity 6 defaults to uniform scroll of about 1 per notch. I could not confirm that: the worktree has no `Library`, and I stayed out of the main checkout. At 1 per notch a step is 0.02 m. Nothing in the repo proves the scale, and every other wheel reader here uses only the sign (`ShowroomCamera.cs:40`, `ViewerCamera.cs:32`, `HlInput.cs:60`, `MetroCamera.cs:36`).
   Do: verifier logs one notch. If it is about 1, go by notches in `Zoom`: `Mathf.Sign(wheel)` when `Mathf.Abs(wheel) > 0.01f`, with a step per view. The Chase step would change too, so tell kr0; it is a fix to a dead wheel, not a regression.

4. MEDIUM (fun risk) - Fixed-view aim reverses when the aim points down the screen. `FmCamera.cs:134`, `:34`
   The mouse drives polar Yaw and Pitch. In Top with the aim south, Yaw up moves the marker west, so mouse right sends it left, and mouse up (Pitch down, farther out) sends it down. Iso is the same; Side squashes the marker into a thin band near the floor. Range is also uneven: 80 m at 5 degrees, 66 m at 6 degrees, 7 m at 45 degrees. The brief asks for usable aim.
   Do: game-feel to judge in play. Better fix: keep the aim as a ground offset moved in screen axes, and derive `Yaw` and `Pitch` from it, so `AimRay`, `Face` and the reticle stay as they are.

5. MEDIUM - Fixed aim can land under the mech and fire backwards. `FmCamera.cs:134`, `FmGuns.cs:121`, `PfGuns.cs:141`
   Pitch still reaches 70, so a ground shot lands 7 / tan 70 = 2.5 m out. That is inside Protofactor's 3.4 m capsule radius and behind its muzzles, so `Launch` aims the shot back through the hull and the tracer folds back.
   Do: cap Pitch at about 35 in fixed views (10 m). Finding 4's fix would replace this with a minimum radius.

6. MEDIUM - Flight does not go by the screen in fixed views. `FmPilot.cs:224`, `:231`
   `Steer` rotates the keys, then `want` scales forward by `FlySpeed` 45 and sideways by `Strafe` 22 along the aim. With the aim 90 degrees off, W gives 22 m/s instead of 45. At 45 degrees off, W drifts 19 degrees from screen-up. Ground movement is correct.
   Do: when `View.Fixed`, build `want` from `Dir(input) * FlySpeed` plus lift. Add a HUD note too: the Fly panel row "Forward / back, where you look" (`FmHud.cs:29`) is untrue there.

7. LOW - Sun shadows thin out or vanish at fixed-view range. `Assets/Settings/PC_RPAsset.asset:57`
   URP shadow distance is 50 m (confirm this asset is the active one). The floor under the mech is about 51 m from the Iso camera, 46 m from Top, and past 50 when Side or Top zoom out. Finding 2's fix cures Iso at default zoom. Leave the rest unless kr0 minds; do not raise it for the whole project.

8. LOW - Dodge depends on aim in fixed views. `FmPilot.cs:267,271`
   With the aim along A/D, Shift + A gives `input.x` near 0, so no dodge. At 45 degrees it fires, but along the aim's sideways axis, not the screen's. The clips only go left and right, so this may be fine; note it in `FmHud.cs:34` or accept it.

9. LOW - Pitch is left raised after a full cycle. `FmCamera.cs:96`
   Entering a fixed view lifts Pitch to at least 5 and it stays there, so a Chase view tilted up comes back at +5. It is after T, so within the brief, but it pops. Do: keep a separate aim pitch for fixed views (falls out of finding 4).

10. LOW (fun risk) - Side pops on any collider. `FmCamera.cs:176-178`
    The unsmoothed SphereCast runs along a 34 m line, so crates, target mechs and blocks between mech and camera snap it in and out, and a target dying releases it. Do: look at it in play; if it jars, skip the cast for Side as Iso does.

11. LOW - The `BOARD.md` FrameMech row lists T under "Built and running in Unity", but this code has not compiled. Verifier: correct it or confirm it.

12. MISSING TESTS - None added. This matches the showcase scenes (`BOARD.md`: no tests) and no test assembly covers FrameMech, so it is not a blocker. The verifier should script this in Play, in both scenes: T six times from each mode, with a look at Cockpit with G pressed, then back to Chase checking `orthographic` false, FOV restored and every hull renderer shown.

## Checked and clean

- Compile, by reading: `GetComponentsInChildren(true, hull)` infers `Renderer`; `rot`, `pivot` and `dist` are assigned on every switch path; `out var hit` is assigned where read; `Fixed` does not clash with `fixed`; no `Random` ambiguity (no `using System` in `FmCamera.cs`); `PfHud` needs no `using FrameMech` because it uses `var`. `FmView` and `tKey` are not used elsewhere in either scene. New serialized floats take their initializers in the existing scenes.
- Chase: same rot, pivot, cast and zoom. `Steer` returns the keys; `Dead` and `Mathf.Sign` act the same on inputs of -1, 0, 1; `FlyPitch` is `Pitch - 10`; `Reticle()` gives the old centre; `HideHull` returns early on null. HUD only: new bar field and `PanelWidth` 500 to 560 (check the footer fits).
- Steer maths: `R(Yaw) * R(FixedYaw - Yaw) = R(FixedYaw)`, in `FmPilot` via `Dir` and in `PfPilot` via mech yaw. W is screen-up in Top and Iso, into the screen in Side. Protofactor's 4.06 / 3.8 skew is negligible.
- Cycling state: ortho and FOV restore in `Cycle`; hull restores on leaving Cockpit, including inactive parts; a variant swap in Cockpit is caught (the deferred `Destroy` leaves the new body as last child); Protofactor's missile copy clears the flag; both Animators are `AlwaysAnimate`, so a hidden hull keeps animating.
- Swing: a T press mid-swing runs out harmlessly and mech hold still ends; a skipped swing leaves Yaw right for returning to Chase; Cockpit looks along the hull until the mouse is free.
- Scope: Protofactor HUD and `CONTROLS.md` are justified by the shared camera. No scope creep.
