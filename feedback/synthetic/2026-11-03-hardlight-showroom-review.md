# Review: Hardlight Showroom (lab d502bcd on origin/main 105b28c)

Reviewer read the diff cold. Method: read `ShowroomApp.cs`, `LabUi.cs`, `ShowroomCamera.cs`, `ShowroomCatalogue.cs`, `LabAnim.cs`, `LabScenes.cs`, the `LabPanel.cs` changes and both test files line by line as the IMGUI renderer, then viewed `art/hardlight/showroom-0-view.png` and `showroom-2-view.png`. I ran the EditMode `Hardlight.LabTests` filter in batchmode: 37 of 37 passed. I did not run PlayMode, and nothing here has rendered the panel, so every layout number below is arithmetic, not an observation. Text widths assume about 6.5 to 7 units per character at the 14-unit font.

Untouched check: the diff has no files under `Sim/`, `Runtime/`, `Core/`, `Net/` or `unity/Assets/Metr0niks`. Changes are limited to `Hardlight/Lab`, `Hardlight/Tests/Lab`, one scene, `INDEX.md`, `feedback/human/lab/README.md` and three PNGs. The `Hardlight.Lab.asmdef` change adds only the URP references. The unit math: `LabUi.Scale(h) = max(18, round(0.02h)) / 14`, and the layout width in units is `w / Scale`.

| Resolution | Font px | Scale | Layout width x height (units) |
| --- | --- | --- | --- |
| 1280x720 | 18 | 1.29 | 995 x 560 |
| 1920x1080 | 22 | 1.57 | 1222 x 687 |
| 2560x1080 | 22 | 1.57 | 1629 x 687 |
| 3440x1440 | 29 | 2.07 | 1661 x 696 |

## Does it deliver

Partly. The scene is stripped (flat disc, grid, pedestal, scale pole, dark dome; no `HlRunner`, district, raid or enemies). There is an orbit camera, a 4 + N asset list and a per-rig clip list, so the structure matches kr0's ask. The reading experience is the weak part, and that was the complaint. The panel never shows the asset list and the animation list together. The note box and the shortcut bar clip at small sizes. A click on an asset row very likely throws an IMGUI exception. The Breaker's start view is not shown to be a front 3/4. The "readable" claim is backed only by a font-size formula test that cannot fail.

## Findings, newest problem first

### 1. Clicking an asset row probably throws an IMGUI layout exception (ShowroomApp.cs 356-368, 193-216)
`DrawPanel` calls `Select(i)` inside the `MouseUp` pass. `Select` swaps `Selected`, `Stats`, `Native` and `Anim.Clips` mid-pass. Later in the same pass `DrawPanel` then branches on `e.Animated`, `Stats.Ok` and `Native.Ok`, and loops over `Anim.Clips.Length`. The control count therefore differs from the one the Layout pass measured. Going static mesh to animated asset, or a short clip list to a longer one, requests more controls than Layout saw. That gives the usual `ArgumentException: Getting control N's position in a group with only N controls when doing mouseUp`. The same pattern applies to `SelectClip`'s `ClipTime = 0`, which is harmless, and to `SetTripo`, which changes `Stats` but rarely `Stats.Ok`.
What to do: record the request (`pendingSelect = i`) and apply it in `Update`, or only after `Event.current.type == EventType.Used`. Add a PlayMode test that calls `OnGUI` in a real window. No batch run has ever done this.

### 2. The Breaker is not shown to start on its front 3/4 (ShowroomApp.cs 203, ShowroomCamera.cs 12, LabAnim.cs 104/147, Breaker.cs 153-181)
- The committed `showroom-0-view.png` (Walk clip, auto-rotate off) shows the two back pods and the shoulder housings. It does not show a face or cockpit. By eye it reads as a back or side view.
- The code gets the facing from a magic `Anim.Turn = 180f`, set after `Spawn` and not derived from the rig's real forward. The camera starts at `Yaw = 35`, which puts it on the -Z side, so 180 should be correct in the sandbox's convention.
- The likely cause is that the Breaker is not settled. `Spawn` leaves `LegYaw` and `torsoYawWorld` at 0. `Tick(0f)` does not snap them. The legs turn at 260 degrees a second and the torso smooths over 0.12 s, so every `Select` shows a visible turn-around. The capture test waits 20 frames, which in a fast batch run is only a fraction of a second, so the shot may have caught the turn.
- A real-time user also sees the turn on every asset pick.
What to do:
- Snap the rig to the facing on Select, either by a `Teleport` or `Snap` call on `Breaker` or by running a few `Tick` steps with a large `dt`.
- Derive the start yaw from the mech's forward, for example `Cam.Yaw = Anim.Root.eulerAngles.y + 180 - 35`.
- Add a test that, after N seconds of simulated time, asserts that the dot product of the torso forward and the camera direction is above about 0.7.
- Re-capture the shot after the rig settles, and capture at the real 1920x1080 with the panel.

