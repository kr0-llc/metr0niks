# Metr0niks voxel art boards

Three 1920 x 1080 boards that put the same subjects through three voxel styles, in the Hardlight Raid theme (`design/concepts/01-hardlight-raid.md`): wet night streets, sodium-orange government lamps, and the crew's cyan and pink (`#ff4f9a`). They are art only. No rule changes and nothing is wired into the game. kr0 picks the style. Revised after `feedback/synthetic/2026-11-01-voxel-art-boards.md`.

| Board | File | Voxel | What changes at the voxel level |
| --- | --- | --- | --- |
| A, Street Block | `a-street-block.png` | 0.2 m (8 to the 1.6 m mech) | Flat colour. Every voxel snaps to one 8-colour palette: salmon, sage, cream, ink, slate, concrete, sodium and police white. Cyan stays in the light, so the police never borrow the crew's sage or cream. Tim-o and the enemies are placed cell by cell so they read at this size. A warm key, sodium point lamps on the government side, a cyan rim, tonemapping only. |
| B, Grime Micro | `b-grime-micro.png` | 0.05 m (32 to the mech) | Per-voxel colour noise, light chips on exposed part edges, pink and cyan crew tags, and grime rising from the street. Voxel AO, a wet street, sodium lamps on the government, a neutral fill on the crew so Tim-o stays salmon and sage, and low bloom. |
| C, Hardlight | `c-hardlight.png` | 0.1 m (16 to the mech) | Government and city bodies go dark matte, and their edges glow orange (or white for neutral). The crew keeps its canon colours, with cyan feature lines. Tim-o's eye is a round glowing cream ring. The riot shield, the signs and the sniper's beam are additive holograms. Ground fog and strong bloom. |

## Layout

- **Title band:** Metr0niks with the pink 0, the style, and three short notes.
- **Hero:** Tim-o at 3/4, after `art/characters/tim-o/canon/hero-v1.webp` as the viewer sees it. The minigun is on the viewer's left, the pile-bunker spike on the right, and the eye sits right of centre. He has the round salmon torso, the sage band and pads, and the two-cylinder reactor pack. At 0.2 m his arms end at the forearm, and the barrels and spike tip point forward, so the arms never read as a second pair of legs.
- **Enemies:** five columns. Each has the recast name, the GDD name, a main view, an inset, and one short line.
  - The inset is the Prototype game camera's view: yaw 315, pitch 30, orthographic, 72 px per metre at 1080p, with Tim-o beside the enemy.
  - The camera size is read from `GameRunner.CameraSize`. The pitch and yaw mirror the rotation `GameRunner` sets, and an EditMode test checks them.
  - The two subjects face each other, turned 30 degrees toward the camera. The key and rim turn with the camera while an inset renders, so every panel is lit from the same side.
  - The runner checks that every inset subject fits and logs any that would be cut off.
  - The Bulwark's main view shows it from the front and from behind (the open back with its exposed core).
- **Buildings:** six panels at one shared scale (about 13 px per metre) on a common baseline. Each has a 1.6 m Tim-o silhouette, so the silhouette is the same size in every panel.

## Recasts

| GDD name | Recast | Look |
| --- | --- | --- |
| Patrol bot | Riot drone | A hover quad with a police-white top, an orange lamp eye and an orb gun |
| Heavy loader | Police walker | An armoured van on four legs with a striped ram plow and a light bar |
| Bounty sniper | Rooftop sniper | A light, crouched shooter on two hopping legs with a long barrel and a red tell beam, standing on a roof edge 3 m up. The roof is scenery (map voxels in the game), not part of the enemy |
| Scuttler | Tick drones | A round hazard-striped bomb with a red cap and one strong strobe, on low splayed legs, nose down, with speed streaks and dust behind. The inset shows a pack of 4 |
| Bulwark | Riot-shield walker | A police walker behind a police-white riot slab (POLICE in letters at 0.05 m), with an exposed glowing core at the back |

The buildings are a tenement block, a government glass tower, a transit deck with a tram, a substation, a container yard and a billboard frame. Tenement and tower floors are 3 m apart, and the tram is 2.6 m tall. The billboard carries an ORDER ad with the crew's kr0 tag (pink 0) under it, drawn with one 0.2 m voxel per font pixel. At the shared building scale the tag is only a few pixels tall.

## Question for kr0

The GDD's mech is 1.6 m. The Hardlight Raid concept pitches a 6 to 8 m mech, "small next to the towers, huge next to the riot police". At 1.6 m the police walker and the Bulwark stand taller than Tim-o, and every building dwarfs him. The boards keep the GDD's 1.6 m and leave this open.

## How the boards are made

The code is in `unity/Assets/ArtBoards/`, with its own asmdefs, and the scene is `unity/Assets/Scenes/ArtBoards.unity`. Nothing under `unity/Assets/Metr0niks/` is changed. The runner only reads `GameRunner.CameraSize`.

- `Runtime/PartShapes.cs`: parts (box, sphere, cylinder, cone; add, paint or carve) are voxelized on a world-aligned lattice and greedy-meshed with per-corner AO. Parts can be limited to a range of voxel sizes, which is how the hand-placed 0.2 m and 0.1 m details take over. Also a 3 x 5 voxel font.
- `Runtime/BoardStyle.cs`: the three styles and the per-voxel pass.
- `Runtime/BoardSubjects.cs`: Tim-o, the five enemies, the roof perch, the six buildings and the street tiles.
- `Runtime/ArtBoardRunner.cs`: the layout, the per-panel cameras (each renders to a texture on a world-space canvas), the inset light turn, and the shared-scale building row.
- `Shaders/BoardVoxel.shader` and `Shaders/BoardHolo.shader`.
- `Tests/ArtBoardTests.cs` (EditMode, 10 tests):
  - sphere voxel counts at each size, and the planned voxel sizes;
  - no empty part, and Tim-o's handedness at 0.05 m;
  - board A's weapon sides: barrels at +X and the spike at -X, both above the legs and pointing forward;
  - the inset camera matches `GameRunner`;
  - greedy merging, and the 8-colour palette.

## Regenerate

From `unity/` with the Editor open:

```
unity command eval --code 'UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/ArtBoards.unity"); return 0;'
unity command eval --code 'UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "Art board 1920x1080"); return 0;'
unity command start
unity command eval --code 'Metr0niks.ArtBoards.ArtBoardRunner.Instance.Build(0); return string.Join(" | ", Metr0niks.ArtBoards.ArtBoardRunner.Instance.InsetReport);'   # 0 = A, 1 = B, 2 = C
unity command game_view --width 1920 --height 1080 --save_path Temp/cap/a-street-block.png
```

- The capture lands under `unity/Assets/Temp/cap/`. Copy it here, then delete the asset copy with `AssetDatabase.DeleteAsset("Assets/Temp")`.
- Set the Game view to 1920 x 1080 first; at Free Aspect the frame is scaled up and the text comes out soft.
- If Play mode is paused, the capture repeats the last frame. Set `EditorApplication.isPaused = false` before capturing.
- Afterwards, stop Play mode, set the Game view back to Free Aspect and reopen `Prototype.unity`.

## Known limits

- At 0.2 m, Tim-o's round torso is a box with the corners cut.
- On board B the government bodies are still the darkest things on the board. They now read by their police-white panels and lamps, but not by their navy.
- The shared building scale leaves the smaller buildings (the substation, the billboard) small in their panels, and the billboard's kr0 tag is only a few pixels.
- On board C, Tim-o's canon colours sit under a dim blue key, so he reads darker than in A and B.
