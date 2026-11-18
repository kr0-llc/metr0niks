# Reviewer: Hardlight UI S4 leftovers (verifier pass 2 N1-N8, kr0's 11-17 brand and wording), round 1

Date: 2026-11-18. Branch `ui-redesign`, diff b929ab73..2a74710e: c19d0f0c (N1, N4), a1a6ed24 (N2, N6, N7, N8), d83542b4 (slashed zero, BANKED, KREW GARAGE, ink-black MECH DESTROYED), 1a0c7c5d (tests), 2a74710e (BOARD, spec, TDD).
Read against: `art/hardlight/playtest/2026-11-16-ui-s4/README.md` pass 2 (N1-N11, pass2-10 and pass2-02), the implementer's BOARD note at the end of the S4 section, `design/prototypes/hardlight.md` (District look, Menus), `hardlight-tdd.md`, `art/bible.md`, `art/style/hardlight-ink.md`, CLAUDE.md Brand.
Not run in Unity. I traced the menu camera through `HlGame.CameraFor`, `HlCameraFx`, `HlRunner` and `ChaseCamera`, and the night sky from `HlLook.Night` to `HlInkOutline.shader`.

**Verdict: changes requested.** Views only: `git diff --stat` on `Sim`, `Metr0niks.Core`, `Core` and `Net` is empty. No OnGUI or TMP was added. The UPLINK READY 6 s auto-extract and the extract input are untouched. The wording changes, Shotgun bores, pods-lost hide and the dev-console guard are sound. Two must-fix items: N1 is not fixed, and N2 will most likely still read black on screen.

## Must fix

**M1. N1: the fix guards a path that cannot cause what pass2-10 shows.**
- Before this diff, `HlGame.Update` already posed the garage camera every frame from the garage's own numbers (`CameraFor`, HlGame.cs:422-437). `GarageStage.FrontPose` is the same maths moved into a function. The chase camera stands down while `CameraFree` is set (HlRunner.cs:295). Nothing in the garage path reads `Chase.Pitch`.
- The only raid lens state that reached a menu camera was an `HlCameraFx` hold. That lasts the hit-stop length plus a 0.03 s ease (`HoldEaseOut`), and it counts down on unscaled time in `HlCameraFx.Update`, which keeps running in menus. So it could tilt at most the first fraction of a second, not a whole garage visit. The guard is harmless and can stay, but it does not explain or fix N1. The BOARD note's "closes every path a raid lens could reach the garage" overstates it.
- pass2-10 shows the day sky with its cumulus over the whole frame and no geometry at all. One more candidate besides a real pitch: `HlInkOutline` paints sky wherever the depth reads as far (shader lines 112-114, 190-222). A stale or empty depth target after the raid would give exactly this frame with the camera posed correctly.
- Fix: keep N1 open. Add a dev readout (a `cam` print in the console, or one log line on garage entry): Phase, `cam.enabled`, position and forward, FOV, `CamNudge`, `Camera.allCamerasCount`. Then the verifier repeats the pass-2 setup (autopilot plus dev input, then extract) until it reproduces. If the pose is right while the frame is all sky, the cause is in the ink pass, not the camera.
- Tests: `GarageCamera_LooksAtTheBay_NeverTheSky` would also have passed before the fix. `MenuCamera_TakesNoRaidLensHold` uses a 5 s hold that the game never makes. Keep both as guards, but neither one pins N1.

**M2. N2: the new night values will still render near-black at the zenith.**
- `InkLook` takes the sky colours linear (`ink.skyTop = v.SkyTop.linear`, HlLook.cs:156), and the frame shows them about as linear values. Check against the old numbers: `0.05,0.06,0.16` converted to linear gives a luma of about 1.7/255. The verifier measured 1.5 at the zenith. Displayed as sRGB, the same colour would be about 16/255.
- The new top, `0.16,0.16,0.33`, works out to about 7.6/255 on screen by the same sum. That is still a dead screen, not "an indigo wash". The test checks `Color.grayscale` of the sRGB constants against 0.15, so it measures the wrong space and passes either way.
- Fix: set the night top so the rendered value reads as muted indigo. The working night wash is `#5a5f8a` (`hardlight-ink.md`), and the bible's `#0e1118` is for shadow, not sky. Aim for roughly 35 to 50/255 rendered at the zenith, and keep the horizon lighter.
- Tests: put the floor on `SkyTop.linear` (or on `HlNeonMath.InkGrade`-style twin output). The verifier records the mean luma at the zenith at night in a capture.
- Spec: `hardlight.md` line 12 still says sky `0.05,0.06,0.16` and "sky 13". Update both now (the second becomes "to recapture"), so the spec does not hold a false claim.

## Should fix