### 3. The panel cannot show assets and animations together (ShowroomApp.cs 355-368)
- There are 17 or more rows at 32 units each, about 550 units, before the ANIMATIONS heading. The usable panel height is 530 to 660 units at every resolution (560 at 720p, 687 at 1080p, 696 at 1440p, minus the 30-unit bar). The clip list, play controls and sliders are always below the fold.
- To change a clip with the mouse, kr0 has to scroll past all the meshes, and the controls are off screen while the model is on screen.
- The scroll view itself is present and correct (`BeginScrollView`), and the wheel scrolls it because the camera is blocked over the panel. The panel is a scroll column only, with no split.
What to do:
- Put the animation block first, or pin it above the asset list.
- Fold the 13 static meshes into one group ("Parts", a dropdown or a two-column grid).
- Keep Up/Down and Left/Right keys as they are.

### 4. Shortcut bar and note box clip on small windows (ShowroomApp.cs 343, 345)
- The bar label is one line (`wordWrap = false`) of about 172 characters, which is roughly 1150 to 1250 units. The 720p layout is 995 units wide and the 768p layout is 1062 units, so "F2 note / F12 shot / F10 sandbox" is cut off. At 1920x1080 the 1222-unit layout is borderline. It fits only at 2560x1080 and 3440x1440. The key hints are the least visible exactly where the window is smallest.
- The note box x is `max(PanelW + 10, w/2 - 320)` and the box is 640 wide. At 1280x720 that is 410 + 640 = 1050 units against a 995-unit layout, so the right 55 units, including the end of the Cancel button, are off screen. At 1366x768 it just fits.
- `TheUiFontIsAtLeast18PixelsAndTheColumnFitsEveryAspect` checks only that the left panel is at most 45% of the width. It does not measure the bar or the note box.
What to do: wrap the bar to two lines or shorten it; clamp the note rect to `w - 640 - 10`; assert both rects against every resolution in a test.

### 5. Dragging a panel slider past the panel edge orbits the camera (ShowroomApp.cs 244-249, ShowroomCamera.cs 34-37)
`PointerOverUi` is recomputed from the pointer position every frame. A drag that starts on the Time, Speed or Turn slider and moves right of x = 400 units makes `overUi` false while the left button is still down, and `ShowroomCamera` starts yawing. The reverse also happens: a camera drag that crosses into the panel stops mid-drag.
What to do: latch UI ownership on mouse-down (a `dragOwner` flag set when a button goes down, cleared on release) and use that instead of the live position. Also count the FullHelp overlay (520x340 at the top left) and the scale labels as UI, or let drags start only on empty viewport.

### 6. Held poses lie: frame step, scrub and Turn do not behave as labelled (LabAnim.cs 134-156, Breaker.cs 160)
- The Breaker's gait phase integrates real `dt` in its own `LateUpdate` (`phase += speed / StrideLength * PI * dt`). `Step(1)` or a scrub only lets the rig run one render frame, about 16 ms. It does not advance 1/30 s, and scrubbing backward does not go backward. Only time-driven clips (Heavy charge/strike, the enemy `Flash`) are real functions of `ClipTime`. The panel still prints "Time 0.50 / 2 s", which implies a pose-at-time.
- Moving the Turn slider while held does nothing visible, because `changed` is derived from `ClipTime` only (the Breaker is disabled and the enemy `Render` is skipped).
- With Loop off, a finished clip sets `Playing = false`. Pressing Space or Play sets `Playing = true`, and the next `Tick` sees `ClipTime >= Length` and stops again, so the clip cannot be replayed until a new clip or scrub.
- `Select` resets the clip to 0 and Turn to 180 but keeps Speed and Loop. `SelectClip` always resumes play, even if the user had paused.
What to do: say honestly in the panel that Breaker locomotion is a live gait (or make the poses stateless by evaluating `LegPose` at `ClipTime`); mark `changed` when `Turn` changes; on Play at the end, restart at 0.

