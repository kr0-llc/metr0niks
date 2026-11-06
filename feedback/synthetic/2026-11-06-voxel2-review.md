# Voxel2 exploration scene: reviewer round 1 (commit b95f838)

Verdict: no compile blockers found by reading, no licence derivative, no rule or sim touched. Two should-fix items, rest minor. Sorted newest/most serious first.

## Should fix

1. **BOARD.md "In flight" row overstates.** Quote: "Built and tested in Unity (EditMode 16/16, Play checked)". The implementer note says Tab/WASD/mouse X were never exercised. Say "Play: viewer and a scripted drive capture only; Tab, WASD, mouse X untested". Severity: medium (honesty of status).
2. **Animation picker does nothing.** Voxel2Ui.cs:~58 `else clipIndex = GUILayout.SelectionGrid(clipIndex, clips, 1);` stores an index; nothing in Voxel2App or MechRig plays a clip (no Animator on the FBX instance). Harmless today (0 clips) but the plan promised a picker. Note it in SOURCES.md/BOARD or wire it when a clip exists. Severity: low-medium.
3. **Tests overwrite tracked files and the open scene.** Tests/Voxel2Tests.cs `BuildSceneWritesTheSceneWithoutLoggedErrors` calls `Voxel2SceneBuilder.Build()`, which does `EditorSceneManager.NewScene(..., Single)` and rewrites Voxel2.unity, Catalogue.asset and Voxel2Lit.mat on every run (git noise, the open clean scene is closed). Also `Assert.Inconclusive` on a dirty scene means the test can silently skip. Build into a temp path or have the test restore. Severity: medium.

## Input paths (read, not run)

4. Input System API use is correct: `Keyboard.current.tabKey/escapeKey/mKey/wKey.../leftBracketKey/rightBracketKey/fKey`, `Mouse.current.delta/scroll/rightButton` all exist; asmdef refs `Unity.InputSystem`; ProjectSettings `activeInputHandler: 1` (Input System only) matches. Null guards on `Keyboard.current` and `Mouse.current` are present (Voxel2App.cs Update, ViewerCamera.cs). No NRE path found with no clip or no Spine: `SpineBone != null` guards in MechRig.Apply; `SetFbxSpine(null)` returns early; `spine.parent` is never null for a Hips child.
5. **Mode-switch leaks (low).**
   - Voxel2App.cs SetMode: leaving Drive keeps `Mech.Speed`, so re-entry starts at old speed. Zero it, or call ResetPose-style speed clear.
   - ViewerCamera.OnEnable sets `pivotGoal = Pivot` from the stale pre-Drive orbit, so the camera snaps from the chase position to the old orbit, then eases. Visible jump; set `Pivot` from the camera at switch.
   - No `OnDisable` restoring `Cursor.lockState`; Alt-Tab or an exception in Drive leaves the cursor locked. Esc recovers it.
   - Tests call `SetMode(Drive)` which locks the editor cursor; a failed assert between Drive and Viewer leaves it locked.
   - First frame after cursor lock can carry a large `Mouse.delta` (torso snaps). Skip one frame.
6. `SetMode`: `if (m == Drive) Mech.SetBuild(Mech.Active)` is a no-op. Dead line, low.
7. Drive: `AimYaw` is clamped to Heading +/- 120 after mouse input, so with no WASD the mouse stops at 120 deg and legs never follow. By design (torso limit), but note for feel.

## Allocations and leaks (5)

8. Voxel2Ui.OnGUI runs every frame and allocates: DriveHud builds an interpolated string each call; viewer panel concatenates `"> " + Name` for each of 8 targets, `"Extra Content catalogue (" + ... + ")"` and one string per extras row (162) when open. Fine for a toy; cache if it ever matters. Severity: low.
9. `Voxel2App.Flat()` and `MaterialFor()` create `new Material` that are never destroyed (floor, 7 plinths, 1 per texture, FBX material); in the EditMode test each run leaks them into the editor. Add `OnDestroy` cleanup. Low.
10. Update itself does no per-frame `new` or GetComponent (Viewer/Chase cached at build). Good.

## Scope and asmdefs (2)

