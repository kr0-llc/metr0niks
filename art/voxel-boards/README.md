# Metr0niks voxel art boards

Four 1920 x 1080 boards that put the same cast through four voxel styles for a **10 m mech**. A, B and C are in the Hardlight Raid theme (`design/concepts/01-hardlight-raid.md`): wet night streets, sodium-orange government lamps, and the crew's cyan and pink (`#ff4f9a`). D is the original prototype's look. They are art only. No rule changes and nothing is wired into the game. kr0 picks the style (kr0's lean so far: B). Revised after `feedback/synthetic/2026-11-01-voxel-art-boards.md`, then rescaled from the 1.6 m mech to 10 m.

| Board | File | Voxel | Voxels to the 10 m mech | What changes at the voxel level |
| --- | --- | --- | --- | --- |
| A, Street Block | `a-street-block.png` | 1.25 m | 8 | Flat colour. Every voxel snaps to one 8-colour palette: salmon, sage, cream, ink, slate, concrete, sodium and police white. Cyan stays in the light, so the police never borrow the crew's sage or cream. Tim-o and the enemies are placed cell by cell so they read at this size. A warm key, sodium point lamps on the government side, a cyan rim, tonemapping only. |
| B, Grime Micro | `b-grime-micro.png` | 0.31 m (0.3125) | 32 | Per-voxel colour noise, light chips on exposed part edges, pink and cyan crew tags, and grime rising from the street to about 9 m. Voxel AO, a wet street, sodium lamps on the government, a neutral fill on the crew so Tim-o stays salmon and sage, and low bloom. |
| C, Hardlight | `c-hardlight.png` | 0.63 m (0.625) | 16 | Government and city bodies go dark matte, and their edges glow orange (or white for neutral). The crew keeps its canon colours, with cyan feature lines. Tim-o's eye is a round glowing cream ring. The riot shield, the signs and the sniper's beam are additive holograms. Ground fog and strong bloom. |
| D, Prototype One | `d-prototype-one.png` | 1 m | 10 | The original prototype look (`art/prototype/mechs.png`, `enemies.png`, `world.png`). Big flat slabs, 12 colours (gunmetal, orange, cyan, hazard yellow, red enemy lights, tan, green, terracotta, brown), no noise, AO, gloss, bloom or fog, one soft sun on a dark void, and a cyan floor grid under the characters. |

The voxel size is set per mech height, so every style keeps its voxels-per-body ratio from the first round (8, 32, 16 and 10 to the mech). Absolute sizes would have made B 200 voxels tall and A an 8-voxel-thin mech.

## Mech size, and the sim

The boards show a **10 m mech** (kr0, 2026-11-01). The sim (`unity/Assets/Metr0niks/Sim`) is untouched: it still has a 1.6 m mech and 1 m voxels, so the 10 m is visual only until kr0 changes the world scale, which would touch every speed, range and hitbox. Characters are authored in the sim's units and scaled 6.25 times (10 / 1.6). Each enemy keeps its `Tune.cs` height against the mech: Patrol bot 1.05, Heavy loader 1.3, Bounty sniper 1.0, Scuttler 0.55 and Bulwark 1.4 sim metres, so about 6.6, 8.1, 6.3, 3.4 and 8.8 m. A voxel rounds that to a whole step, so the check allows 5 percent of the mech or one voxel.

## Layout

- **Title band:** Metr0niks with the pink 0, the style, a subtitle and three short notes (voxel size and voxels to the mech, the treatment).
- **Hero:** Tim-o at 3/4 on A to C, after `art/characters/tim-o/canon/hero-v1.webp` as the viewer sees it (minigun on the viewer's left, pile-bunker spike on the right, the eye right of centre, the round salmon torso, the sage band and pads, the two-cylinder reactor pack). On D the hero is the **prototype Brawler**, not Tim-o: gunmetal body, orange shoulder panels and head cap, a cyan visor, a minigun on the viewer's left, a pile-bunker spike on the right and a small cyan reactor.
- **Enemies:** five columns. Each has its name, a source line, a main view with the enemy's height in metres (Tune.cs against the 10 m mech), an inset, and a short line. **The top views are fit to their panel, not to scale** (the footnote says so); only the lower insets are true size. Text is 24 px or more everywhere (names 24, secondary lines 26, the footnote 28; the Runner clamps labels to 24 and reports any that overflow their box), and the grey secondary lines are lighter than in round 1, so the board reads on a phone. The sniper's top view stands on a short whole roof, so nothing runs off the panel; the inset has the real 12.5 m roof.
  - The inset is the Prototype game camera's view: yaw 315, pitch 30, orthographic, zoomed out 6.25 times from the game's 72 px per metre to **11.5 px per metre** at 1080p, so the 10 m mech spans the same pixels it does in the game. The camera size is read from `GameRunner.CameraSize` (a sim number); the pitch and yaw mirror the rotation `GameRunner` sets, and an EditMode test checks all of it.
  - The two subjects face each other, turned 30 degrees toward the camera. The key and rim turn with the camera while an inset renders, so every panel is lit from the same side.
  - The Runner checks that every inset subject fits and logs any that would be cut off.
  - The Bulwark's main view shows it from the front and from behind (its open back and exposed core; on D the core is a three-voxel red slot in a frame).
- **Buildings:** six panels at **one shared scale** on a common baseline, each with a 10 m mech silhouette (Tim-o's, or the Brawler's on D). The scale is 4.6 px per metre on A to C (set by the 60 m glass tower) and 12.1 px per metre on D (set by the tall block and the overpass). Panel widths follow the buildings, never less than their label. Each label gives the building's **authored height**, the same on every board (tenement 32, tower 60, deck 20, substation 8, containers 12, billboard 18; D: houses 7, tall block 17, shop 7, overpass 16, crates 6, broken span 15), not the voxel-snapped top. The mech silhouette stands in front of each building, on its right edge.

## The casts

| GDD name | A, B, C recast | D (the prototype look, GDD names) |
| --- | --- | --- |
| Patrol bot | Riot drone: a hover quad with a police-white top, an orange lamp eye and an orb gun | From `enemies.png`: a box head with a red window on thin legs, an arm gun. 7 voxels |
| Heavy loader | Police walker: an armoured van on four legs with a striped ram plow and a light bar | From `enemies.png`: broad, yellow-banded, crates on its back, red eyes. 8 voxels |
| Bounty sniper | Rooftop sniper: a light, crouched shooter on two hopping legs with a long barrel and a red tell beam, on a roof edge 12.5 m up. The roof is scenery (map voxels in the game), not part of the enemy | From `enemies.png`: crouched with a long rifle and antennae, on a 12 m plinth. 6 voxels |
| Scuttler | Tick drones: a round hazard-striped bomb with a red cap and one strong strobe, on low splayed legs, nose down, with speed streaks and dust. The inset shows a pack of 4 | New, same family: a small dark round bomb on stubby legs with a yellow band and one small lit red window, as the other D enemies. 3 voxels. The inset spreads a pack of 4 so four bodies show |
| Bulwark | Riot-shield walker: a police walker behind a police-white riot slab (POLICE in letters at B), with an exposed glowing core at the back | New: a loader body behind a big flat gunmetal slab, a red core at the back. 9 voxels |

Buildings, A to C (real metres, floors 3.5 m): a tenement block (nine floors, 32 m), a government glass tower (60 m, 14 floors on a podium), a transit deck (12 m clear underneath, so a mech walks under; a 16 m by 3.5 m tram), a substation (8 m), a container yard (2.6 m by 12 m containers under a gantry crane) and a billboard frame (18 m). The billboard says AD on A, and ORDER with the crew's kr0 tag (pink 0) on B and C; at A's 1.25 m voxel there is no room for the tag.

Buildings, D: town houses (tan, green and terracotta, two storeys, 7 m), a tall tan block (17 m), a shop with a wood awning (7 m), a yellow-railed overpass on grey pillars (12 m clear, with the prototype's APCs), a crate stack and a broken span. **The houses keep the 3.5 m floors, so the 10 m mech is taller than the houses and the shop**, and D reads as a giant among small blocks; in `world.png` the mech is small among the town. That is a scale call for kr0. If the prototype's town feel matters more, the option is to build the houses 15 to 25 m (four to six floors) with the mech unchanged; it is a part-list change in `BoardSubjects.TownHousesP1`, `TallBlockP1` and `ShopP1` only.

## How the boards are made

The code is in `unity/Assets/ArtBoards/`, with its own asmdefs, and the scene is `unity/Assets/Scenes/ArtBoards.unity`. Nothing under `unity/Assets/Metr0niks/` is changed. The runner only reads `GameRunner.CameraSize`.

- `Runtime/PartShapes.cs`: parts (box, sphere, cylinder, cone; add, paint or carve) are voxelized on a world-aligned lattice and greedy-meshed with per-corner AO. Parts can be limited to a range of voxel sizes, which is how the hand-placed cells for A and D take over. Also a 3 x 5 voxel font.
- `Runtime/BoardStyle.cs`: the four styles, board D's 12 colours and the per-voxel pass.
- `Runtime/BoardSubjects.cs`: Tim-o, the five recast enemies, the roof perch, the six buildings and the street tiles for A to C; the Brawler, five enemies, six buildings, roof and grid floor for D. `MechScale` (6.25) is the one scale from sim units to the 10 m mech.
- `Runtime/ArtBoardRunner.cs`: the layout, the per-panel cameras (each renders to a texture on a world-space canvas), the inset light turn, the label overflow check and the shared-scale building row.
- `Shaders/BoardVoxel.shader` and `Shaders/BoardHolo.shader`. Board D uses `BoardVoxel` with AO, gloss and fog at zero, so it needed no flat path of its own.
- `Tests/ArtBoardTests.cs` (EditMode, 33 test cases):
  - sphere voxel counts for a 10 m mech's 5 m sphere at each voxel size (within 5 percent of the volume on A to C, an exact 56 on D), and voxels to the mech (8, 32, 16, 10);
  - no empty part, for every subject at its style's voxel;
  - Tim-o's handedness and height, and board A's weapon sides;
  - the inset camera against `GameRunner`: pitch, yaw and the inset's orthographic size for a 240 px panel, from the game's size alone;
  - each enemy's height against `Tune.cs` (within half a voxel plus 10 cm) and its label height;
  - D: the hero is the Brawler and not Tim-o (a spike that tapers, a 2 x 2 barrel cluster), 12 colours, a flat style, the prototype's six buildings, 12 m under the overpass;
  - the building scale rule on boards A, B and C (32 m, 60 m, 12 m clear, tram, container, substation, billboard), one authored height per building on all four boards, and the row layout on all four (a shared scale of at least 4 px/m on A to C and 10.5 on D, every panel wide enough for its label, the tallest building fitting its panel, a 10 m silhouette). Label overflow (`LabelReport`) needs Play mode, so it stays a runtime check: it is empty on all four boards;
  - greedy merging and the 8-colour palette.

## Regenerate

From `unity/` with the Editor open. The Editor may be shared, so check `unity status` and the open scene first.

```
unity command eval --code 'UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/ArtBoards.unity"); return 0;'
unity command eval --code 'UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "Art board 1920x1080"); return 0;'
unity command start
unity command eval --code 'var r = Metr0niks.ArtBoards.ArtBoardRunner.Instance; r.Build(3); return string.Join(" | ", r.InsetReport) + " || " + string.Join(" | ", r.LabelReport);'   # 0 = A, 1 = B, 2 = C, 3 = D
unity command game_view --width 1920 --height 1080 --save_path Temp/cap/d-prototype-one.png
```

- The capture lands under `unity/Assets/Temp/cap/`. Copy it here, then delete the asset copy with `AssetDatabase.DeleteAsset("Assets/Temp")`.
- Call `Build` in Play mode only (it refuses otherwise), and wait a second or two before capturing.
- Set the Game view to 1920 x 1080 first; at Free Aspect the frame is scaled up and the text comes out soft.
- If Play mode is paused, the capture repeats the last frame. Set `EditorApplication.isPaused = false` before capturing.
- `LabelReport` should be empty: it lists any label that would overflow its box.

## Known limits

- The shared building scale is small on A to C (4.6 px per metre, so a 10 m mech is 46 px). The 60 m glass tower sets it. The substation and the container yard are small in their panels, and on C their dark bodies show only as thin edge lines.
- At A's 1.25 m voxel, floor lines at 3.5 m do not land on whole voxels, so they band unevenly, and the billboard's AD is only a few pixels wide.
- At A, Tim-o's round torso is a box with the corners cut.
- On B the government bodies are still the darkest things on the board. They read by their police-white panels and lamps, not by their navy.
- On C, Tim-o's canon colours sit under a dim blue key, so he reads darker than in A and B.
- D is flat slabs of 1 m: a 10-voxel mech cannot carry the prototype art's small details (the six-barrel minigun, the track treads). The Brawler is a simplified read of `mechs.png`, with the two weapons kept clear (a 2 x 2 steel barrel cluster, a spike tapering from two cells to one) and thick legs. D has no dark cel outlines like the prototype sheets.
- The Game view keeps a saved custom size, "Art board 1920x1080"; set it back to Free Aspect when done.