### 7. The scale labels draw over the panel (ShowroomApp.cs 341, 439-447)
`DrawScaleLabels` runs after `DrawPanel`, so with auto-rotate the pole passes behind the left 400-unit column and its "1 m / 2 m / 4 m / 8 m" labels float on top of the panel text. They are also not occluded by the mech.
What to do: draw them before the panel, or skip labels whose x is inside the panel.

### 8. Framing ignores the panel, and the view is not tested at real size (ShowroomApp.cs 218-223)
`Frame` centres the asset in the whole window. The panel covers 40% of the width at 720p, 33% at 1080p and 29% at 3440x1440, and the diagonal-based distance makes the asset fill most of the height, so at 1280x720 the left of the mech sits under the panel. The three committed PNGs are camera-only renders at 1920x1080 and show no UI.
What to do: shift the view target (or use `Camera.lensShift`/`rect`) to centre on the free area, and add a UI-included capture to the review.

### 9. Test claims that do not prove what they say
- `TheUiFontIsAtLeast18PixelsAt1080p` (PlayMode): its first assertion is `Base * Scale(1080) >= 18`, pure arithmetic. The skin checks run only `if (app.OnGuiCalls > 0)`. Otherwise it passes with a `Debug.Log`. In batch it has never executed the skin branch. It cannot fail on a bad skin.
- `TheUiFontIsAtLeast18PixelsAndTheColumnFitsEveryAspect` (EditMode): the font check is the same arithmetic, and the column check is the 45% rule above. Neither tests clipping, scrolling or overflow.
- `TheShowroomSceneHoldsNoRunner` reads YAML text. It proves "no HlRunner" only because the class name happens to appear in `m_EditorClassIdentifier`. The GUID is what binds the script.
- `TheShowroomLoadsWithNoRunnerNoRaidAndNoEnemies`: only `HlRunner`, `EnemyView` and `Camera.main` are checked. Nothing checks for a Raid object, district or other raid objects. The EnemyView expectation is convoluted but correct for entry 0.
- `EveryEntryHasA...` proves the source files exist and the meshes measure, not that the game "really uses" them. `SourceExists` is a file check, and the catalogue is the enum plus four hard-coded entries.
- `F10GoesToTheSandboxAndBackToTheShowroom` calls `OpenSandbox()` and `LabScenes.Load` directly. It never presses F10. It also misses that `LabScenes.Load` works in the Editor only through `LoadSceneInPlayMode`, while a player build needs the scenes in Build Settings (the code says so).
- The PlayMode suite was not run in this review (EditMode only). The implementer's PlayMode result has not been checked by me.
What to do: add a test that runs `OnGUI` under a real window, or at least asserts all `LabUi` rects against the four sizes. Make the OnGuiCalls = 0 branch fail or be ignored visibly.

### 10. Font scaling by `GUI.matrix` (LabUi.cs 72-79)
`Begin` scales the whole GUI by `k = FontPx/14` through `GUI.matrix` and keeps the font at 14 units. IMGUI scales glyph quads from the 14 px glyph atlas, so text at 22 px (1080p) or 29 px (1440p) is likely soft rather than crisp. This is the thing kr0 will notice first. Not provable without a render. Setting `fontSize` in pixels (`Base * k`) and scaling the layout numbers explicitly avoids it. The skin is a private `Instantiate(GUI.skin)` copy, so the sandbox and the Showroom share it without mutating Unity's default.