11. asmdefs: Voxel2 -> `Unity.InputSystem` only; Voxel2.Editor -> `Voxel2`; Voxel2.Tests -> `Voxel2`, `Voxel2.Editor`, test runners. No Hardlight, Core or Legacy reference, and no other asmdef references Voxel2. Pass.
12. `git show --name-only` outside `unity/Assets/Voxel2`: BOARD.md, INDEX.md, plus `art/voxel2/captures/{drive-fbx-torso-twist,viewer-neo-slavery}.png`. The plan claimed only Voxel2 + one INDEX line + a BOARD row; the captures are an unclaimed `art/` addition (the implementer note and an INDEX row do disclose them). Minor scope drift, no ProjectSettings touched. Two INDEX rows beyond the "one line" claimed; all three rows point to existing files.

## Licence (3)

13. No model or texture is edited, recoloured or generated: Voxel2Import.cs only sets importer settings (scale, point filter, no mips, `materialImportMode = None`) and writes `.meta`; the FBX stand-up is a -90 X rotation on the instance (Voxel2App.cs). Materials are new `Material` objects with the shipped texture as `mainTexture`; nothing written back. Pass.
14. SOURCES.md has what the plan required: itch URL for the 7 character packs, author, CC BY-ND 4.0, credit line, "Do not recolour, re-ink, remesh or edit", date, kr0-to-confirm for Mecha01_Deluxe and Extra Content, private-repo warning. Gaps: no source URL for Mecha01_Deluxe/Extra Content (flagged open, correct). Plan asked for the exact words "no licence file shipped; kr0 checked in knowingly ... warned paid packs may forbid redistribution"; present in substance.
15. Risk: the repo is `kr0-llc/metr0niks`, currently PRIVATE (gh), and the commit is still local (`ahead 1`). Do not push if the repo is ever made public or mirrored before kr0 confirms the Mecha/Extra Content licence. The two PNG captures show the CC BY-ND characters as shipped; fine.
16. Plan item 3 asked for Roughness wired as smoothness; not done (documented in SOURCES.md). Deviation, disclosed.

## .gitattributes (4)

17. `unity/Assets/Voxel2/Packs/.gitattributes` is `* -text`. `git check-attr text` gives `unset` for SOURCES.md in Packs and `unspecified` for Runtime/MechRig.cs and Catalogue.asset, so it does not leak. No repo-root .gitattributes exists to conflict. Side effect: SOURCES.md and the pack `.meta` files in Packs also lose EOL normalisation. Acceptable.

## Tests (6)

18. 16 tests, all can fail: asserts on counts (7 people, 162 extras, 14 parts in order), mesh vertex counts, importer filter, heights in a range, app target count 8, Spine bone found, mode flags. Weak spots: `PackTexturesStaySharp` checks one texture only; no test calls `MechRig.Drive`, `SwapBuild`, or the Tab/Esc path (Update uses Keyboard.current so it cannot run in EditMode); no test on `SetFbxSpine` twist direction. Suggest one `MechRig.Drive` test (torso stays within 120, Heading follows aim) since it needs no input device.

## Index (7) and hygiene (8)

19. INDEX.md: three Voxel2 rows, targets exist (`unity/Assets/Voxel2/`, `Packs/SOURCES.md`, `art/voxel2/captures/`). Pass.
20. Counts: Packs has 618 non-meta files (193 obj, 193 mtl, 202 png, 19 vox, 8 gif, 1 fbx, SOURCES.md, .gitattributes) plus metas = 1302. 193 obj = 3+2+3+2+2+3+2 + 14 + 162 (matches). 36M on disk. No Library/Temp/Logs/obj tracked.
21. Largest 5 tracked files under Voxel2 (bytes): Mecha01_Deluxe/DeluxePackage/Mecha01.gif 9,456,297; Neo Slavery/Package/NeoSlavery_Thumbnail.gif 3,134,413; Phone Addict/Package/Phone Addict_Thumbnail.gif 2,778,124; VR Addict/Package/VRAddict_Thumbnail.gif 2,694,666; Gestapo/Package/Gestapo_Thumbnail.gif 2,068,148. Nothing over 10 MB. Mecha01_Deluxe.fbx is not in the top 5.
22. Note: the texture postprocessor also imports the thumbnail gifs as Point/uncompressed (9.4 MB gif -> large Library entry). Cosmetic.

Round 1 of 3. No determinism concern (no Sim). Fun risk: mech slides with a bob and no walk clip (plan's "weight, not a sliding box" criterion is only partly met); voxel scale 3.4x mismatch disclosed.
