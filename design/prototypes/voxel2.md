# Voxel2 prototype spec

Updated Nov 6, 2026 · @kr0 · An exploration scene, not a build of the GDD's rules. It has no sim, no combat and no Hardlight, Core or Legacy references. Goal: explore the voxel packs kr0 bought (the voxel mecha, the animated robots, the part kit, the dystopian characters, the city) and see what a voxel Metr0niks game could look like. Sources, licences and clip tables: `unity/Assets/Voxel2/Packs/SOURCES.md`.

## What it is

- **Scene:** `unity/Assets/Voxel2/Scenes/Voxel2.unity`, built by the menu `Metr0niks > Voxel2 > Build Scene` (one app object that builds the rest on Play). Plain URP Lit as the packs ship: no ink pass, no recolouring or editing of any model (the characters are CC BY-ND 4.0).
- **Packs (checked in, as shipped):** the Mecha01 Deluxe zip, seven dystopian-character zips, the Extra Content zip, and two unitypackages: Voxel Robots Dev Pack and Voxel Cyberpunk City. Licence text is not shipped with the zips; kr0 checked them in knowingly on 2026-11-06 and still has to confirm the itch.io terms. Treat the repo as private while that is open.
- **Credit:** Max Parata / monogon (characters, mecha, robots, city).

## What it does

- **Viewer (default):** orbit camera, nine animated game-ready robots on plinths along a road, the seven dystopian character packs on plinths (static, no rig), a plain floor. The Mecha01 robot is focused first. The 6.5 m Mecha01 Deluxe (OBJ parts and FBX build) is hidden unless you press D, because its FBX has no animation clips.
- **Drive:** Tab drives the focused robot. Default scheme is third person (camera-relative WASD, the body turns toward its movement, mouse-orbit camera, Shift sprint, Space jump, attack); T switches to twin stick (legs and torso twist) on any robot with a Spine. Number keys play each robot's real clips as one-shots; Death holds until R.
- **City:** C toggles a 98-piece street built from the city prefabs as shipped.
- **Part kit:** X opens the Extra Content catalogue by itself (98 Dev Pack modules in Arm, Bag, Body, Head, Leg, Other tabs, with thumbnails and a turntable preview). With a robot focused you can Place a part on a bone, Swap a robot's own part for it, nudge it, and Remove or Clear. Changing robot resets the build. There is no save or load of builds.

## Controls

Keys and mouse for the Voxel2 scene: viewing, driving the robots and placing parts (keyboard and mouse only).

| Input | Action |
| --- | --- |
| Tab | Viewer ⇄ drive the focused robot |
| RMB, wheel, F | Orbit, zoom, reframe (viewer) |
| `[` `]`, R | Previous/next focus, jump to next robot (viewer) |
| WASD, mouse | Move camera-relative, orbit camera (drive) |
| Shift, Space | Sprint, jump (drive) |
| Left mouse, F | Attack (drive) |
| 1 to 9 | Play that unit's clips; R resets after Death (drive) |
| T | Third person ⇄ twin stick |
| C | Toggle the city street |
| D | Show or hide the Deluxe mech; M swaps its OBJ/FBX build while shown |
| X | Open or close the part catalogue by itself |
| P, Backspace | Place the selected part, remove the last placed |
| H | Help panel |
| Esc | Release or lock the cursor |

## Limits and open questions

- The CLI used for testing cannot press keys, so real key and mouse behaviour has only been exercised through scripted calls.
- The Deluxe FBX has no clips; the roughness map is not wired (URP Lit has no roughness input); the part scale was fitted by eye on Mecha01.
- Open for kr0: the itch.io licence text and page URLs for the mecha pack and the Extra Content; whether a voxel Metr0niks game is worth planning (a GDD decision, since the GDD's combat and Netsight rules would have to be mapped onto a voxel look).

## Tests

EditMode `Voxel2.Tests` (filter `Voxel2`): catalogue and pack counts, scene and catalogue assets wired, drive math, robot controllers and clips, city plan, part sockets and the place/swap/reset model, and the thumbnail renderer. Run recipes are in `.claude/skills/metr0niks-unity/SKILL.md`.