### 11. Shared skin and sandbox panel
- The sandbox panel was only moved to `LabUi.Begin` and `LabUi.Check`. `LabPanel` still uses `GUILayout.Toolbar`, `GUILayout.Slider` and `GUILayout.Width(110/140)` against the new skin. The skin sets `button` and `horizontalSlider` but not `toolbar` or `horizontalScrollbar`. Toolbar buttons use the button style (fine), and the width constants are unscaled units, so they scale with the matrix and are consistent.
- `LabPanel`'s `GUI.contentColor` use still works. `RowSel` is orange text on black, so "changed" slider labels (orange contentColor on label) are fine.
- The skin's `box` style keeps its original 9-slice border against a 1x1 texture. A zero border avoids a possible faint seam. Not verifiable here.
- The sandbox panel width is 430 units with a 28 to 32-unit-high row style; it does not use the Showroom's scroll view. I did not verify that it still fits the screen height at 720p (560 units).

### 12. F10 and scene state carried across
- F10 works in both directions in code, and `LabPanel` gates it on `!noteOpen`. In the Showroom F10 fires even while the note box is open, so an unsaved note is lost silently. Gate it on `NoteOpen` or confirm first.
- State that survives the scene change: `Time.timeScale` (sandbox F6 slow-mo, so the Showroom animates at 0.25x and the camera at 1x), `TripoKit.Enabled`, the `_HlGrade` and other shader globals, and `RenderSettings`. The Showroom's note records `TimeScale`, so at least it is visible. Reset them on entry.
- F10 on Windows standalone also triggers the system menu key. Not a problem in the Editor.

### 13. Catalogue and "what the game really uses"
The list is the four assembled rigs plus every `TripoPart`. That is the right source for the meshes. It leaves out everything else the game draws: primitive-built weapon visuals, the bunker and pile effects, projectiles, FX and pickups. If Tripo is off (`T`), the primitive rigs show for the four assembled entries, but toggling `T` on a static part does nothing, and the panel does not say so. Say in the UI whether the list is "meshes only".

### 14. Fun risks
- Auto-rotate defaults on and spins at 14 degrees a second. For "focus on exploring" it fights the user's own drag and the clip they are watching. Default it off, or stop it for N seconds after any input.
- Every asset pick resets the clip to the first one.
- No two-pane compare, no jump-to-asset by name; with 17 or more rows that adds scrolling.

### 15. Nits
- `Status` is shown through a rich-text label; an exception message containing `<` could break it.
- `_HlLine` is set once from `Screen.height` at Awake and is not refreshed on window resize.
- `Keyboard.leftBracketKey` and `rightBracketKey` are layout-dependent on non-US keyboards. Offer buttons only (the speed slider exists).
- The statics in `LabUi` (`skin`, `Row`, etc.) persist across scene loads with `HideAndDontSave` textures. Fine in a player, a leak in the Editor with domain reload off.
- The `Showroom.Anim.Elite` for entry 3 and the walker `Head = Turn` use degrees converted to radians; correct.
- `ProjectAuditorSettings.asset` shows as modified in the lab worktree. It is a line-ending-only change from the Unity batch run, not part of the diff. Leave it out of any commit.

## Summary

### Blockers
1. Row-click exception from state changes mid-`OnGUI` (finding 1).
2. The Breaker does not start on the front 3/4 and visibly turns around after every pick, so the committed capture shows the wrong view (finding 2).
3. Assets and animations cannot be seen together, so the menu is still hard to use for the thing kr0 asked about (finding 3).

### Should-fix
- Shortcut bar and note box clip at 1280x720 and 1366x768 (finding 4).
- Slider drag past the panel edge orbits the camera, and the FullHelp overlay is not counted as UI (finding 5).
- Held-pose behaviour: Breaker step and scrub are not a pose at a time, Turn does nothing while held, Play at the end of a non-looping clip does nothing (finding 6).
- Scale labels over the panel and framing under the panel (findings 7 and 8).
- Replace the tautological font test with one that runs `OnGUI`, and check that the Breaker faces the camera (finding 9).
- Check the matrix-scaled text for blur and set the font in pixels if soft (finding 10).
- F10 drops an open note; reset `Time.timeScale` and `TripoKit` on scene entry (finding 12).

### Nits
Findings 11 (skin border and sandbox fit), 13 (catalogue scope note), 14 (auto-rotate default) and 15.

No code was changed by this review. Round 1 of at most 3 for this slice.