- **S1. N7: the breather strip now waits for any toast, not only WAVE n CLEARED.** `HlHud.ToastUp` is true for 2.2 s after every `Toast()`: dash or jets cooling, Overheated, power cast, Need Bandwidth, the crate and Elite lines (HlHud.cs:431-454). These come every few seconds in a fight, so during a breather the WAVE n IN s strip will flicker off and on, and the next-wave info will rarely be readable. Fix: wait only on the wave-cleared toast (expose `ClearedToastUp`, or have the strip start once that toast ends and then stay). Test: a "Dash cooling" toast during the breather keeps the strip up.
- **S2. N8: the garage detail column has no slack left.**
  - The line box ends at y 54 and the chips start at 54.
  - The chips end at 30 and bar 0 starts at 29.
  - Bar 2 ends at -59 and the action button starts at -62.
  - The error line ends at -145, the shelf's bottom edge (SH/2).
  - The test checks only the line against the shelf top and the chips. Fix: add a test that every child of the detail column sits inside the panel and nothing overlaps (the longest error, the Bunker-buster line, UPGRADE and REPAIR shown). The verifier captures it at 1920 x 1080, 1920 x 1200 and 21:9.
- **S3. SlashedZero robustness.**
  - The bars hide only when the mesh rebuilds. Turning off `Text.enabled` or the component leaves the two child bars on screen with no 0 under them. Fix: hide the bars in `OnDisable`, and check `graphic.enabled` in `LateUpdate`.
  - `Place` runs in the next `LateUpdate`, so on first show and on every text change the slash is one frame late (missing or in the old place). This is harmless on CanvasGroup fades. Fine to keep, but note it.
  - `IsPink` takes every quad whose vertex colour is pink. If a future styled Text has a pink base colour, or a second pink run (`Brand.PinkTag` is used for NEW and prices), every pink glyph gets a slash. Fix: slash only the quad of the '0' inside `PinkZero` (map the quad index to the character index with the tags skipped), or assert in `Style` that the base colour is not pink and the text has one pink run.
  - What holds up: no per-frame allocation (a static stream, reused lists, the work runs only when dirty). Layout follows the scaling and resolution, because the bars are in Text-local units on the pivot. Best-fit is not used. No pooled Text is styled.
- **S4. The slash tests can go blind.**
  - `SlashedZero_SitsOnThePinkZero` returns Inconclusive when batch mode builds no mesh, so CI may never check where the slash sits. Fix: drive it without a canvas pass (`Rebuild(CanvasUpdate.PreRender)` on the Text, or call `ModifyMesh` on a `VertexHelper` filled from `cachedTextGenerator`).
  - `GarageWallSign_CarriesTheSlash` checks only that the slash is inside the bounds and left of centre. The TextMesh box comes from glyph metrics scaled to the mesh bounds with mixed `<size>` runs and BoldAndItalic. It needs one capture of the REFIT BAY sign and the KR0 tag.
- **S5. N4: the guard test misses the case that matters.** The dev-console test covers only "keys up when it closes". Add "Enter held as the console closes, the guard stays until `SubmitQuiet`" with `InputTestFixture`.

## Checked and fine

- **The menu camera guard blocks no menu feel.** The receipt and MECH DESTROYED slams and shakes are UI pixel offsets (`UiMotion.Shake`, UiFeel.cs:399, 432), and no Ui or Garage code calls `HlCameraFx`. The raid's 1.6 s end beat runs in `Phase.Raid` with `CameraFree` off, so the death and extract holds and the shake still play. Trauma a co-op raid adds under the report is dropped by the next raid's `Clear`. No per-frame cost beyond one delegate call.
- **The dev-console guard is never left on.** `EndGuard` runs on `OnDisable`. A phase change while the console is open restarts the guard. Closing the console lifts it by the `SubmitQuiet` rule. `DevHost.OnDisable` clears only its own delegate. A solo raid is held while the console is open, so its Enter cannot extract.
- **N6** hides the line on the pause screen and Netsight too (the same `shown`). Its timer keeps running, which is right. The Shotgun's bore material is cached (`InkVolumeFactory.Lit`).
- **Words:** BANKED stamp at 300 px wide, KREW GARAGE, MECH DESTROYED in ink black (`DestroyedInk`), matching kr0's 11-17 calls. State red is untouched elsewhere and no pink stands in for it. The TDD and spec are updated for these.

## Low

- The IMGUI dev console keeps an unslashed pink 0. The rule is "wherever the name is styled". Dev only, so add an Open question for kr0 rather than a fix.
- `HlLook.LateUpdate` keeps aiming the see-through cone at the raid mech while a menu is up (HlLook.cs:422). From the garage the cone is under 1 m wide, so it is not the N1 cause, but it can punch a small stipple hole in the bay. Skip it when `CameraFree` is set.
